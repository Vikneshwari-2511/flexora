using Flexora.Domain.ValueObjects;
using Xunit;

namespace Flexora.UnitTests.Domain.ValueObjects;

public class SocialLinksTests
{
    [Fact]
    public void Constructor_WithValidLinks_ShouldCreateSocialLinks()
    {
        var links = new SocialLinks(
            instagram: "https://www.instagram.com/example",
            facebook: "https://www.facebook.com/example",
            website: "https://example.com");

        Assert.Equal(
            "https://www.instagram.com/example",
            links.Instagram);

        Assert.Equal(
            "https://www.facebook.com/example",
            links.Facebook);

        Assert.Equal("https://example.com/", links.Website);
    }

    [Fact]
    public void Constructor_WithoutLinks_ShouldAllowNullValues()
    {
        var links = new SocialLinks();

        Assert.Null(links.Instagram);
        Assert.Null(links.Facebook);
        Assert.Null(links.Website);
        Assert.Null(links.LinkedIn);
        Assert.Null(links.YouTube);
    }

    [Theory]
    [InlineData("invalid-url")]
    [InlineData("http://example.com")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://user:password@example.com")]
    [InlineData("www.example.com")]
    public void Constructor_WithInvalidUrl_ShouldThrowException(
        string url)
    {
        Assert.Throws<ArgumentException>(() =>
            new SocialLinks(website: url));
    }

    [Fact]
    public void Constructor_WithWhitespace_ShouldStoreNull()
    {
        var links = new SocialLinks(
            instagram: "   ",
            facebook: "");

        Assert.Null(links.Instagram);
        Assert.Null(links.Facebook);
    }

    [Fact]
    public void Constructor_WithLongUrl_ShouldThrowException()
    {
        var url = "https://example.com/" +
                  new string('a', 2050);

        Assert.Throws<ArgumentException>(() =>
            new SocialLinks(website: url));
    }
}