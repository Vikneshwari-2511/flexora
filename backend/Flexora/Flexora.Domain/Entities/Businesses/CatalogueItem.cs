using Flexora.Domain.Common;
using Flexora.Domain.Interfaces;

namespace Flexora.Domain.Entities.Businesses;

public enum CatalogueKind { Product = 1, Service = 2 }

public sealed class CatalogueItem : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public CatalogueKind Kind { get; private set; }
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public decimal? Price { get; private set; }
    public bool IsEnabled { get; private set; }
    public bool IsAvailable { get; private set; }
    public Guid? ImageId { get; private set; }

    private CatalogueItem() { }

    public CatalogueItem(Guid tenantId, CatalogueKind kind, string name, string? description,
        decimal? price, bool enabled, bool available)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant required.");
        TenantId = tenantId;
        Update(kind, name, description, price, enabled, available);
    }

    public void Update(CatalogueKind kind, string name, string? description, decimal? price,
        bool enabled, bool available)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Choose Product or Service.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
            throw new ArgumentException("Name must contain 1 to 150 characters.");
        if (description?.Length > 2000) throw new ArgumentException("Description exceeds 2000 characters.");
        if (price is decimal amount && (amount < 0 || amount > 9999999999.99m || decimal.Round(amount, 2) != amount))
            throw new ArgumentException("Enter a non-negative INR price with at most two decimal places.");
        Kind = kind;
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Price = price;
        IsEnabled = enabled;
        IsAvailable = available;
    }

    public void SetImage(Guid? imageId)
    {
        if (imageId == Guid.Empty) throw new ArgumentException("Invalid image ID.");
        ImageId = imageId;
    }
}
