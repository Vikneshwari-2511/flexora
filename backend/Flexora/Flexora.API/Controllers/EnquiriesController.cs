using Microsoft.AspNetCore.DataProtection;
using System.ComponentModel.DataAnnotations;
using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Enums;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

[ApiController, Authorize, Route("api/v1/enquiries/{id:guid}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EnquiriesController(FlexoraDbContext db, WebsiteAccess access,
    CurrentTenantService current, IDataProtectionProvider protection) : ControllerBase
{
    public sealed class Submission
    {
        [Required, MaxLength(100)] public required string Name { get; init; }
        [MaxLength(254)] public string? Email { get; init; }
        [MaxLength(16)] public string? Phone { get; init; }
        [Required, MaxLength(2000)] public required string Message { get; init; }
        public Guid? ItemId { get; init; }
        [MaxLength(120)] public string? Venue { get; init; }
        [MaxLength(120)] public string? Ceremony { get; init; }
        public Guid? SlotId { get; init; }
        public string? Website { get; init; }
    }

    public sealed class StatusInput
    {
        [Required, RegularExpression("New|Contacted|Converted|Closed")]
        public required string Status { get; init; }
    }

    [AllowAnonymous, HttpPost("~/api/v1/public/{slug}/enquiries")]
    [EnableRateLimiting("enquiries"), RequestSizeLimit(32768)]
    public async Task<IActionResult> Submit(string slug, Submission input, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(input.Website)) return NoContent();
        var key = slug.ToLowerInvariant();
        var profile = await db.BusinessProfiles.AsNoTracking().IgnoreQueryFilters().Include(p => p.Tenant).Include(p => p.BusinessCategory)
            .SingleOrDefaultAsync(p => p.Tenant.Slug == key && p.Tenant.Status == TenantStatus.Active &&
                p.IsPublished, ct);
        if (profile == null) return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant, ct);
        if (!plan.Enabled) return NotFound();

        // Only the verified public site determines the destination. No membership is granted.
        current.BindWithoutMembership(profile.TenantId, profile.Tenant.Slug);
        CatalogueItem? item = null;
        if (input.ItemId is Guid itemId)
        {
            item = await db.CatalogueItems.AsNoTracking().Where(i => i.IsEnabled)
                .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id).Take(plan.CatalogueLimit)
                .SingleOrDefaultAsync(i => i.Id == itemId, ct);
            if (item == null) return NotFound();
        }
        try
        {
            db.Enquiries.Add(new Enquiry(profile.TenantId, input.Name, input.Email,
                input.Phone, input.Message, item));
        }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        await using var transaction=await db.Database.BeginTransactionAsync(ct);
        if(input.SlotId is Guid slot)
        {
            var bridal = profile.BusinessCategory.Code == "BRIDAL";
            if(!bridal && (!plan.Booking || profile.BusinessCategory.Code is not ("DOCTOR" or "THERAPY" or "PHYSIO")))return Forbid();
            if(bridal && (string.IsNullOrWhiteSpace(input.Venue) || string.IsNullOrWhiteSpace(input.Ceremony) || item?.IsAvailable == false))
                return BadRequest(new {error="Enter venue, ceremony and ready-by time and select an available package."});
            var status = bridal ? "Requested" : "Booked";
            var label = bridal ? $"{input.Name} · {input.Phone ?? input.Email} · {item?.Name} · {input.Venue} · {input.Ceremony}" : input.Name;
            var count=await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE studio_records SET status={status}, label={label}, amount={(bridal ? (item?.Price ?? 0m) : 0m)},
                contact_phone={(bridal ? input.Phone : null)},contact_email={(bridal ? input.Email : null)}
                WHERE tenant_id={profile.TenantId} AND id={slot} AND kind='Appointment' AND status='Open' AND due>now()
                """,ct);
            if(count!=1)return Conflict(new {error="Time unavailable. Refresh and select another slot."});
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        if(input.SlotId is Guid booking && profile.BusinessCategory.Code=="BRIDAL")
            return Ok(new {ticket=Tickets.Protect(booking.ToString(),TimeSpan.FromDays(365))});
        return NoContent();
    }

    private ITimeLimitedDataProtector Tickets => protection.CreateProtector("Flexora.BridalStatus.v1").ToTimeLimitedDataProtector();
    public record TicketInput([Required,MaxLength(1024)] string Ticket);

    [AllowAnonymous,HttpPost("~/api/v1/public/bridal-status")]
    public async Task<IActionResult> BookingUpdate(TicketInput input,CancellationToken ct)
    {
        Guid booking;
        try { if(!Guid.TryParse(Tickets.Unprotect(input.Ticket),out booking))return NotFound(); }
        catch(System.Security.Cryptography.CryptographicException){return NotFound();}
        var state=await db.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM studio_records WHERE id={booking} AND kind='Appointment'").SingleOrDefaultAsync(ct);
        return state==null?NotFound():Ok(new {status=state});
    }

    [HttpGet]
    public async Task<IActionResult> Inbox(Guid id, CancellationToken ct,
        [FromQuery, Range(1, 1000000)] int page = 1,
        [FromQuery, Range(1, 100)] int size = 20,
        [FromQuery, RegularExpression("New|Contacted|Converted|Closed")] string? status = null)
    {
        if (!await access.BindMemberAsync(id, ct) || current.Role != TenantRole.Owner) return NotFound();
        var query = db.Enquiries.AsNoTracking();
        if (status != null)
        {
            var filter = Enum.Parse<EnquiryStatus>(status);
            query = query.Where(e => e.Status == filter);
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id)
            .Skip((page - 1) * size).Take(size)
            .Select(e => new { e.Id, e.Name, e.Email, e.Phone, e.Message, e.ItemId, e.ItemName,
                status = e.Status.ToString(), e.CreatedAt, e.UpdatedAt }).ToListAsync(ct);
        return Ok(new { total, page, size, items });
    }

    [HttpPatch("{enquiryId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, Guid enquiryId, StatusInput input, CancellationToken ct)
    {
        if (!await access.BindMemberAsync(id, ct) || current.Role != TenantRole.Owner) return NotFound();
        var enquiry = await db.Enquiries.SingleOrDefaultAsync(e => e.Id == enquiryId, ct);
        if (enquiry == null) return NotFound();
        enquiry.ChangeStatus(Enum.Parse<EnquiryStatus>(input.Status));
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
