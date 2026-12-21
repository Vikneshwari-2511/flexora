using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Flexora.Domain.Services;
using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class FeatureEntitlementServiceTests
{
    private readonly FeatureEntitlementService _service = new();

    private static readonly DateTimeOffset BaseDate =
        SubscriptionTestData.BaseDate;

    #region Feature Access Tests

    [Fact]
    public void HasFeatureAccess_WithValidSubscription_ShouldReturnTrue()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.True(result);
    }

    [Fact]
    public void HasFeatureAccess_WithUnsubscribedFeature_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.AppointmentBooking);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_ShouldNormalizeFeatureCode()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            "  website  ");

        Assert.True(result);
    }

    [Fact]
    public void HasFeatureAccess_WithUnknownFeature_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            "UNKNOWN_FEATURE");

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_DisabledFeature_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        website.Deactivate();

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    #endregion

    #region Tenant Validation Tests

    [Fact]
    public void HasFeatureAccess_PendingTenant_ShouldReturnFalse()
    {
        var tenant = new Tenant(
            "Priya Bridal",
            "priya-bridal");

        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_SuspendedTenant_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        tenant.Suspend();

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_DeactivatedTenant_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        tenant.Deactivate();

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_DifferentTenant_ShouldReturnFalse()
    {
        var firstTenant = CreateActiveTenant();

        var secondTenant = new Tenant(
            "Sweet Bakery",
            "sweet-bakery");

        secondTenant.Activate();

        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                firstTenant.Id, website);

        var result = _service.HasFeatureAccess(
            secondTenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    [Fact]
    public void GetEffectiveLimit_DifferentTenant_ShouldReturnZero()
    {
        var firstTenant = CreateActiveTenant();

        var secondTenant = new Tenant(
            "Royal Jewellery",
            "royal-jewellery");

        secondTenant.Activate();

        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                firstTenant.Id, website);

        var result = _service.GetEffectiveLimit(
            secondTenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count);

        Assert.Equal(0L, result);
    }

    #endregion

    #region Subscription Status Tests

    [Fact]
    public void HasFeatureAccess_DraftSubscription_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();

        var subscription = new Subscription(tenant.Id);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_PausedSubscription_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        subscription.Pause(BaseDate.AddDays(1));

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_ResumedSubscription_ShouldReturnTrue()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        subscription.Pause(BaseDate.AddDays(1));

        subscription.Resume(BaseDate.AddDays(2));

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.True(result);
    }

    [Fact]
    public void HasFeatureAccess_CancelledSubscription_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        subscription.Cancel(BaseDate.AddDays(1));

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.Website);

        Assert.False(result);
    }

    #endregion

    #region Feature Dependency Tests

    [Fact]
    public void HasFeatureAccess_ValidDependency_ShouldReturnTrue()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.ExtendedGallery);

        Assert.True(result);
    }

    [Fact]
    public void HasFeatureAccess_DisabledDependency_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery);

        website.Deactivate();

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.ExtendedGallery);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_MissingDependency_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var booking = SubscriptionTestData.CreateBooking(website);
        var admin = SubscriptionTestData.CreateAdvancedAdmin(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, booking);

        booking.AddDependency(admin.Id);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.AppointmentBooking);

        Assert.False(result);
    }

    [Fact]
    public void HasFeatureAccess_MultiLevelDependencies_ShouldReturnTrue()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var admin = SubscriptionTestData.CreateAdvancedAdmin(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        booking.AddDependency(admin.Id);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, admin, booking);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.AppointmentBooking);

        Assert.True(result);
    }

    [Fact]
    public void HasFeatureAccess_CircularDependency_ShouldReturnFalse()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery);

        website.AddDependency(gallery.Id);

        var result = _service.HasFeatureAccess(
            tenant,
            subscription,
            FeatureCodes.ExtendedGallery);

        Assert.False(result);
    }

    #endregion

    #region Feature Limit Tests

    [Fact]
    public void GetEffectiveLimit_BasicWebsite_ShouldReturn10()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.GetEffectiveLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count);

        Assert.Equal(10L, result);
    }

    [Fact]
    public void GetEffectiveLimit_ExtendedGallery_ShouldReturn50()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery);

        var result = _service.GetEffectiveLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count);

        Assert.Equal(50L, result);
    }

    [Fact]
    public void GetEffectiveLimit_ShouldUseMaximumInsteadOfSum()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery);

        var result = _service.GetEffectiveLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count);

        Assert.NotEqual(60L, result);
        Assert.Equal(50L, result);
    }

    [Fact]
    public void GetEffectiveLimit_UnknownLimit_ShouldReturnZero()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.GetEffectiveLimit(
            tenant,
            subscription,
            "UNKNOWN_LIMIT",
            FeatureLimitUnit.Count);

        Assert.Equal(0L, result);
    }

    [Fact]
    public void GetEffectiveLimit_IncorrectUnit_ShouldReturnZero()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.GetEffectiveLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Megabytes);

        Assert.Equal(0L, result);
    }

    [Fact]
    public void GetEffectiveLimit_Storage_ShouldReturn100MB()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.GetEffectiveLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxStorageMb,
            FeatureLimitUnit.Megabytes);

        Assert.Equal(100L, result);
    }

    [Fact]
    public void GetEffectiveLimit_DisabledAddon_ShouldUseBasicLimit()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery);

        gallery.Deactivate();

        var result = _service.GetEffectiveLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count);

        Assert.Equal(10L, result);
    }

    #endregion

    #region Usage Validation Tests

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
    public void CanConsume_ShouldEnforceGalleryLimit(
        long currentUsage,
        long requestedQuantity,
        bool expected)
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.CanConsume(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count,
            currentUsage,
            requestedQuantity);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(5, 5)]
    [InlineData(9, 1)]
    [InlineData(10, 0)]
    [InlineData(20, 0)]
    public void GetRemainingLimit_ShouldReturnCorrectAllowance(
        long currentUsage,
        long expected)
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var result = _service.GetRemainingLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count,
            currentUsage);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CanConsume_AfterUpgrade_ShouldAllowAdditionalImages()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        var beforeUpgrade = _service.CanConsume(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count,
            10);

        Assert.False(beforeUpgrade);

        subscription.ChangeFeatures(
            [website, gallery],
            BaseDate.AddDays(1));

        var afterUpgrade = _service.CanConsume(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count,
            10);

        Assert.True(afterUpgrade);
    }

    [Fact]
    public void CanConsume_AfterDowngrade_ShouldRestrictNewUploads()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery);

        subscription.ChangeFeatures(
            [website],
            BaseDate.AddDays(1));

        var canUpload = _service.CanConsume(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count,
            40);

        var remaining = _service.GetRemainingLimit(
            tenant,
            subscription,
            FeatureLimitCodes.MaxGalleryImages,
            FeatureLimitUnit.Count,
            40);

        Assert.False(canUpload);
        Assert.Equal(0L, remaining);
    }

    [Fact]
    public void CanConsume_WithNegativeUsage_ShouldThrow()
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.CanConsume(
                tenant,
                subscription,
                FeatureLimitCodes.MaxGalleryImages,
                FeatureLimitUnit.Count,
                -1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CanConsume_WithInvalidQuantity_ShouldThrow(
        long quantity)
    {
        var tenant = CreateActiveTenant();
        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.CanConsume(
                tenant,
                subscription,
                FeatureLimitCodes.MaxGalleryImages,
                FeatureLimitUnit.Count,
                0,
                quantity));
    }

    #endregion

    #region Enabled Features Tests

    [Fact]
    public void GetEnabledFeatureCodes_ShouldReturnSubscribedFeatures()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();
        var gallery = SubscriptionTestData.CreateGallery(website);
        var booking = SubscriptionTestData.CreateBooking(website);

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website, gallery, booking);

        var result = _service.GetEnabledFeatureCodes(
            tenant,
            subscription);

        Assert.Equal(3, result.Count);

        Assert.Contains(FeatureCodes.Website, result);
        Assert.Contains(FeatureCodes.ExtendedGallery, result);
        Assert.Contains(FeatureCodes.AppointmentBooking, result);

        Assert.DoesNotContain(FeatureCodes.AdvancedAdmin, result);
    }

    [Fact]
    public void GetEnabledFeatureCodes_CancelledSubscription_ShouldBeEmpty()
    {
        var tenant = CreateActiveTenant();

        var website = SubscriptionTestData.CreateWebsite();

        var subscription =
            SubscriptionTestData.CreateActiveSubscription(
                tenant.Id, website);

        subscription.Cancel(BaseDate.AddDays(1));

        var result = _service.GetEnabledFeatureCodes(
            tenant,
            subscription);

        Assert.Empty(result);
    }

    #endregion

    private static Tenant CreateActiveTenant()
    {
        var tenant = new Tenant(
            "Priya Bridal Studio",
            "priya-bridal");

        tenant.Activate();

        return tenant;
    }
}