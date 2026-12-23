using Flexora.Domain.Entities.Businesses;
using Xunit;

namespace Flexora.UnitTests.Domain;

public sealed class GalleryTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(50)]
    public void LimitCountsOnlyGalleryAndPreservesOrder(int limit)
    {
        var profile = new BusinessProfile(Guid.NewGuid(), Guid.NewGuid());
        var logo = Guid.NewGuid();
        profile.UpdateLogo(logo);
        var ids = Enumerable.Range(0, limit).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var id in ids) profile.AddImage(id, limit);
        Assert.Throws<InvalidOperationException>(() => profile.AddImage(Guid.NewGuid(), limit));
        Assert.Throws<InvalidOperationException>(() => profile.AddImage(Guid.NewGuid(), 10));
        Assert.Equal(ids, profile.Gallery);
        Assert.True(profile.RemoveImage(ids[0]));
        Assert.False(profile.RemoveImage(ids[0]));
        Assert.Equal(logo, profile.LogoMediaId);
        Assert.Equal(ids.Skip(1), profile.Gallery);
    }

    [Fact]
    public void GalleryAndLogoCannotShareAnId()
    {
        var profile = new BusinessProfile(Guid.NewGuid(), Guid.NewGuid());
        var id = Guid.NewGuid();
        profile.AddImage(id, 10);
        Assert.Throws<ArgumentException>(() => profile.UpdateLogo(id));
        Assert.Throws<ArgumentException>(() => profile.AddImage(id, 10));
        Assert.Throws<ArgumentException>(() => profile.AddImage(Guid.Empty, 10));
    }
}
