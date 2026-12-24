using Flexora.Domain.Constants;
using Flexora.Domain.Enums;
using Flexora.Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

public sealed partial class ProfileController
{
    [AllowAnonymous, HttpGet("~/api/v1/directory")]
    public async Task<IActionResult> DirectoryPage(CancellationToken ct, [FromQuery] string? category = null,
        [FromQuery] string? search = null, [FromQuery] int page = 1)
    {
        if (page is < 1 or > 100000 || search?.Length > 100 || category?.Length > 64) return BadRequest();
        var profiles = db.BusinessProfiles.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.IsPublished && p.Tenant.Status == TenantStatus.Active);
        if (!string.IsNullOrWhiteSpace(category))
            profiles = profiles.Where(p => p.BusinessCategory.Code == category);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            profiles = profiles.Where(p => p.Tenant.Name.ToLower().Contains(term) || p.Tenant.Slug.Contains(term));
        }
        var candidates = await profiles.Where(p => db.Subscriptions.IgnoreQueryFilters().Any(s =>
                s.TenantId == p.TenantId && s.Status == SubscriptionStatus.Active))
            .OrderBy(p => p.Tenant.Name).ThenBy(p => p.TenantId)
            .Skip((page - 1) * 12).Take(13)
            .Select(p => new { p.TenantId, p.Tenant.Name, p.Tenant.Slug, category = p.BusinessCategory.Name,
                code = p.BusinessCategory.Code, p.Headline, p.BrandColor, p.Template }).ToListAsync(ct);
        var ids = candidates.Take(12).Select(p => p.TenantId).ToArray();
        var subscriptions = await db.Subscriptions.IgnoreQueryFilters().AsNoTracking()
            .Where(s => ids.Contains(s.TenantId) && s.Status == SubscriptionStatus.Active)
            .Include(s => s.Tenant).Include(s => s.Items).ThenInclude(i => i.Feature)
            .ThenInclude(f => f.Dependencies).AsSplitQuery().ToListAsync(ct);
        var rules = new FeatureEntitlementService();
        var visible = subscriptions.Where(s => rules.HasFeatureAccess(s.Tenant, s, FeatureCodes.Website))
            .Select(s => s.TenantId).ToHashSet();
        return Ok(new { more = candidates.Count > 12, items = candidates.Take(12)
            .Where(p => visible.Contains(p.TenantId))
            .Select(p => new { p.Name, p.Slug, p.category, p.code, p.Headline, p.BrandColor, p.Template }) });
    }
}
