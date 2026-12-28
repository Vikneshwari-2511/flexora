using Flexora.Application.Features;
using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Enums;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

[ApiController, Authorize, Route("api/v1/business/{id:guid}/profile")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed partial class ProfileController(FlexoraDbContext db, WebsiteAccess access,
    CurrentTenantService current, Flexora.Application.Common.Interfaces.IMediaStorage storage,
    ILogger<ProfileController> logger) : ControllerBase
{
    private async Task<BusinessProfile?> OwnerProfile(Guid id, CancellationToken ct)
    {
        if (!await access.BindMemberAsync(id, ct) || current.Role != TenantRole.Owner) return null;
        return await db.BusinessProfiles.Include(p => p.Tenant).Include(p => p.BusinessCategory)
            .SingleOrDefaultAsync(ct);
    }

    private static object PublicFields(BusinessProfile p, int limit, bool preview = false, Assignment? assignment=null) => new
    {
        p.Tenant.Name, p.Tenant.Slug, category = p.BusinessCategory.Name, categoryCode = p.BusinessCategory.Code,
        assignment, p.Template, p.BrandColor, p.HeadingFont, p.Headline, p.TamilHeadline, p.TamilDescription,
        bannerUrl = p.BannerId is Guid image && p.Gallery.Take(limit).Contains(image)
            ? MediaUrl(p, image, preview) : null,
        p.Description, p.Email, p.Phone, p.WhatsAppNumber,
        whatsAppUrl = p.WhatsAppNumber is string number ? "https://wa.me/" + number.TrimStart('+') : null,
        p.Address, p.SocialLinks, p.TimeZone, p.WorkingHours,
        logoUrl = p.LogoMediaId is Guid logo ? MediaUrl(p, logo, preview) : null,
        galleryUrls = p.Gallery.Take(limit).Select(media => MediaUrl(p, media, preview))
    };

    [HttpGet]
    public async Task<IActionResult> Preview(Guid id, CancellationToken ct, [FromQuery] bool includeCatalogue = false)
    {
        var profile = await OwnerProfile(id, ct);
        if (profile is null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        var view = new { profile.IsPublished, categoryId = profile.BusinessCategoryId,
            websiteEnabled = plan.Enabled, galleryLimit = plan.Limit, profile.LogoMediaId, profile.Gallery, profile.BannerId,
            content = PublicFields(profile, profile.Gallery.Count, true,await Assigned(id,ct)) };
        if (!includeCatalogue) return Ok(view);
        return Ok(new { profile = view, catalogue = await OwnerItems(id, plan.CatalogueLimit, ct) });
    }

    [HttpPut]
    public async Task<IActionResult> Replace(Guid id, ProfileInput input, CancellationToken ct)
    {
        var profile = await OwnerProfile(id, ct);
        if (profile is null) return NotFound();
        if (!await access.CanPublishAsync(profile.Tenant, ct)) return Forbid();
        if (!await db.BusinessCategories.AnyAsync(c => c.Id == input.CategoryId && c.IsActive, ct))
            return BadRequest(new { error = "Invalid category" });
        try { input.Apply(profile); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    public sealed record Design(string Template, string BrandColor, string HeadingFont,
        string? Headline, string? TamilHeadline, string? TamilDescription, Guid? BannerId);

    [HttpPut("design")]
    public async Task<IActionResult> DesignWebsite(Guid id, Design input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var profile = await LockedProfile(id, ct);
        if (profile == null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        if (!plan.Enabled) return Forbid();
        if (input.BannerId is Guid image && !profile.Gallery.Take(plan.Limit).Contains(image))
            return BadRequest(new { error = "Choose a photo included in your plan." });
        try
        {
            profile.Customize(input.Template, input.BrandColor, input.HeadingFont,
                input.Headline, input.TamilHeadline, input.TamilDescription, input.BannerId);
        }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    [HttpPost("publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        var profile = await OwnerProfile(id, ct);
        if (profile is null) return NotFound();
        if (!await access.CanPublishAsync(profile.Tenant, ct)) return Forbid();
        profile.Publish();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("unpublish")]
    public async Task<IActionResult> Unpublish(Guid id, CancellationToken ct)
    {
        var profile = await OwnerProfile(id, ct);
        if (profile is null) return NotFound();
        profile.Unpublish();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [AllowAnonymous, HttpGet("~/api/v1/public/{slug}")]
    public async Task<IActionResult> Website(string slug, CancellationToken ct, [FromQuery] bool includeCatalogue = false)
    {
        var key = slug.ToLowerInvariant();
        var profile = await db.BusinessProfiles.AsNoTracking().IgnoreQueryFilters()
            .Include(p => p.Tenant).Include(p => p.BusinessCategory)
            .SingleOrDefaultAsync(p => p.IsPublished && p.Tenant.Slug == key &&
                p.Tenant.Status == TenantStatus.Active, ct);
        if (profile is null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        if (!plan.Enabled) return NotFound();
        var site = PublicFields(profile, plan.Limit,false,await Assigned(profile.TenantId,ct));
        if (!includeCatalogue) return Ok(site);
        var items = await PublishedItems(profile.TenantId, plan.CatalogueLimit, ct);
        return Ok(new { site, payment=plan.Payment, slots=profile.BusinessCategory.Code=="BRIDAL" || plan.Booking && profile.BusinessCategory.Code is ("DOCTOR" or "THERAPY" or "PHYSIO") ?await Slots(profile.TenantId,ct):[], items = items.Select(i => Card(i, $"/api/v1/public/{key}/catalogue")) });
    }
}
