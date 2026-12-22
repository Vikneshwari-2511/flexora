using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Flexora.Infrastructure.Persistence.Interceptors;

public sealed class AuditInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUserService _currentUserService;

    public AuditInterceptor(
        ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAuditInformation(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation(eventData.Context);

        return base.SavingChangesAsync(
            eventData,
            result,
            cancellationToken);
    }

    private void ApplyAuditInformation(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var userId = _currentUserService.UserId;

        var entries = context.ChangeTracker
            .Entries<AuditableEntity>()
            .Where(entry =>
                entry.State == EntityState.Added ||
                entry.State == EntityState.Modified)
            .ToList();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:

                    entry.Entity.SetCreationAudit(userId);

                    entry.Property(entity => entity.UpdatedAt)
                        .CurrentValue = null;

                    entry.Property(entity => entity.UpdatedBy)
                        .CurrentValue = null;

                    break;

                case EntityState.Modified:

                    entry.Property(entity => entity.CreatedAt)
                        .IsModified = false;

                    entry.Property(entity => entity.CreatedBy)
                        .IsModified = false;

                    entry.Entity.SetModificationAudit(userId);

                    break;
            }
        }
    }
}