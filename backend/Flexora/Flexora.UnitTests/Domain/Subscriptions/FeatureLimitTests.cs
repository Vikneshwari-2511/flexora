using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class FeatureLimitTests
{
    [Fact]
    public void AddLimit_ShouldCreateLimit()
    {
        var feature = CreateFeature();

        var limit = feature.AddLimit(
            FeatureLimitCodes.MaxGalleryImages,
            10,
            FeatureLimitUnit.Count);

        Assert.Equal(10L, limit.LimitValue);
        Assert.Equal(feature.Id, limit.FeatureId);
        Assert.Equal(FeatureLimitUnit.Count, limit.Unit);
        Assert.Single(feature.Limits);
    }

    [Fact]
    public void AddLimit_WithZeroValue_ShouldAllow()
    {
        var feature = CreateFeature();

        var limit = feature.AddLimit(
            FeatureLimitCodes.MaxStaffMembers,
            0,
            FeatureLimitUnit.Count);

        Assert.Equal(0L, limit.LimitValue);
        Assert.False(limit.CanConsume(0));
    }

    [Fact]
    public void AddLimit_WithNegativeValue_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            feature.AddLimit(
                FeatureLimitCodes.MaxGalleryImages,
                -1,
                FeatureLimitUnit.Count));
    }

    [Fact]
    public void AddLimit_WithInvalidUnit_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            feature.AddLimit(
                FeatureLimitCodes.MaxGalleryImages,
                10,
                (FeatureLimitUnit)999));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("MAX GALLERY")]
    [InlineData("MAX-GALLERY")]
    [InlineData("MAX@GALLERY")]
    [InlineData("_MAX_GALLERY")]
    public void AddLimit_WithInvalidCode_ShouldThrow(
        string code)
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentException>(() =>
            feature.AddLimit(
                code,
                10,
                FeatureLimitUnit.Count));
    }

    [Fact]
    public void AddLimit_WithDuplicateCode_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        Assert.Throws<InvalidOperationException>(() =>
            website.AddLimit(
                FeatureLimitCodes.MaxGalleryImages,
                20,
                FeatureLimitUnit.Count));
    }

    [Fact]
    public void GetLimit_ShouldBeCaseInsensitive()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var limit = website.GetLimit("max_gallery_images");

        Assert.NotNull(limit);
        Assert.Equal(10L, limit.LimitValue);
    }

    [Fact]
    public void GetLimit_WithUnknownCode_ShouldReturnNull()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var limit = website.GetLimit("UNKNOWN_LIMIT");

        Assert.Null(limit);
    }

    [Fact]
    public void UpdateLimit_ShouldChangeValue()
    {
        var website = SubscriptionTestData.CreateWebsite();

        website.UpdateLimit(
            FeatureLimitCodes.MaxGalleryImages,
            25);

        var limit = website.GetLimit(
            FeatureLimitCodes.MaxGalleryImages);

        Assert.NotNull(limit);
        Assert.Equal(25L, limit.LimitValue);
    }

    [Fact]
    public void RemoveLimit_ShouldRemoveExistingLimit()
    {
        var website = SubscriptionTestData.CreateWebsite();

        website.RemoveLimit(
            FeatureLimitCodes.MaxGalleryImages);

        Assert.Null(website.GetLimit(
            FeatureLimitCodes.MaxGalleryImages));
    }

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(5, 1, true)]
    [InlineData(9, 1, true)]
    [InlineData(10, 1, false)]
    [InlineData(11, 1, false)]
    [InlineData(8, 2, true)]
    [InlineData(8, 3, false)]
    [InlineData(0, 10, true)]
    [InlineData(0, 11, false)]
    public void CanConsume_ShouldRespectUsageLimit(
        long currentUsage,
        long requestedQuantity,
        bool expected)
    {
        var limit = CreateGalleryLimit();

        var result = limit.CanConsume(
            currentUsage,
            requestedQuantity);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(5, 5)]
    [InlineData(9, 1)]
    [InlineData(10, 0)]
    [InlineData(15, 0)]
    public void GetRemainingLimit_ShouldCalculateCorrectly(
        long currentUsage,
        long expected)
    {
        var limit = CreateGalleryLimit();

        var remaining = limit.GetRemainingLimit(currentUsage);

        Assert.Equal(expected, remaining);
    }

    [Fact]
    public void CanConsume_WithNegativeUsage_ShouldThrow()
    {
        var limit = CreateGalleryLimit();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            limit.CanConsume(-1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CanConsume_WithInvalidQuantity_ShouldThrow(
        long quantity)
    {
        var limit = CreateGalleryLimit();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            limit.CanConsume(0, quantity));
    }

    [Fact]
    public void CanConsume_WithMaximumLongValue_ShouldReturnFalse()
    {
        var limit = CreateGalleryLimit();

        var result = limit.CanConsume(
            long.MaxValue,
            long.MaxValue);

        Assert.False(result);
    }

    [Fact]
    public void GetRemainingLimit_WithNegativeUsage_ShouldThrow()
    {
        var limit = CreateGalleryLimit();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            limit.GetRemainingLimit(-1));
    }

    private static Feature CreateFeature()
    {
        return new Feature(
            "WEBSITE",
            "Business Website",
            FeatureCategory.Website,
            true);
    }

    private static FeatureLimit CreateGalleryLimit()
    {
        var website = SubscriptionTestData.CreateWebsite();

        return website.GetLimit(
            FeatureLimitCodes.MaxGalleryImages)!;
    }
}