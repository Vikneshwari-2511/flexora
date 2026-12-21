using Flexora.Domain.Entities.Businesses;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Businesses;

public sealed class BusinessCategoryConfiguration
    : AuditableEntityConfiguration<BusinessCategory>
{
    public override void Configure(
        EntityTypeBuilder<BusinessCategory> builder)
    {
        base.Configure(builder);

        builder.ToTable("business_categories");

        builder.Property(category => category.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(category => category.Code)
            .HasColumnName("code")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(category => category.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        builder.HasIndex(category => category.Code)
            .IsUnique()
            .HasDatabaseName("ux_business_categories_code");
    }
}