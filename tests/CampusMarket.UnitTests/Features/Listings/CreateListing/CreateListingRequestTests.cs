using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.CreateListing;
using CampusMarket.UnitTests.TestData;

namespace CampusMarket.UnitTests.Features.Listings.CreateListing;

public sealed class CreateListingRequestTests
{
    [Fact]
    public void Given_Values_When_CreatingRequest_Then_PropertiesExposeThem()
    {
        var sellerId = TestIds.SellerId;

        var request = new CreateListingRequest(sellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, 100m, "RON");

        request.SellerId.Should().Be(sellerId);
        request.Title.Should().Be("Calculus I");
        request.Description.Should().Be("Barely used");
        request.Category.Should().Be(ListingCategory.Textbook);
        request.Condition.Should().Be(ItemCondition.Good);
        request.Price.Should().Be(100m);
        request.Currency.Should().Be("RON");
    }
}
