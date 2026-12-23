using Flexora.Domain.Entities.Businesses;
using Xunit;

namespace Flexora.UnitTests.Domain;

public sealed class DesignTests
{
    [Theory]
    [InlineData("Unknown", "#006958", "Modern")]
    [InlineData("Classic", "red", "Modern")]
    [InlineData("Market", "#000000", "Invalid")]
    public void InvalidDesignLeavesExistingSettings(string template, string color, string font)
    {
        var p = new BusinessProfile(Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => p.Customize(template, color, font, null, null, null, null));
        Assert.Equal("Classic", p.Template);
        Assert.Equal("#006958", p.BrandColor);
        Assert.Equal("Modern", p.HeadingFont);
    }

    [Fact]
    public void BannerMustBelongToGalleryAndClearsOnRemoval()
    {
        var p = new BusinessProfile(Guid.NewGuid(), Guid.NewGuid());
        var id = Guid.NewGuid();
        void Save() => p.Customize("Studio", "#893957", "Editorial", "Hello", "வணக்கம்", null, id);
        Assert.Throws<ArgumentException>(Save);
        p.AddImage(id, 10);
        Save();
        Assert.Equal("வணக்கம்", p.TamilHeadline);
        Assert.Equal(id, p.BannerId);
        p.RemoveImage(id);
        Assert.Null(p.BannerId);
    }
}
