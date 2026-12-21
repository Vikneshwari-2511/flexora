using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class PricingPreviewTests
{
    private static readonly DateTimeOffset BaseDate =
        SubscriptionTestData.BaseDate;

    [Fact]
    public void Preview_NewSubscription_ShouldCalculateTotal()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription = new Subscription(Guid.NewGuid());

        var preview = subscription.PreviewPricing(
            [website, gallery, booking],
            BaseDate);

        Assert.Equal(0m, preview.CurrentAmount);
        Assert.Equal(397m, preview.NewAmount);
        Assert.Equal(397m, preview.AmountDifference);

        Assert.Equal(3, preview.AddedFeatureCount);
        Assert.Equal(0, preview.RemovedFeatureCount);
        Assert.Equal(0, preview.RetainedFeatureCount);

        Assert.True(preview.HasChanges);
        Assert.Equal("INR", preview.Currency);
    }

    [Fact]
    public void Preview_ShouldNotModifyDraftSubscription()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription = new Subscription(Guid.NewGuid());

        subscription.PreviewPricing(
            [website],
            BaseDate);

        Assert.Equal(SubscriptionStatus.Draft, subscription.Status);
        Assert.Equal(0m, subscription.TotalAmount);
        Assert.Empty(subscription.Items);
        Assert.Empty(subscription.History);
        Assert.Null(subscription.LastChangedAt);
    }

    [Fact]
    public void Preview_Upgrade_ShouldCalculateAdditionalCost()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        var preview = subscription.PreviewPricing(
            [website, gallery],
            BaseDate.AddDays(1));

        Assert.Equal(199m, preview.CurrentAmount);
        Assert.Equal(248m, preview.NewAmount);
        Assert.Equal(49m, preview.AmountDifference);

        Assert.True(preview.IsUpgrade);
        Assert.False(preview.IsDowngrade);

        Assert.Equal(1, preview.AddedFeatureCount);
        Assert.Equal(1, preview.RetainedFeatureCount);
    }

    [Fact]
    public void Preview_Downgrade_ShouldCalculateSavings()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery, booking);

        var preview = subscription.PreviewPricing(
            [website],
            BaseDate.AddDays(1));

        Assert.Equal(397m, preview.CurrentAmount);
        Assert.Equal(199m, preview.NewAmount);
        Assert.Equal(-198m, preview.AmountDifference);

        Assert.True(preview.IsDowngrade);
        Assert.False(preview.IsUpgrade);

        Assert.Equal(2, preview.RemovedFeatureCount);
    }

    [Fact]
    public void Preview_ShouldNotModifyActiveSubscription()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        var previousChangedAt = subscription.LastChangedAt;

        subscription.PreviewPricing(
            [website, gallery],
            BaseDate.AddDays(1));

        Assert.Equal(199m, subscription.TotalAmount);
        Assert.Single(subscription.Items);
        Assert.Single(subscription.History);

        Assert.False(subscription.HasFeature(gallery.Id));

        Assert.Equal(
            previousChangedAt,
            subscription.LastChangedAt);
    }

    [Fact]
    public void Preview_IdenticalSelection_ShouldShowNoChanges()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        var preview = subscription.PreviewPricing(
            [website],
            BaseDate.AddDays(1));

        Assert.Equal(199m, preview.CurrentAmount);
        Assert.Equal(199m, preview.NewAmount);
        Assert.Equal(0m, preview.AmountDifference);

        Assert.False(preview.HasChanges);
        Assert.False(preview.IsUpgrade);
        Assert.False(preview.IsDowngrade);
    }

    [Fact]
    public void Preview_SamePriceDifferentFeatures_ShouldDetectChange()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var gallery =
            SubscriptionTestData.CreateGallery(website, 99m);

        var admin =
            SubscriptionTestData.CreateAdvancedAdmin(website, 99m);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery);

        var preview = subscription.PreviewPricing(
            [website, admin],
            BaseDate.AddDays(1));

        Assert.Equal(0m, preview.AmountDifference);

        Assert.True(preview.HasChanges);
        Assert.False(preview.IsUpgrade);
        Assert.False(preview.IsDowngrade);

        Assert.Equal(1, preview.AddedFeatureCount);
        Assert.Equal(1, preview.RemovedFeatureCount);
        Assert.Equal(1, preview.RetainedFeatureCount);
    }

    [Fact]
    public void Preview_ShouldPreserveExistingAcceptedPrice()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        website.ChangePrice(
            249m,
            BillingCycle.Monthly,
            BaseDate.AddMonths(1));

        var preview = subscription.PreviewPricing(
            [website, gallery],
            BaseDate.AddMonths(2));

        Assert.Equal(248m, preview.NewAmount);
        Assert.Equal(49m, preview.AmountDifference);

        var retainedWebsite = preview.Items.Single(item =>
            item.FeatureId == website.Id);

        Assert.Equal(199m, retainedWebsite.UnitPrice);

        Assert.Equal(
            FeatureChangeType.Retained,
            retainedWebsite.ChangeType);
    }

    [Fact]
    public void Preview_NewCustomer_ShouldUseUpdatedPrice()
    {
        var website = SubscriptionTestData.CreateWebsite();

        website.ChangePrice(
            249m,
            BillingCycle.Monthly,
            BaseDate.AddMonths(1));

        var subscription = new Subscription(Guid.NewGuid());

        var preview = subscription.PreviewPricing(
            [website],
            BaseDate.AddMonths(2));

        Assert.Equal(249m, preview.NewAmount);
    }

    [Fact]
    public void Preview_AndConfirmation_ShouldCalculateSameAmount()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        var changeDate = BaseDate.AddDays(1);

        var preview = subscription.PreviewPricing(
            [website, gallery, booking],
            changeDate);

        subscription.ChangeFeatures(
            [website, gallery, booking],
            changeDate);

        Assert.Equal(
            preview.NewAmount,
            subscription.TotalAmount);

        Assert.Equal(397m, subscription.TotalAmount);
    }

    [Fact]
    public void Preview_WithDuplicateFeatures_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.PreviewPricing(
                [website, website],
                BaseDate));

        Assert.Empty(subscription.Items);
    }

    [Fact]
    public void Preview_WithoutBaseFeature_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.PreviewPricing(
                [gallery],
                BaseDate));
    }

    [Fact]
    public void Preview_WhenPaused_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Pause(BaseDate.AddDays(1));

        Assert.Throws<InvalidOperationException>(() =>
            subscription.PreviewPricing(
                [website],
                BaseDate.AddDays(2)));
    }

    [Fact]
    public void Preview_WhenCancelled_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Cancel(BaseDate.AddDays(1));

        Assert.Throws<InvalidOperationException>(() =>
            subscription.PreviewPricing(
                [website],
                BaseDate.AddDays(2)));
    }

    [Fact]
    public void Preview_ShouldCalculateIndividualPriceDifferences()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery);

        var preview = subscription.PreviewPricing(
            [website, booking],
            BaseDate.AddDays(1));

        var added = preview.Items.Single(item =>
            item.ChangeType == FeatureChangeType.Added);

        var removed = preview.Items.Single(item =>
            item.ChangeType == FeatureChangeType.Removed);

        var retained = preview.Items.Single(item =>
            item.ChangeType == FeatureChangeType.Retained);

        Assert.Equal(149m, added.PriceDifference);
        Assert.Equal(-49m, removed.PriceDifference);
        Assert.Equal(0m, retained.PriceDifference);

        Assert.Equal(100m, preview.AmountDifference);

        Assert.Equal(
            preview.AmountDifference,
            preview.Items.Sum(item => item.PriceDifference));
    }

    [Fact]
    public void MultiplePreviews_ShouldNotCreateSubscriptionHistory()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.PreviewPricing(
            [website, gallery],
            BaseDate.AddDays(1));

        subscription.PreviewPricing(
            [website, booking],
            BaseDate.AddDays(1));

        subscription.PreviewPricing(
            [website, gallery, booking],
            BaseDate.AddDays(1));

        Assert.Single(subscription.History);
        Assert.Single(subscription.Items);

        Assert.Equal(199m, subscription.TotalAmount);
    }
}