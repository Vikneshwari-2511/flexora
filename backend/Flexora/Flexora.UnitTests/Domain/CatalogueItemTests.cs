using Flexora.Domain.Entities.Businesses;
using Xunit;

namespace Flexora.UnitTests.Domain;

public sealed class CatalogueItemTests
{
    [Theory]
    [InlineData("-1")]
    [InlineData("0.001")]
    [InlineData("10000000000")]
    public void InvalidPricePreservesOriginal(string input)
    {
        var item = new CatalogueItem(Guid.NewGuid(), CatalogueKind.Service, " Makeover ", null, null, false, true);
        Assert.Throws<ArgumentException>(() => item.Update(CatalogueKind.Product, "Other", null,
            decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture), true, true));
        Assert.Equal("Makeover", item.Name);
        Assert.Null(item.Price);
        Assert.False(item.IsEnabled);
    }

    [Fact]
    public void FreeAndUnpricedAreDifferent()
    {
        var item = new CatalogueItem(Guid.NewGuid(), CatalogueKind.Product, "Sample", null, 0m, true, true);
        Assert.Equal(0m, item.Price);
        item.Update(CatalogueKind.Service, "Quote", null, null, true, false);
        Assert.Null(item.Price);
        Assert.True(item.IsEnabled);
        Assert.False(item.IsAvailable);
    }
}
