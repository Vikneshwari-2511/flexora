using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Flexora.Domain.Services;
using Flexora.Domain.ValueObjects;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

[ApiController, Authorize, Route("api/v1/subscriptions")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SubscriptionsController(FlexoraDbContext db, ICurrentUserService user,
    CurrentTenantService current, WebsiteAccess website, IDataProtectionProvider protection) : ControllerBase
{
    private readonly ITimeLimitedDataProtector quotes =
        protection.CreateProtector("Flexora.MonthlyQuote.v1").ToTimeLimitedDataProtector();

    public class Selection
    {
        [Required, MinLength(1), MaxLength(100)]
        public required string[] Codes { get; init; }
    }

    public sealed class Confirmation : Selection
    {
        [Required, MaxLength(65536)] public required string Token { get; init; }
    }

    private Task<List<Feature>> Catalogue(CancellationToken ct) =>
        db.Features.Include(f => f.Dependencies).Include(f => f.Prices).Include(f => f.Limits)
            .Where(f => f.Code != "EXTENDED_GALLERY").AsSplitQuery().OrderBy(f => f.DisplayOrder).ToListAsync(ct);

    [HttpGet("catalogue")]
    public async Task<IActionResult> GetCatalogue(CancellationToken ct)
    {
        var features = await Catalogue(ct);
        var now = DateTimeOffset.UtcNow;
        var codes = features.ToDictionary(f => f.Id, f => f.Code);
        return Ok(features.Where(f => f.IsActive).Select(f => new
        {
            f.Code, f.Name, f.IsBaseFeature, currency = "INR",
            monthlyPrice = f.GetEffectivePrice(BillingCycle.Monthly, now)?.Amount,
            requires = f.Dependencies.Select(d => codes[d.RequiredFeatureId]),
            limits = f.Limits.Where(l => l.LimitCode != "MAX_GALLERY_IMAGES").Select(l => new { l.LimitCode, l.LimitValue, unit = l.Unit.ToString() })
        }));
    }

    private Task<Subscription?> LoadAsync(CancellationToken ct) =>
        db.Subscriptions.Include(s => s.Items).ThenInclude(i => i.Feature).ThenInclude(f => f.Dependencies)
            .Include(s => s.Items).ThenInclude(i => i.Feature).ThenInclude(f => f.Limits)
            .AsSplitQuery().SingleOrDefaultAsync(ct);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        if (!await website.BindMemberAsync(id, ct)) return NotFound();
        var tenant = await db.Tenants.SingleAsync(ct);
        var sub = await LoadAsync(ct);
        if (sub is null) return Ok(new { status = "None", enabled = Array.Empty<string>() });
        var access = new FeatureEntitlementService();
        var limits = sub.Items.SelectMany(i => i.Feature.Limits)
            .Where(l => l.LimitCode != "MAX_GALLERY_IMAGES").Select(l => (l.LimitCode, l.Unit)).Distinct()
            .Select(l => new { l.LimitCode, unit = l.Unit.ToString(),
                maximum = access.GetEffectiveLimit(tenant, sub, l.LimitCode, l.Unit) });
        return Ok(new { status = sub.Status.ToString(), sub.TotalAmount, sub.Currency, sub.LastChangedAt,
            enabled = access.GetEnabledFeatureCodes(tenant, sub), limits,
            items = sub.GetActiveItems().Select(i => new { i.Feature.Code, i.UnitPrice }) });
    }

    public sealed record Cancellation(DateTimeOffset LastChangedAt);

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, Cancellation request, CancellationToken ct)
    {
        if (!await website.BindMemberAsync(id, ct)) return NotFound();
        if (current.Role != TenantRole.Owner) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString()}, 0))", ct);
        var sub = await LoadAsync(ct);
        if (sub is null || sub.Status is not (SubscriptionStatus.Active or SubscriptionStatus.Paused)
            || sub.LastChangedAt != request.LastChangedAt)
            return Conflict(new { error = "The plan changed. Reload before cancelling." });
        sub.Cancel(DateTimeOffset.UtcNow, user.GetRequiredUserId());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/preview")]
    public Task<IActionResult> Preview(Guid id, Selection request, CancellationToken ct) =>
        Calculate(id, request, null, ct);

    [HttpPost("{id:guid}/confirm")]
    public Task<IActionResult> Confirm(Guid id, Confirmation request, CancellationToken ct) =>
        Calculate(id, request, request.Token, ct);

    private async Task<IActionResult> Calculate(Guid id, Selection request, string? token, CancellationToken ct)
    {
        if (!await website.BindMemberAsync(id, ct)) return NotFound();
        if (current.Role != TenantRole.Owner) return Forbid();
        if (request.Codes.Any(string.IsNullOrWhiteSpace)) return BadRequest();
        var codes = request.Codes.Select(c => c.Trim().ToUpperInvariant()).ToHashSet();
        if (codes.Count != request.Codes.Length) return BadRequest(new { error = "Duplicate feature" });

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (token != null)
        {
            // Serialize competing confirmations even when the tenant has no subscription yet.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString()}, 0))", ct);
        }
        var features = (await Catalogue(ct)).Where(f => codes.Contains(f.Code)).ToList();
        if (features.Count != codes.Count) return BadRequest(new { error = "Unknown feature" });
        var existing = await LoadAsync(ct);
        var sub = existing?.Status == SubscriptionStatus.Cancelled
            ? new Subscription(id, existing.BillingCycle, existing.Currency)
            : existing ?? new Subscription(id);
        var now = DateTimeOffset.UtcNow;
        PricingPreview preview;
        try { preview = sub.PreviewPricing(features, now); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }

        var stamp = JsonSerializer.Serialize(new
        {
            id, user.UserId, existing?.LastChangedAt, preview.Currency, preview.BillingCycle,
            items = preview.Items.OrderBy(i => i.FeatureId)
        });
        if (token is null)
            return Ok(new { preview, token = quotes.Protect(stamp, TimeSpan.FromMinutes(15)) });

        string accepted;
        try { accepted = quotes.Unprotect(token); }
        catch (CryptographicException) { return Conflict(new { error = "Request a new preview" }); }
        if (accepted != stamp) return Conflict(new { error = "Request a new preview" });
        if (existing is null)
        {
            sub.Activate(features, now, user.GetRequiredUserId());
            db.Subscriptions.Add(sub);
        }
        else
        {
            if (existing.Status == SubscriptionStatus.Cancelled)
                existing.Resubscribe(features, now, user.GetRequiredUserId());
            else
                existing.ChangeFeatures(features, now, user.GetRequiredUserId());
            sub = existing;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { sub.Id, sub.TotalAmount, sub.Currency, sub.LastChangedAt, simulated = true });
    }
}
