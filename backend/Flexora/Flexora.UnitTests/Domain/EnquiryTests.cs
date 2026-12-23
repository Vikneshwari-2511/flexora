using Flexora.Domain.Entities.Businesses;
using Xunit;

namespace Flexora.UnitTests.Domain;

public sealed class EnquiryTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData(" ", " ")]
    [InlineData("no-at-sign", null)]
    [InlineData(null, "abc1234")]
    public void InvalidContactIsRejected(string? email, string? phone) =>
        Assert.Throws<ArgumentException>(() => new Enquiry(Guid.NewGuid(), "Guest", email, phone, "Hello"));

    [Fact]
    public void SubjectMustBeEnabledAndBelongToBusiness()
    {
        var id = Guid.NewGuid();
        var item = new CatalogueItem(id, CatalogueKind.Service, "Makeup", null, null, true, true);
        Enquiry Ask(Guid tenant) => new(tenant, "Guest", null, "+919000000000", "Hello", item);
        Assert.Throws<ArgumentException>(() => Ask(Guid.NewGuid()));
        var saved = Ask(id);
        item.Update(CatalogueKind.Service, "New name", null, null, false, true);
        Assert.Equal("Makeup", saved.ItemName);
        Assert.Throws<ArgumentException>(() => Ask(id));
        Assert.Equal(EnquiryStatus.New, saved.Status);
        Assert.Throws<ArgumentOutOfRangeException>(() => saved.ChangeStatus((EnquiryStatus)99));
    }
}
