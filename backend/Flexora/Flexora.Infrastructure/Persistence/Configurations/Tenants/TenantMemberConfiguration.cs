using Flexora.Domain.Entities.Tenants;
using Flexora.Infrastructure.Identity;
using Flexora.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Tenants;

public sealed class TenantMemberConfiguration
    : AuditableEntityConfiguration<TenantMember>
{
    public override void Configure(
        EntityTypeBuilder<TenantMember> builder)
    {
        base.Configure(builder);

        builder.ToTable("tenant_members");

        builder.Property(member => member.TenantId)
            .HasColumnName("tenant_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(member => member.UserId)
            .HasColumnName("user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(member => member.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(member => member.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        builder.Property(member => member.JoinedAt)
            .HasColumnName("joined_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tenant_members_users");

        builder.HasIndex(member => new
        {
            member.TenantId,
            member.UserId
        })
            .IsUnique()
            .HasDatabaseName(
                "ux_tenant_members_tenant_id_user_id");

        builder.HasIndex(member => new
        {
            member.UserId,
            member.IsActive
        })
            .HasDatabaseName(
                "ix_tenant_members_user_id_is_active");
    }
}