using Xunit;

namespace Flexora.UnitTests.Domain.Subscriptions;

public class FeatureDependencyTests
{
    [Fact]
    public void AddDependency_ShouldCreateDependency()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var gallery = SubscriptionTestData.CreateGallery(website);

        var dependency = Assert.Single(gallery.Dependencies);

        Assert.Equal(gallery.Id, dependency.FeatureId);
        Assert.Equal(website.Id, dependency.RequiredFeatureId);
    }

    [Fact]
    public void AddDependency_WithEmptyId_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        Assert.Throws<ArgumentException>(() =>
            website.AddDependency(Guid.Empty));
    }

    [Fact]
    public void AddDependency_WithSelfReference_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        Assert.Throws<InvalidOperationException>(() =>
            website.AddDependency(website.Id));

        Assert.Empty(website.Dependencies);
    }

    [Fact]
    public void AddDependency_WithDuplicateDependency_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var gallery = SubscriptionTestData.CreateGallery(website);

        Assert.Throws<InvalidOperationException>(() =>
            gallery.AddDependency(website.Id));

        Assert.Single(gallery.Dependencies);
    }

    [Fact]
    public void HasDependency_WithExistingDependency_ShouldReturnTrue()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var booking = SubscriptionTestData.CreateBooking(website);

        Assert.True(booking.HasDependency(website.Id));
    }

    [Fact]
    public void HasDependency_WithMissingDependency_ShouldReturnFalse()
    {
        var website = SubscriptionTestData.CreateWebsite();

        Assert.False(website.HasDependency(Guid.NewGuid()));
    }

    [Fact]
    public void RemoveDependency_ShouldRemoveDependency()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var gallery = SubscriptionTestData.CreateGallery(website);

        gallery.RemoveDependency(website.Id);

        Assert.Empty(gallery.Dependencies);
        Assert.False(gallery.HasDependency(website.Id));
    }

    [Fact]
    public void RemoveDependency_WithUnknownId_ShouldThrow()
    {
        var website = SubscriptionTestData.CreateWebsite();

        Assert.Throws<InvalidOperationException>(() =>
            website.RemoveDependency(Guid.NewGuid()));
    }

    [Fact]
    public void AddDependency_ShouldAllowMultipleDependencies()
    {
        var website = SubscriptionTestData.CreateWebsite();

        var admin = SubscriptionTestData.CreateAdvancedAdmin(website);

        var booking = SubscriptionTestData.CreateBooking(website);

        booking.AddDependency(admin.Id);

        Assert.Equal(2, booking.Dependencies.Count);
        Assert.True(booking.HasDependency(website.Id));
        Assert.True(booking.HasDependency(admin.Id));
    }
}