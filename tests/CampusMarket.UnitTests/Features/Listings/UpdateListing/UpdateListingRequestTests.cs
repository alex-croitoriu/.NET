using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.UpdateListing;

namespace CampusMarket.UnitTests.Features.Listings.UpdateListing;

public sealed class UpdateListingRequestTests
{
    [Fact]
    public void Given_Values_When_CreatingRequest_Then_PropertiesExposeThem()
    {
        var request = new UpdateListingRequest("Linear Algebra", "Some notes", ListingCategory.ProblemSet,
            ItemCondition.Worn, 45.5m, "EUR");

        request.Title.Should().Be("Linear Algebra");
        request.Description.Should().Be("Some notes");
        request.Category.Should().Be(ListingCategory.ProblemSet);
        request.Condition.Should().Be(ItemCondition.Worn);
        request.Price.Should().Be(45.5m);
        request.Currency.Should().Be("EUR");
    }
}
