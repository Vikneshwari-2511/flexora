using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.ValueObjects;
using Flexora.Infrastructure.Identity;
using Flexora.Infrastructure.Persistence.Comparers;
using Flexora.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Subscriptions;

public sealed class SubscriptionHistoryConfiguration
    : IEntityTypeConfiguration<SubscriptionHistory>
{
    public void Configure(
        EntityTypeBuilder<SubscriptionHistory> builder)
    {
        builder.ToTable("subscription_history", table =>
        {
            table.HasCheckConstraint(
                "ck_subscription_history_previous_amount",
                "previous_amount >= 0");

            table.HasCheckConstraint(
                "ck_subscription_history_new_amount",
                "new_amount >= 0");
        });

        ConfigureProperties(builder);

        ConfigureSnapshots(builder);

        ConfigureRelationships(builder);

        ConfigureIndexes(builder);
    }

    private static void ConfigureProperties(
        EntityTypeBuilder<SubscriptionHistory> builder)
    {
        builder.HasKey(history => history.Id);

        builder.Property(history => history.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder.Property(history => history.TenantId)
            .HasColumnName("tenant_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(history => history.SubscriptionId)
            .HasColumnName("subscription_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(history => history.Action)
            .HasColumnName("action")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(history => history.PreviousStatus)
            .HasColumnName("previous_status")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(history => history.NewStatus)
            .HasColumnName("new_status")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(history => history.PreviousAmount)
            .HasColumnName("previous_amount")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(history => history.NewAmount)
            .HasColumnName("new_amount")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(history => history.Currency)
            .HasColumnName("currency")
            .HasColumnType("character(3)")
            .IsRequired();

        builder.Property(history => history.BillingCycle)
            .HasColumnName("billing_cycle")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(history => history.ChangedBy)
            .HasColumnName("changed_by")
            .HasColumnType("uuid")
            .IsRequired(false);

        builder.Property(history => history.ChangedAt)
            .HasColumnName("changed_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Ignore(history => history.AmountDifference);
    }

    private static void ConfigureSnapshots(
        EntityTypeBuilder<SubscriptionHistory> builder)
    {
        builder.Ignore(history => history.PreviousFeatures);

        builder.Ignore(history => history.NewFeatures);

        var previousFeatures =
            builder.Property<List<SubscriptionFeatureSnapshot>>(
                    "_previousFeatures")
                .HasField("_previousFeatures")
                .HasColumnName("previous_features")
                .HasColumnType("jsonb")
                .HasConversion(new SubscriptionSnapshotConverter())
                .UsePropertyAccessMode(PropertyAccessMode.Field)
                .IsRequired();

        previousFeatures.Metadata.SetValueComparer(
            new SubscriptionSnapshotComparer());

        var newFeatures =
            builder.Property<List<SubscriptionFeatureSnapshot>>(
                    "_newFeatures")
                .HasField("_newFeatures")
                .HasColumnName("new_features")
                .HasColumnType("jsonb")
                .HasConversion(new SubscriptionSnapshotConverter())
                .UsePropertyAccessMode(PropertyAccessMode.Field)
                .IsRequired();

        newFeatures.Metadata.SetValueComparer(
            new SubscriptionSnapshotComparer());
    }

    private static void ConfigureRelationships(
        EntityTypeBuilder<SubscriptionHistory> builder)
    {
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(history => history.ChangedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_subscription_history_changed_by");
    }

    private static void ConfigureIndexes(
        EntityTypeBuilder<SubscriptionHistory> builder)
    {
        builder.HasIndex(history => new
        {
            history.TenantId,
            history.ChangedAt
        })
            .HasDatabaseName(
                "ix_subscription_history_tenant_changed_at");

        builder.HasIndex(history => new
        {
            history.SubscriptionId,
            history.ChangedAt
        })
            .HasDatabaseName(
                "ix_subscription_history_subscription_changed_at");
    }
}