using Flexora.Domain.Entities.Subscriptions;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Subscriptions;

public sealed class SubscriptionConfiguration
    : AuditableEntityConfiguration<Subscription>
{
    public override void Configure(
        EntityTypeBuilder<Subscription> builder)
    {
        base.Configure(builder);

        builder.ToTable("subscriptions", table =>
        {
            table.HasCheckConstraint(
                "ck_subscriptions_total_amount",
                "total_amount >= 0");

            table.HasCheckConstraint(
                "ck_subscriptions_dates",
                "end_date IS NULL OR " +
                "(start_date IS NOT NULL AND end_date >= start_date)");

            table.HasCheckConstraint(
                "ck_subscriptions_currency",
                "currency ~ '^[A-Z]{3}$'");
        });

        ConfigureProperties(builder);

        ConfigureRelationships(builder);

        ConfigureIndexes(builder);

        ConfigureConcurrency(builder);
    }

    private static void ConfigureProperties(
        EntityTypeBuilder<Subscription> builder)
    {
        builder.Property(subscription => subscription.TenantId)
            .HasColumnName("tenant_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(subscription => subscription.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(subscription => subscription.BillingCycle)
            .HasColumnName("billing_cycle")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(subscription => subscription.Currency)
            .HasColumnName("currency")
            .HasColumnType("character(3)")
            .IsRequired();

        builder.Property(subscription => subscription.TotalAmount)
            .HasColumnName("total_amount")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(subscription => subscription.StartDate)
            .HasColumnName("start_date")
            .HasColumnType("timestamp with time zone");

        builder.Property(subscription => subscription.EndDate)
            .HasColumnName("end_date")
            .HasColumnType("timestamp with time zone");

        builder.Property(subscription => subscription.CancelledAt)
            .HasColumnName("cancelled_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(subscription => subscription.PausedAt)
            .HasColumnName("paused_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(subscription => subscription.LastChangedAt)
            .HasColumnName("last_changed_at")
            .HasColumnType("timestamp with time zone");
    }

    private static void ConfigureRelationships(
        EntityTypeBuilder<Subscription> builder)
    {
        builder.HasOne(subscription => subscription.Tenant)
            .WithOne()
            .HasForeignKey<Subscription>(
                subscription => subscription.TenantId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_subscriptions_tenants");

        builder.HasMany(subscription => subscription.Items)
            .WithOne(item => item.Subscription)
            .HasForeignKey(item => new
            {
                item.TenantId,
                item.SubscriptionId
            })
            .HasPrincipalKey(subscription => new
            {
                subscription.TenantId,
                subscription.Id
            })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_subscription_items_subscriptions");

        builder.Navigation(subscription => subscription.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(subscription => subscription.History)
            .WithOne(history => history.Subscription)
            .HasForeignKey(history => new
            {
                history.TenantId,
                history.SubscriptionId
            })
            .HasPrincipalKey(subscription => new
            {
                subscription.TenantId,
                subscription.Id
            })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_subscription_history_subscriptions");

        builder.Navigation(subscription => subscription.History)
            .HasField("_history")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void ConfigureIndexes(
        EntityTypeBuilder<Subscription> builder)
    {
        builder.HasIndex(subscription => subscription.TenantId)
            .IsUnique()
            .HasDatabaseName("ux_subscriptions_tenant_id");

        builder.HasAlternateKey(subscription => new
        {
            subscription.TenantId,
            subscription.Id
        })
            .HasName("ak_subscriptions_tenant_id_id");
    }

    private static void ConfigureConcurrency(
        EntityTypeBuilder<Subscription> builder)
    {
        builder.Property<uint>("Version")
            .IsRowVersion();
    }
}