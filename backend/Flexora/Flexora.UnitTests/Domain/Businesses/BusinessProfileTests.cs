using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.ValueObjects;
using Xunit;

namespace Flexora.UnitTests.Domain.Businesses;

public class BusinessProfileTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateProfile()
    {
        var tenantId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        var profile = new BusinessProfile(
            tenantId,
            categoryId);

        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.Equal(tenantId, profile.TenantId);
        Assert.Equal(categoryId, profile.BusinessCategoryId);
        Assert.Equal("Asia/Kolkata", profile.TimeZone);
        Assert.Empty(profile.WorkingHours);
    }

    [Fact]
    public void Constructor_WithEmptyTenantId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(() =>
            new BusinessProfile(Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Constructor_WithEmptyCategoryId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(() =>
            new BusinessProfile(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void ChangeCategory_ShouldUpdateCategory()
    {
        var profile = CreateProfile();
        var categoryId = Guid.NewGuid();

        profile.ChangeCategory(categoryId);

        Assert.Equal(categoryId, profile.BusinessCategoryId);
    }

    [Fact]
    public void ChangeCategory_WithEmptyId_ShouldThrowException()
    {
        var profile = CreateProfile();

        Assert.Throws<ArgumentException>(() =>
            profile.ChangeCategory(Guid.Empty));
    }

    [Fact]
    public void UpdateDescription_ShouldTrimDescription()
    {
        var profile = CreateProfile();

        profile.UpdateDescription("  Homemade cakes  ");

        Assert.Equal("Homemade cakes", profile.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateDescription_WithEmptyValue_ShouldStoreNull(
        string? description)
    {
        var profile = CreateProfile();

        profile.UpdateDescription(description);

        Assert.Null(profile.Description);
    }

    [Fact]
    public void UpdateDescription_WithLongText_ShouldThrowException()
    {
        var profile = CreateProfile();
        var description = new string('A', 2001);

        Assert.Throws<ArgumentException>(() =>
            profile.UpdateDescription(description));
    }

    [Fact]
    public void UpdateContactInformation_ShouldSaveValidDetails()
    {
        var profile = CreateProfile();

        profile.UpdateContactInformation(
            "business@example.com",
            "+919876543210",
            "+919876543211");

        Assert.Equal("business@example.com", profile.Email);
        Assert.Equal("+919876543210", profile.Phone);
        Assert.Equal("+919876543211", profile.WhatsAppNumber);
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("@example.com")]
    [InlineData("business@")]
    [InlineData("business@@example.com")]
    public void UpdateContactInformation_WithInvalidEmail_ShouldThrow(
        string email)
    {
        var profile = CreateProfile();

        Assert.Throws<ArgumentException>(() =>
            profile.UpdateContactInformation(email, null, null));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("abcdefghij")]
    [InlineData("98765@4321")]
    [InlineData("1234567890123456")]
    [InlineData("++919876543210")]
    public void UpdateContactInformation_WithInvalidPhone_ShouldThrow(
        string phone)
    {
        var profile = CreateProfile();

        Assert.Throws<ArgumentException>(() =>
            profile.UpdateContactInformation(null, phone, null));
    }

    [Fact]
    public void InvalidContactUpdate_ShouldPreserveExistingDetails()
    {
        var profile = CreateProfile();

        profile.UpdateContactInformation(
            "original@example.com",
            "9876543210",
            null);

        Assert.Throws<ArgumentException>(() =>
            profile.UpdateContactInformation(
                "new@example.com",
                "123",
                null));

        Assert.Equal("original@example.com", profile.Email);
        Assert.Equal("9876543210", profile.Phone);
    }

    [Fact]
    public void UpdateAddress_ShouldSaveAddress()
    {
        var profile = CreateProfile();

        var address = new BusinessAddress(
            "12, Gandhi Street",
            "Coimbatore",
            "Tamil Nadu",
            "India",
            "641001");

        profile.UpdateAddress(address);

        Assert.Equal(address, profile.Address);
        Assert.Equal("Coimbatore", profile.Address?.City);
    }

    [Fact]
    public void UpdateSocialLinks_ShouldSaveSocialLinks()
    {
        var profile = CreateProfile();

        var links = new SocialLinks(
            instagram: "https://www.instagram.com/example");

        profile.UpdateSocialLinks(links);

        Assert.Equal(links, profile.SocialLinks);
    }

    [Fact]
    public void UpdateLogo_ShouldSaveMediaId()
    {
        var profile = CreateProfile();
        var mediaId = Guid.NewGuid();

        profile.UpdateLogo(mediaId);

        Assert.Equal(mediaId, profile.LogoMediaId);
    }

    [Fact]
    public void UpdateLogo_WithEmptyId_ShouldThrowException()
    {
        var profile = CreateProfile();

        Assert.Throws<ArgumentException>(() =>
            profile.UpdateLogo(Guid.Empty));
    }

    [Fact]
    public void RemoveLogo_ShouldClearMediaId()
    {
        var profile = CreateProfile();

        profile.UpdateLogo(Guid.NewGuid());
        profile.RemoveLogo();

        Assert.Null(profile.LogoMediaId);
    }

    [Fact]
    public void UpdateTimeZone_WithValidTimeZone_ShouldUpdate()
    {
        var profile = CreateProfile();

        profile.UpdateTimeZone("UTC");

        Assert.Equal("UTC", profile.TimeZone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Invalid/TimeZone")]
    public void UpdateTimeZone_WithInvalidValue_ShouldThrow(
        string timeZone)
    {
        var profile = CreateProfile();

        Assert.Throws<ArgumentException>(() =>
            profile.UpdateTimeZone(timeZone));
    }

    [Fact]
    public void SetWorkingHours_ShouldSaveWorkingHours()
    {
        var profile = CreateProfile();

        var hours = new List<WorkingHours>
        {
            new(
                DayOfWeek.Monday,
                new TimeOnly(9, 0),
                new TimeOnly(18, 0)),

            new(
                DayOfWeek.Sunday,
                null,
                null,
                true)
        };

        profile.SetWorkingHours(hours);

        Assert.Equal(2, profile.WorkingHours.Count);
    }

    [Fact]
    public void SetWorkingHours_WithDuplicateDays_ShouldThrow()
    {
        var profile = CreateProfile();

        var hours = new List<WorkingHours>
        {
            new(
                DayOfWeek.Monday,
                new TimeOnly(9, 0),
                new TimeOnly(18, 0)),

            new(
                DayOfWeek.Monday,
                new TimeOnly(10, 0),
                new TimeOnly(17, 0))
        };

        Assert.Throws<ArgumentException>(() =>
            profile.SetWorkingHours(hours));

        Assert.Empty(profile.WorkingHours);
    }

    [Fact]
    public void SetWorkingHours_WithNullCollection_ShouldThrow()
    {
        var profile = CreateProfile();

        Assert.Throws<ArgumentNullException>(() =>
            profile.SetWorkingHours(null!));
    }

    private static BusinessProfile CreateProfile()
    {
        return new BusinessProfile(
            Guid.NewGuid(),
            Guid.NewGuid());
    }
}