using Flexora.Domain.Entities.Subscriptions;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Subscriptions;

public sealed class FeaturePriceConfiguration
    : AuditableEntityConfiguration<FeaturePrice>
{
    public override void Configure(
        EntityTypeBuilder<FeaturePrice> builder)
    {
        base.Configure(builder);

        builder.ToTable("feature_prices", table =>
        {
            table.HasCheckConstraint(
                "ck_feature_prices_amount",
                "amount >= 0");

            table.HasCheckConstraint(
                "ck_feature_prices_effective_dates",
                "effective_to IS NULL OR effective_to > effective_from");

            table.HasCheckConstraint(
                "ck_feature_prices_currency",
                "currency ~ '^[A-Z]{3}$'");
        });

        ConfigureProperties(builder);

        ConfigureIndexes(builder);
    }

    private static void ConfigureProperties(
        EntityTypeBuilder<FeaturePrice> builder)
    {
        builder.Property(price => price.FeatureId)
            .HasColumnName("feature_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(price => price.Amount)
            .HasColumnName("amount")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(price => price.Currency)
            .HasColumnName("currency")
            .HasColumnType("character(3)")
            .IsRequired();

        builder.Property(price => price.BillingCycle)
            .HasColumnName("billing_cycle")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(price => price.EffectiveFrom)
            .HasColumnName("effective_from")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(price => price.EffectiveTo)
            .HasColumnName("effective_to")
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);
    }

    private static void ConfigureIndexes(
        EntityTypeBuilder<FeaturePrice> builder)
    {
        builder.HasIndex(price => new
        {
            price.FeatureId,
            price.BillingCycle,
            price.Currency,
            price.EffectiveFrom
        })
            .IsUnique()
            .HasDatabaseName(
                "ux_feature_prices_feature_cycle_currency_start");

        builder.HasIndex(price => new
        {
            price.FeatureId,
            price.BillingCycle,
            price.Currency
        })
            .IsUnique()
            .HasFilter("effective_to IS NULL")
            .HasDatabaseName(
                "ux_feature_prices_open_ended");

        builder.HasAlternateKey(price => new
        {
            price.FeatureId,
            price.Id
        })
            .HasName("ak_feature_prices_feature_id_id");
    }
}