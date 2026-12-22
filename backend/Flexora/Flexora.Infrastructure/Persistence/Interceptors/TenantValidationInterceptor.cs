using Flexora.Application.Common.Exceptions;
using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Flexora.Infrastructure.Persistence.Interceptors;

public sealed class TenantValidationInterceptor
    : SaveChangesInterceptor
{
    private readonly ICurrentTenantService _currentTenantService;

    public TenantValidationInterceptor(
        ICurrentTenantService currentTenantService)
    {
        _currentTenantService = currentTenantService;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ValidateChanges(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        ValidateChanges(eventData.Context);

        return base.SavingChangesAsync(
            eventData,
            result,
            cancellationToken);
    }

    private void ValidateChanges(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var entries = context.ChangeTracker
            .Entries()
            .Where(entry =>
                entry.State == EntityState.Added ||
                entry.State == EntityState.Modified ||
                entry.State == EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            ValidateSubscriptionHistory(entry);

            if (entry.Entity is Tenant tenant)
            {
                ValidateTenant(tenant);
            }

            if (entry.Entity is ITenantEntity tenantEntity)
            {
                ValidateTenantEntity(entry, tenantEntity);
            }
        }
    }

    private void ValidateTenant(Tenant tenant)
    {
        var currentTenantId = GetRequiredTenantId();

        if (tenant.Id != currentTenantId)
        {
            throw new TenantAccessException(
                "Tenant ownership validation failed.");
        }
    }

    private void ValidateTenantEntity(
        EntityEntry entry,
        ITenantEntity tenantEntity)
    {
        var currentTenantId = GetRequiredTenantId();

        if (tenantEntity.TenantId == Guid.Empty)
        {
            throw new TenantAccessException(
                "Tenant ID is required.");
        }

        if (tenantEntity.TenantId != currentTenantId)
        {
            throw new TenantAccessException(
                "Cross-tenant operations are forbidden.");
        }

        if (entry.State == EntityState.Modified ||
            entry.State == EntityState.Deleted)
        {
            var tenantProperty =
                entry.Property(nameof(ITenantEntity.TenantId));

            if (tenantProperty.OriginalValue is not Guid originalTenantId ||
                originalTenantId != currentTenantId)
            {
                throw new TenantAccessException(
                    "Original tenant ownership validation failed.");
            }

            if (entry.State == EntityState.Modified &&
                tenantProperty.IsModified)
            {
                throw new TenantAccessException(
                    "Changing tenant ownership is forbidden.");
            }
        }
    }

    private Guid GetRequiredTenantId()
    {
        var tenantId = _currentTenantService.TenantId;

        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            throw new TenantAccessException(
                "A verified tenant context is required.");
        }

        return tenantId.Value;
    }

    private static void ValidateSubscriptionHistory(
        EntityEntry entry)
    {
        if (entry.Entity is SubscriptionHistory &&
            (entry.State == EntityState.Modified ||
             entry.State == EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Subscription history records cannot be modified " +
                "or deleted.");
        }
    }
}