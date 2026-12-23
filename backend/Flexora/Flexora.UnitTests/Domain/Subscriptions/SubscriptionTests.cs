using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class SubscriptionTests
{
    private static readonly DateTimeOffset BaseDate =
        SubscriptionTestData.BaseDate;

    [Fact]
    public void PreviewPricing_RejectsCircularBundleWithoutActivating()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        website.AddDependency(gallery.Id);
        var subscription = new Subscription(Guid.NewGuid());
        var error = Assert.Throws<InvalidOperationException>(() =>
            subscription.PreviewPricing([website, gallery], BaseDate));
        Assert.Contains("Circular", error.Message);
        Assert.Empty(subscription.Items);
        Assert.Equal(SubscriptionStatus.Draft, subscription.Status);
    }

    [Fact]
    public void Constructor_ShouldCreateDraftSubscription()
    {
        var tenantId = Guid.NewGuid();

        var subscription = new Subscription(tenantId);

        Assert.NotEqual(Guid.Empty, subscription.Id);
        Assert.Equal(tenantId, subscription.TenantId);
        Assert.Equal(SubscriptionStatus.Draft, subscription.Status);
        Assert.Equal(BillingCycle.Monthly, subscription.BillingCycle);
        Assert.Equal("INR", subscription.Currency);
        Assert.Equal(0m, subscription.TotalAmount);
        Assert.Empty(subscription.Items);
        Assert.Empty(subscription.History);
        Assert.Null(subscription.StartDate);
    }

    [Fact]
    public void Constructor_WithEmptyTenantId_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            new Subscription(Guid.Empty));
    }

    [Fact]
    public void Constructor_WithInvalidBillingCycle_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Subscription(
                Guid.NewGuid(),
                (BillingCycle)999));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("IN")]
    [InlineData("123")]
    [InlineData("INDIA")]
    public void Constructor_WithInvalidCurrency_ShouldThrow(
        string currency)
    {
        Assert.Throws<ArgumentException>(() =>
            new Subscription(
                Guid.NewGuid(),
                BillingCycle.Monthly,
                currency));
    }

    [Fact]
    public void Activate_WithWebsite_ShouldCharge199()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription = new Subscription(Guid.NewGuid());

        subscription.Activate([website], BaseDate);

        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
        Assert.Equal(199m, subscription.TotalAmount);
        Assert.Equal(BaseDate, subscription.StartDate);
        Assert.Single(subscription.Items);
        Assert.True(subscription.HasFeature(website.Id));
    }

    [Fact]
    public void Activate_WithMultipleFeatures_ShouldCalculateTotal()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription = new Subscription(Guid.NewGuid());

        subscription.Activate(
            [website, gallery, booking],
            BaseDate);

        Assert.Equal(397m, subscription.TotalAmount);
        Assert.Equal(3, subscription.GetActiveItems().Count);
    }

    [Fact]
    public void Activate_WithEmptySelection_ShouldThrow()
    {
        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Activate([], BaseDate));

        Assert.Equal(SubscriptionStatus.Draft, subscription.Status);
        Assert.Empty(subscription.Items);
    }

    [Fact]
    public void Activate_WithoutWebsite_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Activate([gallery], BaseDate));
    }

    [Fact]
    public void Activate_WithDuplicateFeature_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Activate(
                [website, website],
                BaseDate));

        Assert.Empty(subscription.Items);
        Assert.Empty(subscription.History);
    }

    [Fact]
    public void Activate_WithInactiveFeature_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        website.Deactivate();

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Activate([website], BaseDate));
    }

    [Fact]
    public void Activate_WithMissingDependency_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var admin =
            SubscriptionTestData.CreateAdvancedAdmin(website);

        var booking =
            SubscriptionTestData.CreateBooking(website);

        booking.AddDependency(admin.Id);

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Activate(
                [website, booking],
                BaseDate));
    }

    [Fact]
    public void Activate_WithoutEffectivePrice_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Activate(
                [website],
                BaseDate.AddDays(-1)));
    }

    [Fact]
    public void Activate_AlreadyActiveSubscription_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Activate(
                [website],
                BaseDate.AddDays(1)));
    }

    [Fact]
    public void ChangeFeatures_AddGallery_ShouldUpgradeTo248()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.ChangeFeatures(
            [website, gallery],
            BaseDate.AddDays(1));

        Assert.Equal(248m, subscription.TotalAmount);
        Assert.True(subscription.HasFeature(gallery.Id));
        Assert.Equal(2, subscription.GetActiveItems().Count);
    }

    [Fact]
    public void ChangeFeatures_RemoveGallery_ShouldDowngradeTo199()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery);

        subscription.ChangeFeatures(
            [website],
            BaseDate.AddDays(1));

        Assert.Equal(199m, subscription.TotalAmount);
        Assert.False(subscription.HasFeature(gallery.Id));

        Assert.Single(subscription.GetActiveItems());

        // Historical subscription items must be retained.
        Assert.Equal(2, subscription.Items.Count);
    }

    [Fact]
    public void ChangeFeatures_ShouldPreserveAcceptedWebsitePrice()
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

        subscription.ChangeFeatures(
            [website, gallery],
            BaseDate.AddMonths(2));

        Assert.Equal(248m, subscription.TotalAmount);

        var websiteItem = subscription.Items.Single(item =>
            item.FeatureId == website.Id);

        Assert.Equal(199m, websiteItem.UnitPrice);
    }

    [Fact]
    public void ChangeFeatures_ReAddingFeature_ShouldUseCurrentPrice()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery);

        subscription.ChangeFeatures(
            [website],
            BaseDate.AddDays(1));

        gallery.ChangePrice(
            79m,
            BillingCycle.Monthly,
            BaseDate.AddDays(2));

        subscription.ChangeFeatures(
            [website, gallery],
            BaseDate.AddDays(3));

        Assert.Equal(278m, subscription.TotalAmount);

        var galleryItems = subscription.Items
            .Where(item => item.FeatureId == gallery.Id)
            .ToList();

        Assert.Equal(2, galleryItems.Count);

        Assert.Equal(
            79m,
            galleryItems.Single(item => item.IsActive).UnitPrice);
    }

    [Fact]
    public void Pause_ShouldDisableFeatureAccess()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Pause(BaseDate.AddDays(1));

        Assert.Equal(SubscriptionStatus.Paused, subscription.Status);
        Assert.False(subscription.HasFeature(website.Id));
        Assert.Equal(199m, subscription.TotalAmount);
        Assert.NotNull(subscription.PausedAt);
    }

    [Fact]
    public void Pause_DraftSubscription_ShouldThrow()
    {
        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Pause(BaseDate));
    }

    [Fact]
    public void Resume_ShouldRestoreFeatureAccess()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Pause(BaseDate.AddDays(1));

        subscription.Resume(BaseDate.AddDays(2));

        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
        Assert.True(subscription.HasFeature(website.Id));
        Assert.Null(subscription.PausedAt);
        Assert.Equal(199m, subscription.TotalAmount);
    }

    [Fact]
    public void Resume_ActiveSubscription_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Resume(BaseDate.AddDays(1)));
    }

    [Fact]
    public void Cancel_ShouldDisableAllFeatures()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery);

        subscription.Cancel(BaseDate.AddDays(1));

        Assert.Equal(
            SubscriptionStatus.Cancelled,
            subscription.Status);

        Assert.Equal(0m, subscription.TotalAmount);
        Assert.Empty(subscription.GetActiveItems());
        Assert.NotNull(subscription.CancelledAt);
        Assert.NotNull(subscription.EndDate);

        Assert.False(subscription.HasFeature(website.Id));
        Assert.False(subscription.HasFeature(gallery.Id));
    }

    [Fact]
    public void Cancel_AlreadyCancelledSubscription_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Cancel(BaseDate.AddDays(1));

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Cancel(BaseDate.AddDays(2)));
    }

    [Fact]
    public void ChangeFeatures_WhenPaused_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Pause(BaseDate.AddDays(1));

        Assert.Throws<InvalidOperationException>(() =>
            subscription.ChangeFeatures(
                [website, gallery],
                BaseDate.AddDays(2)));
    }

    [Fact]
    public void ChangeFeatures_WhenCancelled_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Cancel(BaseDate.AddDays(1));

        Assert.Throws<InvalidOperationException>(() =>
            subscription.ChangeFeatures(
                [website],
                BaseDate.AddDays(2)));
    }

    [Fact]
    public void Pause_BeforeActivationDate_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Pause(BaseDate.AddDays(-1)));
    }
}