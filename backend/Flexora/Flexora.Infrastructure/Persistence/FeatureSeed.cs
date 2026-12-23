using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Flexora.Infrastructure.Persistence;

public static class FeatureSeed
{
    public static async Task RunAsync(FlexoraDbContext db)
    {
        var existing = await db.Features.ToDictionaryAsync(f => f.Code);
        var now = DateTimeOffset.UtcNow;
        Feature Add(string code, string name, FeatureCategory category, decimal amount, int order,
            Feature? required = null)
        {
            if (existing.TryGetValue(code, out var found)) return found;
            var feature = new Feature(code, name, category, code == FeatureCodes.Website, order);
            feature.AddPrice(amount, BillingCycle.Monthly, now);
            if (required != null) feature.AddDependency(required.Id);
            if (code == FeatureCodes.Website)
            {
                feature.AddLimit(FeatureLimitCodes.MaxGalleryImages, 10, FeatureLimitUnit.Count);
                feature.AddLimit(FeatureLimitCodes.MaxCatalogueItems, 5, FeatureLimitUnit.Count);
            }
            if (code == FeatureCodes.ExtendedGallery)
                feature.AddLimit(FeatureLimitCodes.MaxGalleryImages, 50, FeatureLimitUnit.Count);
            feature.Activate();
            db.Features.Add(feature);
            return feature;
        }

        var site = Add(FeatureCodes.Website, "Basic Website", FeatureCategory.Website, 199, 1);
        Add(FeatureCodes.ExtendedGallery, "Extended Gallery", FeatureCategory.Website, 49, 2, site);
        Add(FeatureCodes.AdvancedAdmin, "Advanced Admin", FeatureCategory.BusinessManagement, 99, 3, site);
        Add(FeatureCodes.AppointmentBooking, "Appointment Booking", FeatureCategory.CustomerManagement, 149, 4, site);
        Add(FeatureCodes.CustomerManagement, "Customer Management", FeatureCategory.CustomerManagement, 99, 5, site);
        Add(FeatureCodes.StaffManagement, "Staff Management", FeatureCategory.BusinessManagement, 99, 6, site);
        Add(FeatureCodes.InventoryManagement, "Inventory Management", FeatureCategory.BusinessManagement, 149, 7, site);
        Add(FeatureCodes.OnlinePayment, "Payment Integration", FeatureCategory.Commerce, 99, 8, site);
        Add(FeatureCodes.ECommerce, "E-Commerce", FeatureCategory.Commerce, 299, 9, site);
        Add(FeatureCodes.AiAssistant, "AI Receptionist", FeatureCategory.ArtificialIntelligence, 299, 10, site);
        await db.SaveChangesAsync();
    }
}
