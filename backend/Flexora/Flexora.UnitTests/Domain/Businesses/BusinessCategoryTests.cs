using Flexora.Domain.Entities.Businesses;
using Xunit;

namespace Flexora.UnitTests.Domain.Businesses;

public class BusinessCategoryTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateCategory()
    {
        var category = new BusinessCategory(
            "Bridal Makeup",
            "BRIDAL_MAKEUP");

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("Bridal Makeup", category.Name);
        Assert.Equal("BRIDAL_MAKEUP", category.Code);
        Assert.True(category.IsActive);
    }

    [Fact]
    public void Constructor_ShouldNormalizeCategoryCode()
    {
        var category = new BusinessCategory(
            "Bakery",
            "  bakery  ");

        Assert.Equal("BAKERY", category.Code);
    }

    [Fact]
    public void Constructor_ShouldTrimCategoryName()
    {
        var category = new BusinessCategory(
            "  Bakery  ",
            "BAKERY");

        Assert.Equal("Bakery", category.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidName_ShouldThrowException(
        string? name)
    {
        Assert.Throws<ArgumentException>(() =>
            new BusinessCategory(name!, "BAKERY"));
    }

    [Fact]
    public void Constructor_WithLongName_ShouldThrowException()
    {
        var name = new string('A', 101);

        Assert.Throws<ArgumentException>(() =>
            new BusinessCategory(name, "BAKERY"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("BRIDAL MAKEUP")]
    [InlineData("BRIDAL-MAKEUP")]
    [InlineData("BRIDAL@MAKEUP")]
    [InlineData("_BAKERY")]
    [InlineData("BAKERY_")]
    [InlineData("BRIDAL__MAKEUP")]
    public void Constructor_WithInvalidCode_ShouldThrowException(
        string? code)
    {
        Assert.Throws<ArgumentException>(() =>
            new BusinessCategory("Bakery", code!));
    }

    [Fact]
    public void Constructor_WithLongCode_ShouldThrowException()
    {
        var code = new string('A', 51);

        Assert.Throws<ArgumentException>(() =>
            new BusinessCategory("Bakery", code));
    }

    [Fact]
    public void UpdateName_ShouldUpdateCategoryName()
    {
        var category = CreateCategory();

        category.UpdateName("Premium Bakery");

        Assert.Equal("Premium Bakery", category.Name);
        Assert.Equal("BAKERY", category.Code);
    }

    [Fact]
    public void Deactivate_ShouldDisableCategory()
    {
        var category = CreateCategory();

        category.Deactivate();

        Assert.False(category.IsActive);
    }

    [Fact]
    public void Activate_ShouldEnableCategory()
    {
        var category = CreateCategory();

        category.Deactivate();
        category.Activate();

        Assert.True(category.IsActive);
    }

    private static BusinessCategory CreateCategory()
    {
        return new BusinessCategory("Bakery", "BAKERY");
    }
}