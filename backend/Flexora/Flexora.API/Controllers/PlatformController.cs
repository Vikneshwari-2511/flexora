using System.Security.Claims;
using Flexora.Domain.Enums;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

[Authorize, ApiController, Route("api/v1/platform")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlatformController(FlexoraDbContext db, IConfiguration config,
    CurrentTenantService current) : ControllerBase
{
    internal static bool Allowed(ClaimsPrincipal principal, IConfiguration settings) =>
        principal.HasClaim("flexora:platform", "true") &&
        Guid.TryParse(settings["Platform:AdminUserId"], out var allowed) && allowed != Guid.Empty &&
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id == allowed;

    [HttpGet("references")]
    public async Task<IActionResult> References(CancellationToken ct)
    {
        if(!Allowed(User,config))return Forbid();
        return Ok(await db.Database.SqlQuery<Review>($"""
            SELECT r.tenant_id AS "Id",r.revision AS "Revision",t.name AS "Name",r.brief AS "Brief",
            r.link AS "Link",r.kind AS "Kind",r.state AS "State" FROM studio_requests r JOIN tenants t ON t.id=r.tenant_id
            ORDER BY r.state DESC,t.name
            """).ToListAsync(ct));
    }
    public sealed record Review(Guid Id,Guid Revision,string Name,string Brief,string? Link,string? Kind,string State);
    [HttpGet("references/{id:guid}/{revision:guid}")]
    public async Task<IActionResult> Attachment(Guid id,Guid revision,CancellationToken ct)
    {
        if(!Allowed(User,config))return Forbid();
        var data=await db.Database.SqlQuery<byte[]>($"SELECT attachment AS \"Value\" FROM studio_requests WHERE tenant_id={id} AND revision={revision} AND attachment IS NOT NULL").SingleOrDefaultAsync(ct);
        return data==null?NotFound():File(data,"application/octet-stream","reference.bin");
    }
    public sealed record Decision(string Layout,string Colour);
    [HttpPost("references/{id:guid}/{revision:guid}")]
    public async Task<IActionResult> Assign(Guid id,Guid revision,Decision input,CancellationToken ct)
    {
        if(!Allowed(User,config))return Forbid();
        if(input.Layout is not ("Arch" or "Spread" or "Reject") ||
           !System.Text.RegularExpressions.Regex.IsMatch(input.Colour,"^#[A-Fa-f0-9]{6}$"))return BadRequest();
        var count=input.Layout=="Reject"
          ? await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE studio_requests SET state='Rejected' WHERE tenant_id={id} AND revision={revision} AND state='Pending'",ct)
          : await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE studio_requests SET state='Assigned',layout={input.Layout},colour={input.Colour},active=true WHERE tenant_id={id} AND revision={revision} AND state='Pending'",ct);
        return count==1?NoContent():Conflict();
    }

    [HttpGet]
    public async Task<IActionResult> Summary(CancellationToken ct, [FromQuery] int page = 1)
    {
        if (!Allowed(User, config)) return Forbid();
        if (page is < 1 or > 1000000) return BadRequest();
        var businesses = db.Tenants.IgnoreQueryFilters();
        var active = db.Subscriptions.IgnoreQueryFilters().Where(s =>
            s.Status == SubscriptionStatus.Active && s.Tenant.Status == TenantStatus.Active);
        var monthly = active.Where(s => s.BillingCycle == BillingCycle.Monthly && s.Currency == "INR");
        var usage = await db.SubscriptionItems.IgnoreQueryFilters()
            .Where(i => i.DeactivatedAt == null && active.Any(s => s.Id == i.SubscriptionId))
            .GroupBy(i => i.Feature.Name)
            .Select(g => new { name = g.Key, count = g.Count() })
            .OrderByDescending(x => x.count).ToListAsync(ct);
        return Ok(new {
            users = await db.Users.CountAsync(ct),
            total = await businesses.CountAsync(ct),
            plans = await active.CountAsync(ct),
            monthly = await monthly.SumAsync(s => s.TotalAmount, ct),
            usage,
            businesses = await businesses.OrderBy(t => t.Name).ThenBy(t => t.Id)
                .Skip((page - 1) * 20).Take(20)
                .Select(t => new { t.Id, t.Name, t.Slug, status = t.Status.ToString() }).ToListAsync(ct)
        });
    }

    [HttpPost("{id:guid}/{actionName:regex(^(suspend|activate|deactivate)$)}")]
    public async Task<IActionResult> Change(Guid id, string actionName, CancellationToken ct)
    {
        if (!Allowed(User, config)) return Forbid();
        var tenant = await db.Tenants.IgnoreQueryFilters().SingleOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound();
        current.BindWithoutMembership(id, tenant.Slug);
        if (actionName == "suspend" && tenant.Status == TenantStatus.Active) tenant.Suspend();
        else if (actionName == "activate" && tenant.Status is TenantStatus.Suspended or TenantStatus.Deactivated) tenant.Activate();
        else if (actionName == "deactivate" && tenant.Status is TenantStatus.Active or TenantStatus.Suspended)
            tenant.Deactivate();
        else return Conflict(new { error = "Business status changed. Refresh and try again." });
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
