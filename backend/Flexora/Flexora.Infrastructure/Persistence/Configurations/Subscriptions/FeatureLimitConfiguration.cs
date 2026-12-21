using Flexora.Domain.Entities.Subscriptions;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Subscriptions;

public sealed class FeatureLimitConfiguration
    : AuditableEntityConfiguration<FeatureLimit>
{
    public override void Configure(
        EntityTypeBuilder<FeatureLimit> builder)
    {
        base.Configure(builder);

        builder.ToTable("feature_limits", table =>
        {
            table.HasCheckConstraint(
                "ck_feature_limits_limit_value",
                "limit_value >= 0");
        });

        builder.Property(limit => limit.FeatureId)
            .HasColumnName("feature_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(limit => limit.LimitCode)
            .HasColumnName("limit_code")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(limit => limit.LimitValue)
            .HasColumnName("limit_value")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(limit => limit.Unit)
            .HasColumnName("unit")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(limit => new
        {
            limit.FeatureId,
            limit.LimitCode
        })
            .IsUnique()
            .HasDatabaseName(
                "ux_feature_limits_feature_id_limit_code");
    }
}