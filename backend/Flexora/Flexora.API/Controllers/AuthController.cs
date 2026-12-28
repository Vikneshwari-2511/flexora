using System.ComponentModel.DataAnnotations;
using Flexora.Infrastructure.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Flexora.API.Controllers;

[ApiController, Route("api/v1/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> sessions, IAntiforgery csrf, IConfiguration config) : ControllerBase
{
    public class Credentials
    {
        [Required, EmailAddress, MaxLength(254)] public required string Email { get; init; }
        [Required, MaxLength(256)] public required string Password { get; init; }
    }

    public sealed class Registration : Credentials
    {
        [Required, MaxLength(100)] public required string FirstName { get; init; }
        [MaxLength(100)] public string? LastName { get; init; }
    }

    [AllowAnonymous, HttpGet("csrf")]
    public IActionResult Token() => Ok(new { token = csrf.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous, HttpPost("register"), EnableRateLimiting("register"), RequestSizeLimit(16384)]
    public async Task<IActionResult> Register(Registration request)
    {
        var user = new ApplicationUser(request.FirstName, request.LastName, request.Email);
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return Conflict();
        }
        if (result.Succeeded) return StatusCode(201);
        if (result.Errors.Any(e => e.Code.StartsWith("Duplicate", StringComparison.Ordinal)))
            return Conflict();
        return BadRequest(new { errors = result.Errors.Select(e => e.Code) });
    }

    [AllowAnonymous, HttpPost("login"), EnableRateLimiting("login"), RequestSizeLimit(16384)]
    public Task<IActionResult> Login(Credentials request) => Authenticate(request, false);

    [AllowAnonymous, HttpPost("admin-login"), EnableRateLimiting("login"), RequestSizeLimit(16384)]
    public Task<IActionResult> AdminLogin(Credentials request) => Authenticate(request, true);

    private async Task<IActionResult> Authenticate(Credentials request, bool admin)
    {
        var user = await users.FindByNameAsync(request.Email.Trim());
        if (user is not { IsActive: true }) return Unauthorized();
        var check = await sessions.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!check.Succeeded || await users.GetTwoFactorEnabledAsync(user)) return Unauthorized();
        if (admin && (!Guid.TryParse(config["Platform:AdminUserId"], out var allowed) || allowed != user.Id))
            return Unauthorized();
        user.RecordLogin();
        if (!(await users.UpdateAsync(user)).Succeeded) return Unauthorized();
        if (admin)
            await sessions.SignInWithClaimsAsync(user, false, [new System.Security.Claims.Claim("flexora:platform", "true")]);
        else await sessions.SignInAsync(user, isPersistent: false);
        return NoContent();
    }

    [Authorize, HttpGet("me")]
    public IActionResult Me() => Ok(new { userId = users.GetUserId(User), email = User.Identity!.Name, platformAdmin = PlatformController.Allowed(User, config) });

    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await sessions.SignOutAsync();
        return NoContent();
    }
}
