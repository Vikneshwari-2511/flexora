using Flexora.Domain.Entities.Subscriptions;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Subscriptions;

public sealed class FeatureDependencyConfiguration
    : AuditableEntityConfiguration<FeatureDependency>
{
    public override void Configure(
        EntityTypeBuilder<FeatureDependency> builder)
    {
        base.Configure(builder);

        builder.ToTable("feature_dependencies", table =>
        {
            table.HasCheckConstraint(
                "ck_feature_dependencies_no_self_reference",
                "feature_id <> required_feature_id");
        });

        builder.Property(dependency => dependency.FeatureId)
            .HasColumnName("feature_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(dependency =>
                dependency.RequiredFeatureId)
            .HasColumnName("required_feature_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.HasOne(dependency =>
                dependency.RequiredFeature)
            .WithMany()
            .HasForeignKey(dependency =>
                dependency.RequiredFeatureId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_feature_dependencies_required_feature");

        builder.HasIndex(dependency => new
        {
            dependency.FeatureId,
            dependency.RequiredFeatureId
        })
            .IsUnique()
            .HasDatabaseName(
                "ux_feature_dependencies_feature_required");

        builder.HasIndex(dependency =>
                dependency.RequiredFeatureId)
            .HasDatabaseName(
                "ix_feature_dependencies_required_feature_id");
    }
}