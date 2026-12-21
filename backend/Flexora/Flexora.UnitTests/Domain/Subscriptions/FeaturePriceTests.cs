using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class FeaturePriceTests
{
    private static readonly DateTimeOffset BaseDate =
        SubscriptionTestData.BaseDate;

    [Fact]
    public void AddPrice_WithValidData_ShouldCreatePrice()
    {
        var feature = CreateFeature();

        var price = feature.AddPrice(
            199m,
            BillingCycle.Monthly,
            BaseDate);

        Assert.Equal(199m, price.Amount);
        Assert.Equal("INR", price.Currency);
        Assert.Equal(BillingCycle.Monthly, price.BillingCycle);
        Assert.Equal(feature.Id, price.FeatureId);
        Assert.Null(price.EffectiveTo);
        Assert.Single(feature.Prices);
    }

    [Fact]
    public void AddPrice_WithZeroAmount_ShouldAllowFreeFeature()
    {
        var feature = CreateFeature();

        var price = feature.AddPrice(
            0m,
            BillingCycle.Monthly,
            BaseDate);

        Assert.Equal(0m, price.Amount);
    }

    [Fact]
    public void AddPrice_WithNegativeAmount_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            feature.AddPrice(
                -199m,
                BillingCycle.Monthly,
                BaseDate));
    }

    [Fact]
    public void AddPrice_WithExtraDecimalPlaces_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentException>(() =>
            feature.AddPrice(
                199.999m,
                BillingCycle.Monthly,
                BaseDate));
    }

    [Fact]
    public void AddPrice_WithExcessiveAmount_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            feature.AddPrice(
                10000000000m,
                BillingCycle.Monthly,
                BaseDate));
    }

    [Fact]
    public void AddPrice_WithInvalidBillingCycle_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            feature.AddPrice(
                199m,
                (BillingCycle)999,
                BaseDate));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("IN")]
    [InlineData("INDIA")]
    [InlineData("123")]
    [InlineData("IN1")]
    public void AddPrice_WithInvalidCurrency_ShouldThrow(
        string currency)
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentException>(() =>
            feature.AddPrice(
                199m,
                BillingCycle.Monthly,
                BaseDate,
                currency: currency));
    }

    [Fact]
    public void AddPrice_ShouldNormalizeCurrency()
    {
        var feature = CreateFeature();

        var price = feature.AddPrice(
            199m,
            BillingCycle.Monthly,
            BaseDate,
            currency: " inr ");

        Assert.Equal("INR", price.Currency);
    }

    [Fact]
    public void AddPrice_WithInvalidDateRange_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentException>(() =>
            feature.AddPrice(
                199m,
                BillingCycle.Monthly,
                BaseDate,
                BaseDate.AddDays(-1)));
    }

    [Fact]
    public void AddPrice_WithSameStartAndEndDate_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<ArgumentException>(() =>
            feature.AddPrice(
                199m,
                BillingCycle.Monthly,
                BaseDate,
                BaseDate));
    }

    [Fact]
    public void AddPrice_WithOverlappingDates_ShouldThrow()
    {
        var feature = CreateFeature();

        feature.AddPrice(
            199m,
            BillingCycle.Monthly,
            BaseDate);

        Assert.Throws<InvalidOperationException>(() =>
            feature.AddPrice(
                249m,
                BillingCycle.Monthly,
                BaseDate.AddMonths(1)));

        Assert.Single(feature.Prices);
    }

    [Fact]
    public void AddPrice_WithDifferentBillingCycles_ShouldAllow()
    {
        var feature = CreateFeature();

        feature.AddPrice(
            199m,
            BillingCycle.Monthly,
            BaseDate);

        feature.AddPrice(
            1999m,
            BillingCycle.Yearly,
            BaseDate);

        Assert.Equal(2, feature.Prices.Count);
    }

    [Fact]
    public void AddPrice_WithAdjacentPeriods_ShouldAllow()
    {
        var feature = CreateFeature();

        var changeDate = BaseDate.AddMonths(6);

        feature.AddPrice(
            199m,
            BillingCycle.Monthly,
            BaseDate,
            changeDate);

        feature.AddPrice(
            249m,
            BillingCycle.Monthly,
            changeDate);

        Assert.Equal(2, feature.Prices.Count);
    }

    [Fact]
    public void GetEffectivePrice_ShouldReturnCurrentPrice()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        var price = feature.GetEffectivePrice(
            BillingCycle.Monthly,
            BaseDate.AddDays(10));

        Assert.NotNull(price);
        Assert.Equal(199m, price.Amount);
    }

    [Fact]
    public void GetEffectivePrice_BeforeStartDate_ShouldReturnNull()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        var price = feature.GetEffectivePrice(
            BillingCycle.Monthly,
            BaseDate.AddDays(-1));

        Assert.Null(price);
    }

    [Fact]
    public void ChangePrice_ShouldPreservePreviousPrice()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        var changeDate = BaseDate.AddMonths(6);

        feature.ChangePrice(
            249m,
            BillingCycle.Monthly,
            changeDate);

        var previousPrice = feature.GetEffectivePrice(
            BillingCycle.Monthly,
            BaseDate.AddMonths(3));

        var currentPrice = feature.GetEffectivePrice(
            BillingCycle.Monthly,
            changeDate);

        Assert.NotNull(previousPrice);
        Assert.NotNull(currentPrice);

        Assert.Equal(199m, previousPrice.Amount);
        Assert.Equal(249m, currentPrice.Amount);
        Assert.Equal(changeDate, previousPrice.EffectiveTo);
        Assert.Equal(2, feature.Prices.Count);
    }

    [Fact]
    public void ChangePrice_WithInvalidAmount_ShouldPreserveOldPrice()
    {
        var feature = SubscriptionTestData.CreateWebsite();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            feature.ChangePrice(
                -100m,
                BillingCycle.Monthly,
                BaseDate.AddMonths(3)));

        var originalPrice = Assert.Single(feature.Prices);

        Assert.Equal(199m, originalPrice.Amount);
        Assert.Null(originalPrice.EffectiveTo);
    }

    [Fact]
    public void ChangePrice_WithoutExistingPrice_ShouldThrow()
    {
        var feature = CreateFeature();

        Assert.Throws<InvalidOperationException>(() =>
            feature.ChangePrice(
                249m,
                BillingCycle.Monthly,
                BaseDate));
    }

    private static Feature CreateFeature()
    {
        return new Feature(
            "WEBSITE",
            "Business Website",
            FeatureCategory.Website,
            true);
    }
}