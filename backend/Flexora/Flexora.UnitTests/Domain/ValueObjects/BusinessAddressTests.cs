using Flexora.Domain.ValueObjects;
using Xunit;

namespace Flexora.UnitTests.Domain.ValueObjects;

public class BusinessAddressTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateAddress()
    {
        var address = new BusinessAddress(
            "12, Gandhi Street",
            "Coimbatore",
            "Tamil Nadu",
            "India",
            "641001");

        Assert.Equal("12, Gandhi Street", address.AddressLine);
        Assert.Equal("Coimbatore", address.City);
        Assert.Equal("Tamil Nadu", address.State);
        Assert.Equal("India", address.Country);
        Assert.Equal("641001", address.PostalCode);
    }

    [Fact]
    public void Constructor_ShouldTrimValues()
    {
        var address = new BusinessAddress(
            "  Main Road  ",
            "  Chennai  ",
            "  Tamil Nadu  ",
            "  India  ",
            "  600001  ");

        Assert.Equal("Main Road", address.AddressLine);
        Assert.Equal("Chennai", address.City);
        Assert.Equal("Tamil Nadu", address.State);
        Assert.Equal("India", address.Country);
        Assert.Equal("600001", address.PostalCode);
    }

    [Fact]
    public void Constructor_WithEmptyValues_ShouldStoreNull()
    {
        var address = new BusinessAddress(
            "",
            "   ",
            null,
            "",
            null);

        Assert.Null(address.AddressLine);
        Assert.Null(address.City);
        Assert.Null(address.State);
        Assert.Null(address.Country);
        Assert.Null(address.PostalCode);
    }

    [Fact]
    public void Constructor_WithLongAddress_ShouldThrowException()
    {
        var addressLine = new string('A', 501);

        Assert.Throws<ArgumentException>(() =>
            new BusinessAddress(
                addressLine, null, null, null, null));
    }

    [Fact]
    public void Constructor_WithLongCity_ShouldThrowException()
    {
        var city = new string('A', 101);

        Assert.Throws<ArgumentException>(() =>
            new BusinessAddress(
                null, city, null, null, null));
    }

    [Fact]
    public void Constructor_WithLongPostalCode_ShouldThrowException()
    {
        var postalCode = new string('1', 16);

        Assert.Throws<ArgumentException>(() =>
            new BusinessAddress(
                null, null, null, null, postalCode));
    }

    [Fact]
    public void Addresses_WithSameValues_ShouldBeEqual()
    {
        var first = new BusinessAddress(
            "Main Road", "Chennai",
            "Tamil Nadu", "India", "600001");

        var second = new BusinessAddress(
            "Main Road", "Chennai",
            "Tamil Nadu", "India", "600001");

        Assert.Equal(first, second);
    }
}