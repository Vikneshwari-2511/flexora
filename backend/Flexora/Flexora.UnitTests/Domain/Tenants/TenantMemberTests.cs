using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Tenants;

public class TenantMemberTests
{
    [Fact]
    public void AddMember_WithValidUser_ShouldAddMember()
    {
        // Arrange
        var tenant = CreateTenant();
        var userId = Guid.NewGuid();

        // Act
        var member = tenant.AddMember(
            userId,
            TenantRole.Owner);

        // Assert
        Assert.Single(tenant.Members);
        Assert.Equal(tenant.Id, member.TenantId);
        Assert.Equal(userId, member.UserId);
        Assert.Equal(TenantRole.Owner, member.Role);
        Assert.True(member.IsActive);
        Assert.NotEqual(Guid.Empty, member.Id);
        Assert.NotEqual(default(DateTimeOffset), member.JoinedAt);
    }

    [Fact]
    public void AddMember_WithDuplicateUser_ShouldThrowException()
    {
        var tenant = CreateTenant();
        var userId = Guid.NewGuid();

        tenant.AddMember(userId, TenantRole.Owner);

        Assert.Throws<InvalidOperationException>(() =>
            tenant.AddMember(userId, TenantRole.Staff));

        Assert.Single(tenant.Members);
    }

    [Fact]
    public void AddMember_WithEmptyUserId_ShouldThrowException()
    {
        var tenant = CreateTenant();

        Assert.Throws<ArgumentException>(() =>
            tenant.AddMember(Guid.Empty, TenantRole.Owner));

        Assert.Empty(tenant.Members);
    }

    [Fact]
    public void AddMember_WithInvalidRole_ShouldThrowException()
    {
        var tenant = CreateTenant();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            tenant.AddMember(Guid.NewGuid(), (TenantRole)999));

        Assert.Empty(tenant.Members);
    }

    [Theory]
    [InlineData(TenantRole.Owner)]
    [InlineData(TenantRole.Manager)]
    [InlineData(TenantRole.Staff)]
    public void AddMember_WithValidRole_ShouldAssignRole(
        TenantRole role)
    {
        var tenant = CreateTenant();

        var member = tenant.AddMember(Guid.NewGuid(), role);

        Assert.Equal(role, member.Role);
    }

    [Fact]
    public void AddMember_WithDifferentUsers_ShouldAddMultipleMembers()
    {
        var tenant = CreateTenant();

        tenant.AddMember(Guid.NewGuid(), TenantRole.Owner);
        tenant.AddMember(Guid.NewGuid(), TenantRole.Manager);
        tenant.AddMember(Guid.NewGuid(), TenantRole.Staff);

        Assert.Equal(3, tenant.Members.Count);
    }

    [Fact]
    public void ChangeRole_WithValidRole_ShouldUpdateRole()
    {
        var tenant = CreateTenant();

        var member = tenant.AddMember(
            Guid.NewGuid(),
            TenantRole.Staff);

        member.ChangeRole(TenantRole.Manager);

        Assert.Equal(TenantRole.Manager, member.Role);
    }

    [Fact]
    public void ChangeRole_WithInvalidRole_ShouldThrowException()
    {
        var tenant = CreateTenant();

        var member = tenant.AddMember(
            Guid.NewGuid(),
            TenantRole.Staff);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            member.ChangeRole((TenantRole)999));

        Assert.Equal(TenantRole.Staff, member.Role);
    }

    [Fact]
    public void Deactivate_ShouldDisableMember()
    {
        var tenant = CreateTenant();

        var member = tenant.AddMember(
            Guid.NewGuid(),
            TenantRole.Staff);

        member.Deactivate();

        Assert.False(member.IsActive);
    }

    [Fact]
    public void Activate_ShouldEnableMember()
    {
        var tenant = CreateTenant();

        var member = tenant.AddMember(
            Guid.NewGuid(),
            TenantRole.Staff);

        member.Deactivate();
        member.Activate();

        Assert.True(member.IsActive);
    }

    [Fact]
    public void SameUser_CanBelongToMultipleTenants()
    {
        var userId = Guid.NewGuid();

        var firstTenant = new Tenant(
            "Priya Bridal",
            "priya-bridal");

        var secondTenant = new Tenant(
            "Sweet Bakery",
            "sweet-bakery");

        var firstMember = firstTenant.AddMember(
            userId,
            TenantRole.Owner);

        var secondMember = secondTenant.AddMember(
            userId,
            TenantRole.Staff);

        Assert.NotEqual(
            firstMember.TenantId,
            secondMember.TenantId);

        Assert.Equal(firstMember.UserId, secondMember.UserId);
        Assert.Equal(TenantRole.Owner, firstMember.Role);
        Assert.Equal(TenantRole.Staff, secondMember.Role);
    }

    private static Tenant CreateTenant()
    {
        return new Tenant(
            "Priya Bridal Studio",
            "priya-bridal");
    }
}