using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Enums;
using Flexora.Infrastructure.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

public sealed partial class ProfileController
{
    private static string MediaUrl(BusinessProfile p, Guid media, bool preview) => preview
        ? $"/api/v1/business/{p.TenantId}/profile/media/{media}"
        : $"/api/v1/public/{p.Tenant.Slug}/media/{media}";

    private async Task<BusinessProfile?> LockedProfile(Guid id, CancellationToken ct)
    {
        if (!await access.BindMemberAsync(id, ct) || current.Role != TenantRole.Owner) return null;
        // Same per-business lock as plan confirmation. Read usage only after obtaining it.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString()}, 0))", ct);
        return await db.BusinessProfiles.Include(p => p.Tenant).SingleOrDefaultAsync(ct);
    }

    [HttpPost("media/{kind}")]
    [RequestSizeLimit(ImageProcessor.MaxBytes + 65536)]
    public async Task<IActionResult> Upload(Guid id, string kind, IFormFile file, CancellationToken ct)
    {
        if (kind is not ("logo" or "gallery")) return NotFound();
        if (file.Length is <= 0 or > ImageProcessor.MaxBytes) return BadRequest("Image must be 1 byte to 5 MiB.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var profile = await LockedProfile(id, ct);
        if (profile == null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        if (!plan.Enabled) return Forbid();
        if (kind == "gallery" && profile.Gallery.Count >= plan.Limit)
            return Conflict(new { error = "Gallery limit reached", maximum = plan.Limit });

        await using var source = file.OpenReadStream();
        var bytes = await ImageProcessor.ConvertAsync(source, kind == "logo" ? 512 : 1600, ct);
        if (bytes == null) return BadRequest("Provide a valid still JPEG, PNG or WebP within image limits.");
        var media = Guid.NewGuid();
        var replaced = kind == "logo" ? profile.LogoMediaId : null;
        if (kind == "logo") profile.UpdateLogo(media);
        else profile.AddImage(media, plan.Limit);
        try
        {
            await storage.SaveAsync(id, media, bytes, ct);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            DeleteFile(id, media);
            throw;
        }
        await tx.CommitAsync(ct);
        if (replaced.HasValue) DeleteFile(id, replaced.Value);
        var url = MediaUrl(profile, media, true);
        return Created(url, new { mediaId = media, url });
    }

    private void DeleteFile(Guid tenant, Guid media)
    {
        try { storage.Delete(tenant, media); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Orphaned media {MediaId} requires cleanup", media);
        }
    }

    [HttpDelete("media/{media:guid}")]
    public async Task<IActionResult> DeleteMedia(Guid id, Guid media, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var profile = await LockedProfile(id, ct);
        if (profile == null) return NotFound();
        if (profile.LogoMediaId == media) profile.RemoveLogo();
        else if (!profile.RemoveImage(media)) return NotFound();
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        DeleteFile(id, media);
        return NoContent();
    }

    [HttpGet("media/{media:guid}")]
    public async Task<IActionResult> PrivateMedia(Guid id, Guid media, CancellationToken ct)
    {
        var profile = await OwnerProfile(id, ct);
        if (profile == null || (profile.LogoMediaId != media && !profile.Gallery.Contains(media)))
            return NotFound();
        return Serve(id, media);
    }

    [AllowAnonymous, HttpGet("~/api/v1/public/{slug}/media/{media:guid}")]
    public async Task<IActionResult> PublicMedia(string slug, Guid media, CancellationToken ct)
    {
        var key = slug.ToLowerInvariant();
        var profile = await db.BusinessProfiles.IgnoreQueryFilters().AsNoTracking().Include(p => p.Tenant)
            .SingleOrDefaultAsync(p => p.IsPublished && p.Tenant.Slug == key &&
                p.Tenant.Status == TenantStatus.Active, ct);
        if (profile == null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        if (!plan.Enabled || (profile.LogoMediaId != media && !profile.Gallery.Take(plan.Limit).Contains(media)))
            return NotFound();
        return Serve(profile.TenantId, media);
    }

    private IActionResult Serve(Guid tenant, Guid media)
    {
        var stream = storage.Open(tenant, media);
        Response.Headers.XContentTypeOptions = "nosniff";
        return stream == null ? NotFound() : File(stream, "image/webp");
    }
}
