using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Entities.Tenants;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Businesses;

public sealed class EnquiryConfiguration : AuditableEntityConfiguration<Enquiry>
{
    public override void Configure(EntityTypeBuilder<Enquiry> b)
    {
        base.Configure(b);
        b.ToTable("enquiries", t => t.HasCheckConstraint("ck_enquiry_contact", "email IS NOT NULL OR phone IS NOT NULL"));
        b.Property(e => e.TenantId).HasColumnName("tenant_id").IsConcurrencyToken();
        b.Property(e => e.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(e => e.Email).HasColumnName("email").HasMaxLength(254);
        b.Property(e => e.Phone).HasColumnName("phone").HasMaxLength(16);
        b.Property(e => e.Message).HasColumnName("message").HasMaxLength(2000);
        b.Property(e => e.ItemId).HasColumnName("item_id");
        b.Property(e => e.ItemName).HasColumnName("item_name").HasMaxLength(150);
        b.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16);
        b.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(e => new { e.TenantId, e.CreatedAt, e.Id });
    }
}
