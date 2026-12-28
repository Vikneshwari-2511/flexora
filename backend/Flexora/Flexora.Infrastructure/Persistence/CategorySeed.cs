using Flexora.Domain.Entities.Businesses;
using Microsoft.EntityFrameworkCore;

namespace Flexora.Infrastructure.Persistence;

public static class CategorySeed
{
    public static async Task RunAsync(FlexoraDbContext db)
    {
        var existing = await db.BusinessCategories.Select(c => c.Code).ToListAsync();
        foreach (var (code, name) in new[] { ("BAKERY", "Bakery"), ("BRIDAL", "Bridal makeup"),
            ("RENTAL", "Jewellery rental"), ("TRAVEL", "Travel"), ("BIKE", "Bike shop"),
            ("FINANCE", "Finance"), ("ICE", "Ice cream shop"),
            ("DOCTOR", "Doctor appointments"),
            ("THERAPY", "Therapy clinic"),
            ("PHYSIO", "Physiotherapy clinic"),
            ("JEWEL", "Jewellery"), ("OTHER", "Other") })
        {
            if (!existing.Contains(code)) db.BusinessCategories.Add(new BusinessCategory(name, code));
        }
        await db.SaveChangesAsync();
    }
}
