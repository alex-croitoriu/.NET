using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.UpdateListing;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.UpdateListing;

public sealed class UpdateListingHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly UpdateListingHandler _handler;

    public UpdateListingHandlerTests() => _handler = new UpdateListingHandler(_listings, _unitOfWork, new FakeClock(Build.Now));

    private static UpdateListingCommand Command(Guid id, string? title = " Linear Algebra ", string? currency = "eur", Guid? callerId = null) =>
        new(id, callerId ?? TestIds.SellerId, title, "Some notes", ListingCategory.ProblemSet, ItemCondition.Worn, 45.5m, currency);

    [Fact]
    public async Task Given_DraftListing_When_Updating_Then_ReturnsUpdatedListing()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.DraftListing(sellerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(Command(listing.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new UpdateListingResponse(listing.Id, sellerId, "Linear Algebra", "Some notes",
            ListingCategory.ProblemSet, ItemCondition.Worn, 45.5m, "EUR", ListingStatus.Draft, 2, Build.Now));
    }

    [Fact]
    public async Task Given_DraftListing_When_Updating_Then_StoredListingHasNewValues()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        await _handler.HandleAsync(Command(listing.Id), CancellationToken.None);

        var stored = _listings.Stored.Should().ContainSingle().Subject;
        stored.Title.Should().Be("Linear Algebra");
        stored.AskingPrice.Should().Be(Money.Create(45.5m, "EUR").Value);
        stored.Version.Should().Be(2);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NullCurrency_When_Updating_Then_CurrencyIsRon()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(Command(listing.Id, currency: null), CancellationToken.None);

        result.Value.Currency.Should().Be("RON");
    }

    [Fact]
    public async Task Given_InvalidCurrency_When_Updating_Then_ReturnsValidationAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(Command(listing.Id, currency: "EURO"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Currency must be a 3-letter code such as RON or EUR.");
        _listings.Stored.Single().Title.Should().Be("Calculus I");
        _listings.Stored.Single().Version.Should().Be(1);
    }

    [Fact]
    public async Task Given_BlankTitle_When_Updating_Then_ReturnsValidationAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(Command(listing.Id, title: "  "), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Title is required.");
        _listings.Stored.Single().Title.Should().Be("Calculus I");
        _listings.Stored.Single().Version.Should().Be(1);
    }

    [Fact]
    public async Task Given_ReservedListing_When_Updating_Then_ReturnsValidationAndListingIsUnchanged()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(Command(listing.Id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("A Reserved listing cannot be edited.");
        _listings.Stored.Single().Title.Should().Be("Calculus I");
        _listings.Stored.Single().Version.Should().Be(3);
    }

    [Fact]
    public async Task Given_MissingListing_When_Updating_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(Command(id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {id} was not found.");
    }

    [Fact]
    public async Task Given_CallerIsNotSeller_When_Updating_Then_ReturnsForbiddenAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(Command(listing.Id, callerId: TestIds.OtherMemberId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("Only the seller can update this listing.");
        _listings.Stored.Single().Title.Should().Be("Calculus I");
        _listings.Stored.Single().Version.Should().Be(1);
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Updating_Then_ReturnsConflict()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        _unitOfWork.Conflict = new ConcurrencyConflictException(
            $"Listing {listing.Id} was changed by another request.");

        var result = await _handler.HandleAsync(Command(listing.Id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Listing {listing.Id} was changed by another request.");
    }

    [Fact]
    public async Task Given_OriginalPriceAndPurchaseDate_When_Updating_Then_TheyAreStored()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        var command = new UpdateListingCommand(listing.Id, TestIds.SellerId, "Linear Algebra", null,
            ListingCategory.Textbook, ItemCondition.Good, 50m, "RON", 120m, new DateOnly(2025, 9, 1));

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var stored = _listings.Stored.Single();
        stored.OriginalPrice.Should().Be(Money.Create(120m).Value);
        stored.PurchasedOn.Should().Be(new DateOnly(2025, 9, 1));
    }

    [Fact]
    public async Task Given_NegativeOriginalPrice_When_Updating_Then_ReturnsValidationAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        var command = new UpdateListingCommand(listing.Id, TestIds.SellerId, "Linear Algebra", null,
            ListingCategory.Textbook, ItemCondition.Good, 50m, "RON", -1m);

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Amount cannot be negative.");
        _listings.Stored.Single().Version.Should().Be(1);
    }
}
