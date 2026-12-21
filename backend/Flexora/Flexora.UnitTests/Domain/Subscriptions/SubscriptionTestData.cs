using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;

namespace Flexora.UnitTests.Domain.Subscriptions;

internal static class SubscriptionTestData
{
    public static readonly DateTimeOffset BaseDate =
        new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static Feature CreateWebsite(
        decimal amount = 199m)
    {
        var website = new Feature(
            FeatureCodes.Website,
            "Business Website",
            FeatureCategory.Website,
            isBaseFeature: true,
            displayOrder: 1);

        website.AddPrice(
            amount,
            BillingCycle.Monthly,
            BaseDate);

        website.AddLimit(
            FeatureLimitCodes.MaxGalleryImages,
            10,
            FeatureLimitUnit.Count);

        website.AddLimit(
            FeatureLimitCodes.MaxCatalogueItems,
            5,
            FeatureLimitUnit.Count);

        website.AddLimit(
            FeatureLimitCodes.MaxStorageMb,
            100,
            FeatureLimitUnit.Megabytes);

        website.Activate();

        return website;
    }

    public static Feature CreateGallery(
        Feature website,
        decimal amount = 49m)
    {
        var gallery = new Feature(
            FeatureCodes.ExtendedGallery,
            "Extended Gallery",
            FeatureCategory.Website);

        gallery.AddPrice(
            amount,
            BillingCycle.Monthly,
            BaseDate);

        gallery.AddDependency(website.Id);

        gallery.AddLimit(
            FeatureLimitCodes.MaxGalleryImages,
            50,
            FeatureLimitUnit.Count);

        gallery.Activate();

        return gallery;
    }

    public static Feature CreateBooking(
        Feature website,
        decimal amount = 149m)
    {
        var booking = new Feature(
            FeatureCodes.AppointmentBooking,
            "Appointment Booking",
            FeatureCategory.BusinessManagement);

        booking.AddPrice(
            amount,
            BillingCycle.Monthly,
            BaseDate);

        booking.AddDependency(website.Id);

        booking.Activate();

        return booking;
    }

    public static Feature CreateAdvancedAdmin(
        Feature website,
        decimal amount = 99m)
    {
        var admin = new Feature(
            FeatureCodes.AdvancedAdmin,
            "Advanced Admin",
            FeatureCategory.BusinessManagement);

        admin.AddPrice(
            amount,
            BillingCycle.Monthly,
            BaseDate);

        admin.AddDependency(website.Id);

        admin.Activate();

        return admin;
    }

    public static Subscription CreateActiveSubscription(
        Guid tenantId,
        params Feature[] features)
    {
        var subscription = new Subscription(tenantId);

        subscription.Activate(
            features,
            BaseDate,
            Guid.NewGuid());

        return subscription;
    }
}