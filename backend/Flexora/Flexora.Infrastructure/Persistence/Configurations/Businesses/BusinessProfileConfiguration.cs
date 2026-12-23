using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.ValueObjects;
using Flexora.Infrastructure.Persistence.Comparers;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Flexora.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Businesses;

public sealed class BusinessProfileConfiguration
    : AuditableEntityConfiguration<BusinessProfile>
{
    public override void Configure(
        EntityTypeBuilder<BusinessProfile> builder)
    {
        base.Configure(builder);

        builder.ToTable("business_profiles");

        ConfigureProperties(builder);

        ConfigureAddress(builder);

        ConfigureSocialLinks(builder);

        ConfigureWorkingHours(builder);

        ConfigureRelationships(builder);

        ConfigureIndexes(builder);
    }

    private static void ConfigureProperties(
        EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.Property(profile => profile.TenantId)
            .HasColumnName("tenant_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(profile => profile.BusinessCategoryId)
            .HasColumnName("business_category_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(p => p.Template).HasColumnName("template").HasMaxLength(20).HasDefaultValue("Classic");
        builder.Property(p => p.BrandColor).HasColumnName("brand_color").HasMaxLength(7).HasDefaultValue("#006958");
        builder.Property(p => p.HeadingFont).HasColumnName("heading_font").HasMaxLength(20).HasDefaultValue("Modern");
        builder.Property(p => p.Headline).HasColumnName("headline").HasMaxLength(120);
        builder.Property(p => p.TamilHeadline).HasColumnName("tamil_headline").HasMaxLength(120);
        builder.Property(p => p.TamilDescription).HasColumnName("tamil_description").HasMaxLength(2000);
        builder.Property(p => p.BannerId).HasColumnName("banner_id");

        builder.Property(profile => profile.IsPublished)
            .HasColumnName("is_published")
            .HasDefaultValue(false);

        builder.Property(profile => profile.Description)
            .HasColumnName("description")
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(profile => profile.Email)
            .HasColumnName("email")
            .HasMaxLength(254)
            .IsRequired(false);

        builder.Property(profile => profile.Phone)
            .HasColumnName("phone")
            .HasMaxLength(20)
            .IsRequired(false);

        builder.Property(profile => profile.WhatsAppNumber)
            .HasColumnName("whatsapp_number")
            .HasMaxLength(20)
            .IsRequired(false);

        builder.Ignore(profile => profile.Gallery);
        builder.Property<List<Guid>>("_gallery")
            .HasColumnName("gallery_media_ids")
            .HasColumnType("uuid[]")
            .HasDefaultValueSql("ARRAY[]::uuid[]")
            .IsRequired();

        builder.Property(profile => profile.LogoMediaId)
            .HasColumnName("logo_media_id")
            .HasColumnType("uuid")
            .IsRequired(false);

        builder.Property(profile => profile.TimeZone)
            .HasColumnName("timezone")
            .HasMaxLength(64)
            .IsRequired();
    }

    private static void ConfigureAddress(
        EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.ComplexProperty(profile => profile.Address, address =>
        {
            address.IsRequired(false);
            address.Property<bool>("IsPresent").HasColumnName("address_present").IsRequired();
            address.Property(value => value.AddressLine)
                .HasColumnName("address_line")
                .HasMaxLength(500);

            address.Property(value => value.City)
                .HasColumnName("city")
                .HasMaxLength(100);

            address.Property(value => value.State)
                .HasColumnName("state")
                .HasMaxLength(100);

            address.Property(value => value.Country)
                .HasColumnName("country")
                .HasMaxLength(100);

            address.Property(value => value.PostalCode)
                .HasColumnName("postal_code")
                .HasMaxLength(15);
        });

    }

    private static void ConfigureSocialLinks(
        EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.Property(profile => profile.SocialLinks!)
            .HasColumnName("social_links")
            .HasColumnType("jsonb")
            .HasConversion(new SocialLinksConverter())
            .IsRequired(false);
    }
    private static void ConfigureWorkingHours(
        EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.Ignore(profile => profile.WorkingHours);

        var workingHoursProperty =
            builder.Property<List<WorkingHours>>("_workingHours")
                .HasField("_workingHours")
                .HasColumnName("working_hours")
                .HasColumnType("jsonb")
                .HasConversion(new WorkingHoursConverter())
                .UsePropertyAccessMode(PropertyAccessMode.Field)
                .IsRequired();

        workingHoursProperty.Metadata.SetValueComparer(
            new WorkingHoursComparer());
    }

    private static void ConfigureRelationships(
        EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.HasOne(profile => profile.Tenant)
            .WithOne()
            .HasForeignKey<BusinessProfile>(
                profile => profile.TenantId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_business_profiles_tenants");

        builder.HasOne(profile => profile.BusinessCategory)
            .WithMany()
            .HasForeignKey(
                profile => profile.BusinessCategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName(
                "fk_business_profiles_business_categories");
    }

    private static void ConfigureIndexes(
        EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.HasIndex(profile => profile.TenantId)
            .IsUnique()
            .HasDatabaseName(
                "ux_business_profiles_tenant_id");

        builder.HasIndex(profile => profile.BusinessCategoryId)
            .HasDatabaseName(
                "ix_business_profiles_business_category_id");
    }
}