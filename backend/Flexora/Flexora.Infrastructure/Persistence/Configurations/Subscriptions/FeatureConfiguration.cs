using Flexora.Domain.Entities.Subscriptions;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Subscriptions;

public sealed class FeatureConfiguration
    : AuditableEntityConfiguration<Feature>
{
    public override void Configure(
        EntityTypeBuilder<Feature> builder)
    {
        base.Configure(builder);

        builder.ToTable("features", table =>
        {
            table.HasCheckConstraint(
                "ck_features_display_order",
                "display_order >= 0");
        });

        ConfigureProperties(builder);

        ConfigureRelationships(builder);

        ConfigureIndexes(builder);
    }

    private static void ConfigureProperties(
        EntityTypeBuilder<Feature> builder)
    {
        builder.Property(feature => feature.Code)
            .HasColumnName("code")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(feature => feature.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(feature => feature.Description)
            .HasColumnName("description")
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(feature => feature.Category)
            .HasColumnName("category")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(feature => feature.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        builder.Property(feature => feature.IsBaseFeature)
            .HasColumnName("is_base_feature")
            .IsRequired();

        builder.Property(feature => feature.DisplayOrder)
            .HasColumnName("display_order")
            .IsRequired();
    }

    private static void ConfigureRelationships(
        EntityTypeBuilder<Feature> builder)
    {
        builder.HasMany(feature => feature.Prices)
            .WithOne(price => price.Feature)
            .HasForeignKey(price => price.FeatureId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_feature_prices_features");

        builder.Navigation(feature => feature.Prices)
            .HasField("_prices")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(feature => feature.Dependencies)
            .WithOne(dependency => dependency.Feature)
            .HasForeignKey(dependency => dependency.FeatureId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName(
                "fk_feature_dependencies_features");

        builder.Navigation(feature => feature.Dependencies)
            .HasField("_dependencies")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(feature => feature.Limits)
            .WithOne(limit => limit.Feature)
            .HasForeignKey(limit => limit.FeatureId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_feature_limits_features");

        builder.Navigation(feature => feature.Limits)
            .HasField("_limits")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void ConfigureIndexes(
        EntityTypeBuilder<Feature> builder)
    {
        builder.HasIndex(feature => feature.Code)
            .IsUnique()
            .HasDatabaseName("ux_features_code");

        builder.HasIndex(feature => new
        {
            feature.IsActive,
            feature.DisplayOrder
        })
            .HasDatabaseName(
                "ix_features_is_active_display_order");

        builder.HasIndex(feature => feature.IsBaseFeature)
            .IsUnique()
            .HasFilter("is_base_feature = TRUE")
            .HasDatabaseName("ux_features_single_base_feature");
    }
}