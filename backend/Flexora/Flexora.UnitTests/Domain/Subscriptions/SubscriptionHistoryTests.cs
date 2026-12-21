using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class SubscriptionHistoryTests
{
    private static readonly DateTimeOffset BaseDate =
        SubscriptionTestData.BaseDate;

    [Fact]
    public void Activate_ShouldCreateHistoryRecord()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var userId = Guid.NewGuid();

        var subscription = new Subscription(Guid.NewGuid());

        subscription.Activate(
            [website],
            BaseDate,
            userId);

        var history = Assert.Single(subscription.History);

        Assert.Equal(
            SubscriptionAction.Activated,
            history.Action);

        Assert.Equal(0m, history.PreviousAmount);
        Assert.Equal(199m, history.NewAmount);
        Assert.Equal(199m, history.AmountDifference);

        Assert.Equal(
            SubscriptionStatus.Draft,
            history.PreviousStatus);

        Assert.Equal(
            SubscriptionStatus.Active,
            history.NewStatus);

        Assert.Equal(userId, history.ChangedBy);
        Assert.Equal(BaseDate, history.ChangedAt);
        Assert.Equal(subscription.Id, history.SubscriptionId);
        Assert.Equal(subscription.TenantId, history.TenantId);

        Assert.Empty(history.PreviousFeatures);
        Assert.Single(history.NewFeatures);
    }

    [Fact]
    public void Upgrade_ShouldRecordAmountDifference()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.ChangeFeatures(
            [website, gallery],
            BaseDate.AddDays(1));

        var history = subscription.History.Last();

        Assert.Equal(SubscriptionAction.Upgraded, history.Action);
        Assert.Equal(199m, history.PreviousAmount);
        Assert.Equal(248m, history.NewAmount);
        Assert.Equal(49m, history.AmountDifference);

        Assert.Single(history.PreviousFeatures);
        Assert.Equal(2, history.NewFeatures.Count);
    }

    [Fact]
    public void Downgrade_ShouldRecordNegativeDifference()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery);

        subscription.ChangeFeatures(
            [website],
            BaseDate.AddDays(1));

        var history = subscription.History.Last();

        Assert.Equal(
            SubscriptionAction.Downgraded,
            history.Action);

        Assert.Equal(248m, history.PreviousAmount);
        Assert.Equal(199m, history.NewAmount);
        Assert.Equal(-49m, history.AmountDifference);
    }

    [Fact]
    public void SamePriceDifferentFeatures_ShouldRecordFeatureChange()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var gallery =
            SubscriptionTestData.CreateGallery(website, 99m);

        var admin =
            SubscriptionTestData.CreateAdvancedAdmin(website, 99m);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website, gallery);

        subscription.ChangeFeatures(
            [website, admin],
            BaseDate.AddDays(1));

        var history = subscription.History.Last();

        Assert.Equal(
            SubscriptionAction.FeaturesChanged,
            history.Action);

        Assert.Equal(298m, history.PreviousAmount);
        Assert.Equal(298m, history.NewAmount);
        Assert.Equal(0m, history.AmountDifference);
    }

    [Fact]
    public void IdenticalSelection_ShouldNotCreateHistory()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.ChangeFeatures(
            [website],
            BaseDate.AddDays(1));

        Assert.Single(subscription.History);
    }

    [Fact]
    public void Pause_ShouldRecordStatusChange()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Pause(BaseDate.AddDays(1));

        var history = subscription.History.Last();

        Assert.Equal(SubscriptionAction.Paused, history.Action);

        Assert.Equal(
            SubscriptionStatus.Active,
            history.PreviousStatus);

        Assert.Equal(
            SubscriptionStatus.Paused,
            history.NewStatus);

        Assert.Equal(0m, history.AmountDifference);
    }

    [Fact]
    public void Resume_ShouldRecordStatusChange()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Pause(BaseDate.AddDays(1));
        subscription.Resume(BaseDate.AddDays(2));

        var history = subscription.History.Last();

        Assert.Equal(SubscriptionAction.Resumed, history.Action);

        Assert.Equal(
            SubscriptionStatus.Paused,
            history.PreviousStatus);

        Assert.Equal(
            SubscriptionStatus.Active,
            history.NewStatus);
    }

    [Fact]
    public void Cancel_ShouldRecordCancellationHistory()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Cancel(BaseDate.AddDays(1));

        var history = subscription.History.Last();

        Assert.Equal(
            SubscriptionAction.Cancelled,
            history.Action);

        Assert.Equal(199m, history.PreviousAmount);
        Assert.Equal(0m, history.NewAmount);
        Assert.Equal(-199m, history.AmountDifference);

        Assert.Single(history.PreviousFeatures);
        Assert.Empty(history.NewFeatures);
    }

    [Fact]
    public void History_ShouldPreserveOriginalFeatureName()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        website.UpdateName("Premium Business Website");

        var history = Assert.Single(subscription.History);

        var snapshot = Assert.Single(history.NewFeatures);

        Assert.Equal("Business Website", snapshot.FeatureName);
    }

    [Fact]
    public void History_ShouldPreserveOriginalPrice()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        website.ChangePrice(
            249m,
            BillingCycle.Monthly,
            BaseDate.AddMonths(1));

        var history = Assert.Single(subscription.History);

        var snapshot = Assert.Single(history.NewFeatures);

        Assert.Equal(199m, snapshot.UnitPrice);
        Assert.Equal(199m, history.NewAmount);
    }

    [Fact]
    public void InvalidOperation_ShouldNotCreateHistory()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        Assert.Throws<InvalidOperationException>(() =>
            subscription.ChangeFeatures(
                [],
                BaseDate.AddDays(1)));

        Assert.Single(subscription.History);
        Assert.Equal(199m, subscription.TotalAmount);
    }

    [Fact]
    public void OperationBeforeLastChange_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                Guid.NewGuid(), website);

        subscription.Pause(BaseDate.AddDays(5));
        subscription.Resume(BaseDate.AddDays(10));

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Cancel(BaseDate.AddDays(7)));

        Assert.Equal(
            SubscriptionStatus.Active,
            subscription.Status);

        Assert.Equal(3, subscription.History.Count);
    }

    [Fact]
    public void Activate_WithEmptyUserId_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var subscription = new Subscription(Guid.NewGuid());

        Assert.Throws<ArgumentException>(() =>
            subscription.Activate(
                [website],
                BaseDate,
                Guid.Empty));

        Assert.Empty(subscription.History);
        Assert.Empty(subscription.Items);
    }

    [Fact]
    public void CompleteLifecycle_ShouldMaintainHistorySequence()
    {
        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription = new Subscription(Guid.NewGuid());

        subscription.Activate(
            [website],
            BaseDate);

        subscription.ChangeFeatures(
            [website, gallery],
            BaseDate.AddDays(1));

        subscription.ChangeFeatures(
            [website, gallery, booking],
            BaseDate.AddDays(2));

        subscription.ChangeFeatures(
            [website],
            BaseDate.AddDays(3));

        subscription.Pause(BaseDate.AddDays(4));

        subscription.Resume(BaseDate.AddDays(5));

        subscription.Cancel(BaseDate.AddDays(6));

        var expectedActions = new[]
        {
            SubscriptionAction.Activated,
            SubscriptionAction.Upgraded,
            SubscriptionAction.Upgraded,
            SubscriptionAction.Downgraded,
            SubscriptionAction.Paused,
            SubscriptionAction.Resumed,
            SubscriptionAction.Cancelled
        };

        var expectedAmounts = new[]
        {
            199m, 248m, 397m, 199m, 199m, 199m, 0m
        };

        Assert.Equal(
            expectedActions,
            subscription.History.Select(x => x.Action));

        Assert.Equal(
            expectedAmounts,
            subscription.History.Select(x => x.NewAmount));

        Assert.Equal(
            BaseDate.AddDays(6),
            subscription.LastChangedAt);
    }
}