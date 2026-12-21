using Flexora.Domain.Entities.Subscriptions;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Subscriptions;

public sealed class SubscriptionItemConfiguration
    : AuditableEntityConfiguration<SubscriptionItem>
{
    public override void Configure(
        EntityTypeBuilder<SubscriptionItem> builder)
    {
        base.Configure(builder);

        builder.ToTable("subscription_items", table =>
        {
            table.HasCheckConstraint(
                "ck_subscription_items_unit_price",
                "unit_price >= 0");

            table.HasCheckConstraint(
                "ck_subscription_items_dates",
                "deactivated_at IS NULL OR " +
                "deactivated_at >= activated_at");
        });

        ConfigureProperties(builder);

        ConfigureRelationships(builder);

        ConfigureIndexes(builder);
    }

    private static void ConfigureProperties(
        EntityTypeBuilder<SubscriptionItem> builder)
    {
        builder.Property(item => item.TenantId)
            .HasColumnName("tenant_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(item => item.SubscriptionId)
            .HasColumnName("subscription_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(item => item.FeatureId)
            .HasColumnName("feature_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(item => item.FeaturePriceId)
            .HasColumnName("feature_price_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(item => item.UnitPrice)
            .HasColumnName("unit_price")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(item => item.ActivatedAt)
            .HasColumnName("activated_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(item => item.DeactivatedAt)
            .HasColumnName("deactivated_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        builder.Ignore(item => item.IsActive);
    }

    private static void ConfigureRelationships(
        EntityTypeBuilder<SubscriptionItem> builder)
    {
        builder.HasOne(item => item.Feature)
            .WithMany()
            .HasForeignKey(item => item.FeatureId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_subscription_items_features");

        builder.HasOne(item => item.FeaturePrice)
            .WithMany()
            .HasForeignKey(item => new
            {
                item.FeatureId,
                item.FeaturePriceId
            })
            .HasPrincipalKey(price => new
            {
                price.FeatureId,
                price.Id
            })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_subscription_items_feature_prices");
    }

    private static void ConfigureIndexes(
        EntityTypeBuilder<SubscriptionItem> builder)
    {
        builder.HasIndex(item => new
        {
            item.SubscriptionId,
            item.FeatureId
        })
            .IsUnique()
            .HasFilter("deactivated_at IS NULL")
            .HasDatabaseName(
                "ux_subscription_items_active_feature");

        builder.HasIndex(item => new
        {
            item.TenantId,
            item.FeatureId
        })
            .HasFilter("deactivated_at IS NULL")
            .HasDatabaseName(
                "ix_subscription_items_tenant_active_feature");
    }
}