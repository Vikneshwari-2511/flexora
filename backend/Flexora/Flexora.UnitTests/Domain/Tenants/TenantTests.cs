using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Tenants;

public class TenantTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateTenant()
    {
        // Arrange
        var name = "Priya Bridal Studio";
        var slug = "priya-bridal-studio";

        // Act
        var tenant = new Tenant(name, slug);

        // Assert
        Assert.NotEqual(Guid.Empty, tenant.Id);
        Assert.Equal(name, tenant.Name);
        Assert.Equal(slug, tenant.Slug);
        Assert.Equal(TenantStatus.Pending, tenant.Status);
        Assert.Null(tenant.DeactivatedAt);
        Assert.Empty(tenant.Members);
    }

    [Fact]
    public void Constructor_ShouldTrimBusinessName()
    {
        var tenant = new Tenant(
            "  Priya Bridal Studio  ",
            "priya-bridal");

        Assert.Equal("Priya Bridal Studio", tenant.Name);
    }

    [Fact]
    public void Constructor_ShouldNormalizeSlug()
    {
        var tenant = new Tenant(
            "Priya Bridal Studio",
            "  PRIYA-BRIDAL  ");

        Assert.Equal("priya-bridal", tenant.Slug);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_WithInvalidName_ShouldThrowException(
        string? name)
    {
        Assert.Throws<ArgumentException>(() =>
            new Tenant(name!, "priya-bridal"));
    }

    [Fact]
    public void Constructor_WithLongName_ShouldThrowException()
    {
        var name = new string('A', 151);

        Assert.Throws<ArgumentException>(() =>
            new Tenant(name, "priya-bridal"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("priya bridal")]
    [InlineData("priya@bridal")]
    [InlineData("-priya-bridal")]
    [InlineData("priya-bridal-")]
    [InlineData("priya--bridal")]
    [InlineData("priya_bridal")]
    public void Constructor_WithInvalidSlug_ShouldThrowException(
        string? slug)
    {
        Assert.Throws<ArgumentException>(() =>
            new Tenant("Priya Bridal", slug!));
    }

    [Fact]
    public void Constructor_WithLongSlug_ShouldThrowException()
    {
        var slug = new string('a', 101);

        Assert.Throws<ArgumentException>(() =>
            new Tenant("Priya Bridal", slug));
    }

    [Fact]
    public void UpdateName_WithValidName_ShouldUpdateName()
    {
        var tenant = CreateTenant();

        tenant.UpdateName("Priya Premium Bridal Studio");

        Assert.Equal("Priya Premium Bridal Studio", tenant.Name);
    }

    [Fact]
    public void UpdateName_WithEmptyName_ShouldThrowException()
    {
        var tenant = CreateTenant();

        Assert.Throws<ArgumentException>(() =>
            tenant.UpdateName(""));

        Assert.Equal("Priya Bridal Studio", tenant.Name);
    }

    [Fact]
    public void Activate_WithPendingTenant_ShouldActivateTenant()
    {
        var tenant = CreateTenant();

        tenant.Activate();

        Assert.Equal(TenantStatus.Active, tenant.Status);
    }

    [Fact]
    public void Activate_WithActiveTenant_ShouldThrowException()
    {
        var tenant = CreateTenant();

        tenant.Activate();

        Assert.Throws<InvalidOperationException>(() =>
            tenant.Activate());
    }

    [Fact]
    public void Suspend_WithActiveTenant_ShouldSuspendTenant()
    {
        var tenant = CreateTenant();

        tenant.Activate();
        tenant.Suspend();

        Assert.Equal(TenantStatus.Suspended, tenant.Status);
    }

    [Fact]
    public void Suspend_WithPendingTenant_ShouldThrowException()
    {
        var tenant = CreateTenant();

        Assert.Throws<InvalidOperationException>(() =>
            tenant.Suspend());
    }

    [Fact]
    public void Deactivate_ShouldDeactivateTenant()
    {
        var tenant = CreateTenant();

        tenant.Activate();
        tenant.Deactivate();

        Assert.Equal(TenantStatus.Deactivated, tenant.Status);
        Assert.NotNull(tenant.DeactivatedAt);
    }

    [Fact]
    public void Deactivate_AlreadyDeactivated_ShouldThrowException()
    {
        var tenant = CreateTenant();

        tenant.Deactivate();

        Assert.Throws<InvalidOperationException>(() =>
            tenant.Deactivate());
    }

    [Fact]
    public void Activate_AfterDeactivation_ShouldClearDeactivatedAt()
    {
        var tenant = CreateTenant();

        tenant.Deactivate();
        tenant.Activate();

        Assert.Equal(TenantStatus.Active, tenant.Status);
        Assert.Null(tenant.DeactivatedAt);
    }

    private static Tenant CreateTenant()
    {
        return new Tenant(
            "Priya Bridal Studio",
            "priya-bridal");
    }
}