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

    public DbSet<Enquiry> Enquiries => Set<Enquiry>();

    public DbSet<CatalogueItem> CatalogueItems => Set<CatalogueItem>();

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

        ConfigureTenantConcurrency(modelBuilder);
    }
    private static void ConfigureTenantConcurrency(
    ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantMember>()
            .Property(entity => entity.TenantId)
            .IsConcurrencyToken();

        modelBuilder.Entity<BusinessProfile>()
            .Property(entity => entity.TenantId)
            .IsConcurrencyToken();

        modelBuilder.Entity<Subscription>()
            .Property(entity => entity.TenantId)
            .IsConcurrencyToken();

        modelBuilder.Entity<SubscriptionItem>()
            .Property(entity => entity.TenantId)
            .IsConcurrencyToken();

        modelBuilder.Entity<SubscriptionHistory>()
            .Property(entity => entity.TenantId)
            .IsConcurrencyToken();

    }
    private void ApplyTenantQueryFilters(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Enquiry>()
            .HasQueryFilter(e => CurrentTenantId.HasValue && e.TenantId == CurrentTenantId);

        modelBuilder.Entity<CatalogueItem>()
            .HasQueryFilter(item => CurrentTenantId.HasValue && item.TenantId == CurrentTenantId);

        modelBuilder.Entity<Tenant>()
            .HasQueryFilter(tenant =>
                CurrentTenantId.HasValue &&
                tenant.Id == CurrentTenantId);

        modelBuilder.Entity<TenantMember>()
            .HasQueryFilter(member =>
                CurrentTenantId.HasValue &&
                member.TenantId == CurrentTenantId);

        modelBuilder.Entity<BusinessProfile>()
            .HasQueryFilter(profile =>
                CurrentTenantId.HasValue &&
                profile.TenantId == CurrentTenantId);

        modelBuilder.Entity<Subscription>()
            .HasQueryFilter(subscription =>
                CurrentTenantId.HasValue &&
                subscription.TenantId == CurrentTenantId);

        modelBuilder.Entity<SubscriptionItem>()
            .HasQueryFilter(item =>
                CurrentTenantId.HasValue &&
                item.TenantId == CurrentTenantId);

        modelBuilder.Entity<SubscriptionHistory>()
            .HasQueryFilter(history =>
                CurrentTenantId.HasValue &&
                history.TenantId == CurrentTenantId);
    }
}