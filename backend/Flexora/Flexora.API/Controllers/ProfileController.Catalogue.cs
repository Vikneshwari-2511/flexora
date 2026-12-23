using System.ComponentModel.DataAnnotations;
using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Enums;
using Flexora.Infrastructure.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

public sealed partial class ProfileController
{
    private const string Catalogue = "~/api/v1/business/{id:guid}/catalogue";
    private const string Item = Catalogue + "/{itemId:guid}";
    private const string Storefront = "~/api/v1/public/{slug}/catalogue";

    public sealed class ItemInput
    {
        [Required, RegularExpression("Product|Service")] public required string Kind { get; init; }
        [Required, MaxLength(150)] public required string Name { get; init; }
        [MaxLength(2000)] public string? Description { get; init; }
        public decimal? Price { get; init; }
        public required bool IsEnabled { get; init; }
        public required bool IsAvailable { get; init; }
    }

    private static object Card(CatalogueItem item, string path) => new
    {
        item.Id, kind = item.Kind.ToString(), item.Name, item.Description, item.Price,
        currency = "INR", item.IsEnabled, item.IsAvailable,
        imageUrl = item.ImageId.HasValue ? $"{path}/{item.Id}/image" : null
    };

    [HttpGet(Catalogue)]
    public async Task<IActionResult> OwnerCatalogue(Guid id, CancellationToken ct)
    {
        var profile = await OwnerProfile(id, ct);
        if (profile == null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        return Ok(await OwnerItems(id, plan.CatalogueLimit, ct));
    }

    private async Task<object> OwnerItems(Guid id, int limit, CancellationToken ct)
    {
        var items = await db.CatalogueItems.AsNoTracking().Where(i => i.TenantId == id)
            .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id).ToListAsync(ct);
        return new { limit, items = items.Select(i => Card(i, $"/api/v1/business/{id}/catalogue")) };
    }

    [HttpPost(Catalogue)]
    public Task<IActionResult> AddItem(Guid id, ItemInput request, CancellationToken ct) =>
        SaveItem(id, null, request, ct);

    [HttpPut(Item)]
    public Task<IActionResult> EditItem(Guid id, Guid itemId, ItemInput request, CancellationToken ct) =>
        SaveItem(id, itemId, request, ct);

    private async Task<IActionResult> SaveItem(Guid id, Guid? itemId, ItemInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var profile = await LockedProfile(id, ct);
        if (profile == null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        if (!plan.Enabled) return Forbid();
        var kind = Enum.Parse<CatalogueKind>(input.Kind);
        CatalogueItem item;
        try
        {
            if (itemId is Guid key)
            {
                var found = await db.CatalogueItems.SingleOrDefaultAsync(i => i.Id == key, ct);
                if (found == null) return NotFound();
                item = found;
                item.Update(kind, input.Name, input.Description, input.Price, input.IsEnabled, input.IsAvailable);
            }
            else
            {
                if (await db.CatalogueItems.CountAsync(ct) >= plan.CatalogueLimit)
                    return Conflict(new { error = "Catalogue limit reached", maximum = plan.CatalogueLimit });
                item = new CatalogueItem(id, kind, input.Name, input.Description, input.Price,
                    input.IsEnabled, input.IsAvailable);
                db.CatalogueItems.Add(item);
            }
        }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return StatusCode(itemId.HasValue ? 200 : 201, Card(item, $"/api/v1/business/{id}/catalogue"));
    }

    [HttpDelete(Item)]
    public Task<IActionResult> DeleteItem(Guid id, Guid itemId, CancellationToken ct) =>
        RemoveItem(id, itemId, false, ct);

    [HttpDelete(Item + "/image")]
    public Task<IActionResult> DeleteItemImage(Guid id, Guid itemId, CancellationToken ct) =>
        RemoveItem(id, itemId, true, ct);

    private async Task<IActionResult> RemoveItem(Guid id, Guid itemId, bool imageOnly, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await LockedProfile(id, ct) == null) return NotFound();
        var item = await db.CatalogueItems.SingleOrDefaultAsync(i => i.Id == itemId, ct);
        if (item == null) return NotFound();
        var previous = item.ImageId;
        if (imageOnly)
        {
            if (!previous.HasValue) return NotFound();
            item.SetImage(null);
        }
        else db.CatalogueItems.Remove(item);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        if (previous.HasValue) DeleteFile(id, previous.Value);
        return NoContent();
    }

    [HttpPost(Item + "/image")]
    [RequestSizeLimit(ImageProcessor.MaxBytes + 65536)]
    public async Task<IActionResult> ItemUpload(Guid id, Guid itemId, IFormFile file, CancellationToken ct)
    {
        if (file.Length is <= 0 or > ImageProcessor.MaxBytes) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var profile = await LockedProfile(id, ct);
        if (profile == null) return NotFound();
        if (!await access.CanPublishAsync(profile.Tenant, ct)) return Forbid();
        var item = await db.CatalogueItems.SingleOrDefaultAsync(i => i.Id == itemId, ct);
        if (item == null) return NotFound();
        await using var source = file.OpenReadStream();
        var bytes = await ImageProcessor.ConvertAsync(source, 1600, ct);
        if (bytes == null) return BadRequest("Invalid image.");
        var previous = item.ImageId;
        var media = Guid.NewGuid();
        item.SetImage(media);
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
        if (previous.HasValue) DeleteFile(id, previous.Value);
        return NoContent();
    }

    [HttpGet(Item + "/image")]
    public async Task<IActionResult> OwnerItemImage(Guid id, Guid itemId, CancellationToken ct)
    {
        if (await OwnerProfile(id, ct) == null) return NotFound();
        var image = await db.CatalogueItems.Where(i => i.Id == itemId).Select(i => i.ImageId).SingleOrDefaultAsync(ct);
        return image is Guid media ? Serve(id, media) : NotFound();
    }

    private async Task<List<CatalogueItem>?> VisibleItems(string slug, CancellationToken ct)
    {
        var key = slug.ToLowerInvariant();
        var profile = await db.BusinessProfiles.AsNoTracking().IgnoreQueryFilters().Include(p => p.Tenant)
            .SingleOrDefaultAsync(p => p.Tenant.Slug == key && p.Tenant.Status == TenantStatus.Active && p.IsPublished, ct);
        if (profile == null) return null;
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        if (!plan.Enabled) return null;
        return await PublishedItems(profile.TenantId, plan.CatalogueLimit, ct);
    }

    private Task<List<CatalogueItem>> PublishedItems(Guid tenantId, int limit, CancellationToken ct)
    {
        return db.CatalogueItems.IgnoreQueryFilters().AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.IsEnabled)
            .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id).Take(limit).ToListAsync(ct);
    }

    [AllowAnonymous, HttpGet(Storefront)]
    public async Task<IActionResult> PublicCatalogue(string slug, CancellationToken ct)
    {
        var items = await VisibleItems(slug, ct);
        return items == null ? NotFound() : Ok(items.Select(i => Card(i, $"/api/v1/public/{slug}/catalogue")));
    }

    [AllowAnonymous, HttpGet(Storefront + "/{itemId:guid}/image")]
    public async Task<IActionResult> PublicItemImage(string slug, Guid itemId, CancellationToken ct)
    {
        var item = (await VisibleItems(slug, ct))?.SingleOrDefault(i => i.Id == itemId);
        return item?.ImageId is Guid media ? Serve(item.TenantId, media) : NotFound();
    }
}
