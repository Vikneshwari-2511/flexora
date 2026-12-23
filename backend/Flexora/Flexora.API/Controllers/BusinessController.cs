using System.ComponentModel.DataAnnotations;
using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Flexora.API.Controllers;

[ApiController, Authorize, Route("api/v1/business")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BusinessController(FlexoraDbContext db, ICurrentUserService user,
    CurrentTenantService current) : ControllerBase
{
    public sealed class CreateBusiness
    {
        [Required, MaxLength(150)] public required string Name { get; init; }
        [Required, MaxLength(100), RegularExpression("^[a-zA-Z0-9]+(-[a-zA-Z0-9]+)*$")]
        public required string Slug { get; init; }
        public required Guid CategoryId { get; init; }
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) =>
        Ok(await db.BusinessCategories.Where(c => c.IsActive).OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.Code }).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateBusiness request, CancellationToken ct)
    {
        if (!await db.BusinessCategories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, ct))
            return BadRequest(new { error = "Invalid category" });

        var tenant = new Tenant(request.Name, request.Slug);
        tenant.AddMember(user.GetRequiredUserId(), TenantRole.Owner);
        tenant.Activate();
        current.Bind(tenant.Id, tenant.Slug, TenantRole.Owner);
        db.Tenants.Add(tenant);
        db.BusinessProfiles.Add(new BusinessProfile(tenant.Id, request.CategoryId));
        try
        {
            // One EF transaction persists the tenant, owner and profile together.
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: "23505", ConstraintName: "ux_tenants_slug" })
        {
            return Conflict(new { error = "Slug unavailable" });
        }
        return CreatedAtAction(nameof(Get), new { id = tenant.Id }, new { tenant.Id, tenant.Name, tenant.Slug });
    }

    // Bootstrap only. A scoped filter cannot be applied until membership is verified.
    private IQueryable<Membership> Memberships()
    {
        var userId = user.GetRequiredUserId();
        return db.TenantMembers.IgnoreQueryFilters()
            .Where(m => m.UserId == userId && m.IsActive && m.Tenant.Status == TenantStatus.Active)
            .Select(m => new Membership { Id = m.TenantId, Name = m.Tenant.Name,
                Slug = m.Tenant.Slug, Role = m.Role });
    }

    private sealed class Membership
    {
        public Guid Id { get; init; }
        public required string Name { get; init; }
        public required string Slug { get; init; }
        public TenantRole Role { get; init; }
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await Memberships().OrderBy(m => m.Name)
            .Select(m => new { m.Id, m.Name, m.Slug, Role = m.Role.ToString() }).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var membership = await Memberships().SingleOrDefaultAsync(m => m.Id == id, ct);
        if (membership is null) return NotFound();
        current.Bind(id, membership.Slug, membership.Role);
        var profile = await db.BusinessProfiles.Select(p => new { p.Id, p.BusinessCategoryId })
            .SingleOrDefaultAsync(ct);
        return Ok(new { id, membership.Name, membership.Slug, Role = membership.Role.ToString(), profile });
    }
}
