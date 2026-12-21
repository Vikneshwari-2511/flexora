using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class FeatureTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateFeature()
    {
        var feature = new Feature(
            FeatureCodes.Website,
            "Business Website",
            FeatureCategory.Website,
            true,
            1);

        Assert.NotEqual(Guid.Empty, feature.Id);
        Assert.Equal("WEBSITE", feature.Code);
        Assert.Equal("Business Website", feature.Name);
        Assert.Equal(FeatureCategory.Website, feature.Category);
        Assert.True(feature.IsBaseFeature);
        Assert.False(feature.IsActive);
        Assert.Equal(1, feature.DisplayOrder);
    }

    [Fact]
    public void Constructor_ShouldNormalizeCode()
    {
        var feature = new Feature(
            "  extended_gallery  ",
            "Extended Gallery",
            FeatureCategory.Website);

        Assert.Equal("EXTENDED_GALLERY", feature.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("INVALID CODE")]
    [InlineData("INVALID-CODE")]
    [InlineData("INVALID@CODE")]
    [InlineData("_WEBSITE")]
    [InlineData("WEBSITE_")]
    [InlineData("EXTENDED__GALLERY")]
    public void Constructor_WithInvalidCode_ShouldThrow(
        string? code)
    {
        Assert.Throws<ArgumentException>(() =>
            new Feature(
                code!,
                "Website",
                FeatureCategory.Website));
    }

    [Fact]
    public void Constructor_WithLongCode_ShouldThrow()
    {
        var code = new string('A', 61);

        Assert.Throws<ArgumentException>(() =>
            new Feature(
                code,
                "Website",
                FeatureCategory.Website));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidName_ShouldThrow(
        string? name)
    {
        Assert.Throws<ArgumentException>(() =>
            new Feature(
                "WEBSITE",
                name!,
                FeatureCategory.Website));
    }

    [Fact]
    public void Constructor_WithInvalidCategory_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Feature(
                "WEBSITE",
                "Website",
                (FeatureCategory)999));
    }

    [Fact]
    public void Constructor_WithNegativeDisplayOrder_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Feature(
                "WEBSITE",
                "Website",
                FeatureCategory.Website,
                false,
                -1));
    }

    [Fact]
    public void Activate_ShouldEnableFeature()
    {
        var feature = new Feature(
            "WEBSITE",
            "Website",
            FeatureCategory.Website);

        feature.Activate();

        Assert.True(feature.IsActive);
    }

    [Fact]
    public void Deactivate_ShouldDisableFeature()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        feature.Deactivate();

        Assert.False(feature.IsActive);
    }

    [Fact]
    public void UpdateName_ShouldChangeName()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        feature.UpdateName("Premium Website");

        Assert.Equal("Premium Website", feature.Name);
    }

    [Fact]
    public void UpdateDescription_ShouldTrimDescription()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        feature.UpdateDescription("  Business website  ");

        Assert.Equal("Business website", feature.Description);
    }

    [Fact]
    public void UpdateDescription_WithLongText_ShouldThrow()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        var description = new string('A', 1001);

        Assert.Throws<ArgumentException>(() =>
            feature.UpdateDescription(description));
    }

    [Fact]
    public void UpdateDisplayOrder_ShouldChangeOrder()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        feature.UpdateDisplayOrder(5);

        Assert.Equal(5, feature.DisplayOrder);
    }
}