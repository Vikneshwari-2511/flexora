using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flexora.Infrastructure.Persistence.Configurations.Identity;

public sealed class IdentityTableConfiguration :
    IEntityTypeConfiguration<IdentityUserRole<Guid>>,
    IEntityTypeConfiguration<IdentityUserClaim<Guid>>,
    IEntityTypeConfiguration<IdentityRoleClaim<Guid>>,
    IEntityTypeConfiguration<IdentityUserLogin<Guid>>,
    IEntityTypeConfiguration<IdentityUserToken<Guid>>
{
    public void Configure(
        EntityTypeBuilder<IdentityUserRole<Guid>> builder)
    {
        builder.ToTable("user_roles");

        builder.Property(entity => entity.UserId)
            .HasColumnName("user_id");

        builder.Property(entity => entity.RoleId)
            .HasColumnName("role_id");
    }

    public void Configure(
        EntityTypeBuilder<IdentityUserClaim<Guid>> builder)
    {
        builder.ToTable("user_claims");

        builder.Property(entity => entity.Id)
            .HasColumnName("id");

        builder.Property(entity => entity.UserId)
            .HasColumnName("user_id");

        builder.Property(entity => entity.ClaimType)
            .HasColumnName("claim_type");

        builder.Property(entity => entity.ClaimValue)
            .HasColumnName("claim_value");
    }

    public void Configure(
        EntityTypeBuilder<IdentityRoleClaim<Guid>> builder)
    {
        builder.ToTable("role_claims");

        builder.Property(entity => entity.Id)
            .HasColumnName("id");

        builder.Property(entity => entity.RoleId)
            .HasColumnName("role_id");

        builder.Property(entity => entity.ClaimType)
            .HasColumnName("claim_type");

        builder.Property(entity => entity.ClaimValue)
            .HasColumnName("claim_value");
    }

    public void Configure(
        EntityTypeBuilder<IdentityUserLogin<Guid>> builder)
    {
        builder.ToTable("user_logins");

        builder.Property(entity => entity.LoginProvider)
            .HasColumnName("login_provider");

        builder.Property(entity => entity.ProviderKey)
            .HasColumnName("provider_key");

        builder.Property(entity => entity.ProviderDisplayName)
            .HasColumnName("provider_display_name");

        builder.Property(entity => entity.UserId)
            .HasColumnName("user_id");
    }

    public void Configure(
        EntityTypeBuilder<IdentityUserToken<Guid>> builder)
    {
        builder.ToTable("user_tokens");

        builder.Property(entity => entity.UserId)
            .HasColumnName("user_id");

        builder.Property(entity => entity.LoginProvider)
            .HasColumnName("login_provider");

        builder.Property(entity => entity.Name)
            .HasColumnName("name");

        builder.Property(entity => entity.Value)
            .HasColumnName("value");
    }
}