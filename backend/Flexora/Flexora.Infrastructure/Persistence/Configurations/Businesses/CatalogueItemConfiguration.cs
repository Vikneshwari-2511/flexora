using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Entities.Tenants;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Businesses;

public sealed class CatalogueItemConfiguration : AuditableEntityConfiguration<CatalogueItem>
{
    public override void Configure(EntityTypeBuilder<CatalogueItem> b)
    {
        base.Configure(b);
        b.ToTable("catalogue_items", t => t.HasCheckConstraint("ck_catalogue_price", "price >= 0"));
        b.Property(x => x.TenantId).HasColumnName("tenant_id").IsConcurrencyToken();
        b.Property(x => x.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(12);
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(150);
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(12, 2);
        b.Property(x => x.IsEnabled).HasColumnName("is_enabled");
        b.Property(x => x.IsAvailable).HasColumnName("is_available");
        b.Property(x => x.ImageId).HasColumnName("image_id");
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TenantId, x.CreatedAt, x.Id });
    }
}
