using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Entities.Tenants;
using Flexora.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Flexora.Infrastructure.Persistence;

public sealed class FlexoraDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    private readonly ICurrentTenantService _currentTenantService;

    public FlexoraDbContext(
        DbContextOptions<FlexoraDbContext> options,
        ICurrentTenantService currentTenantService)
        : base(options)
    {
        _currentTenantService = currentTenantService;
    }

    public Guid? CurrentTenantId
        => _currentTenantService.TenantId;

    #region Tenant Management

    public DbSet<Tenant> Tenants
        => Set<Tenant>();

    public DbSet<TenantMember> TenantMembers
        => Set<TenantMember>();

    #endregion

    #region Business Management

    public DbSet<BusinessCategory> BusinessCategories
        => Set<BusinessCategory>();

    public DbSet<BusinessProfile> BusinessProfiles
        => Set<BusinessProfile>();

    #endregion

    #region Feature Management

    public DbSet<Feature> Features
        => Set<Feature>();

    public DbSet<FeaturePrice> FeaturePrices
        => Set<FeaturePrice>();

    public DbSet<FeatureDependency> FeatureDependencies
        => Set<FeatureDependency>();

    public DbSet<FeatureLimit> FeatureLimits
        => Set<FeatureLimit>();

    #endregion

    #region Subscription Management

    public DbSet<Subscription> Subscriptions
        => Set<Subscription>();

    public DbSet<SubscriptionItem> SubscriptionItems
        => Set<SubscriptionItem>();

    public DbSet<SubscriptionHistory> SubscriptionHistories
        => Set<SubscriptionHistory>();

    #endregion

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(FlexoraDbContext).Assembly);

        ApplyTenantQueryFilters(modelBuilder);
    }

    private void ApplyTenantQueryFilters(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>()
            .HasQueryFilter(tenant =>
                CurrentTenantId.HasValue &&
                tenant.Id == CurrentTenantId.Value);

        modelBuilder.Entity<TenantMember>()
            .HasQueryFilter(member =>
                CurrentTenantId.HasValue &&
                member.TenantId == CurrentTenantId.Value);

        modelBuilder.Entity<BusinessProfile>()
            .HasQueryFilter(profile =>
                CurrentTenantId.HasValue &&
                profile.TenantId == CurrentTenantId.Value);

        modelBuilder.Entity<Subscription>()
            .HasQueryFilter(subscription =>
                CurrentTenantId.HasValue &&
                subscription.TenantId == CurrentTenantId.Value);

        modelBuilder.Entity<SubscriptionItem>()
            .HasQueryFilter(item =>
                CurrentTenantId.HasValue &&
                item.TenantId == CurrentTenantId.Value);

        modelBuilder.Entity<SubscriptionHistory>()
            .HasQueryFilter(history =>
                CurrentTenantId.HasValue &&
                history.TenantId == CurrentTenantId.Value);
    }
}