using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Listings.CreateListing;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.CreateListing;

public sealed class CreateListingHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeMemberRepository _members = new();
    private readonly FakeClock _clock = new(Build.Now);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CreateListingHandler _handler;
    private readonly Member _seller = Build.NewMember();

    public CreateListingHandlerTests()
    {
        _members.Seed(_seller);
        _handler = new CreateListingHandler(_listings, _members, _unitOfWork, _clock);
    }

    private CreateListingCommand Command(string? title = "  Calculus I ", string? currency = "eur", decimal price = 99.999m) =>
        new(_seller.Id, title, "Barely used", ListingCategory.Textbook, ItemCondition.Good, price, currency);

    [Fact]
    public async Task Given_ExistingSeller_When_CreatingListing_Then_ReturnsDraftListing()
    {
        var command = Command();

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new
        {
            SellerId = _seller.Id,
            Title = "Calculus I",
            Description = "Barely used",
            Category = ListingCategory.Textbook,
            Condition = ItemCondition.Good,
            Price = 100.00m,
            Currency = "EUR",
            Status = ListingStatus.Draft,
            Version = 1,
            CreatedAt = Build.Now
        });
    }

    [Fact]
    public async Task Given_ExistingSeller_When_CreatingListing_Then_ListingIsStoredWithReturnedId()
    {
        var command = Command();

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        var stored = _listings.Stored.Should().ContainSingle().Subject;
        stored.Id.Should().Be(result.Value.Id);
        stored.SellerId.Should().Be(_seller.Id);
        stored.Title.Should().Be("Calculus I");
        stored.Status.Should().Be(ListingStatus.Draft);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ClockAdvancedOneHour_When_CreatingListing_Then_CreatedAtIsClockTime()
    {
        _clock.Advance(TimeSpan.FromHours(1));

        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        result.Value.CreatedAt.Should().Be(new DateTimeOffset(2026, 1, 15, 11, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Given_NullCurrency_When_CreatingListing_Then_CurrencyIsRon()
    {
        var command = Command(currency: null);

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Value.Currency.Should().Be("RON");
    }

    [Theory]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("R0N")]
    public async Task Given_InvalidCurrency_When_CreatingListing_Then_ReturnsValidationAndStoresNothing(string currency)
    {
        var command = Command(currency: currency);

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Currency must be a 3-letter code such as RON or EUR.");
        _listings.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_BlankTitle_When_CreatingListing_Then_ReturnsValidationAndStoresNothing()
    {
        var command = Command(title: "   ");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Title is required.");
        _listings.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ZeroPrice_When_CreatingListing_Then_ReturnsValidation()
    {
        var command = Command(price: 0m);

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Price must be greater than zero.");
    }

    [Fact]
    public async Task Given_MissingSeller_When_CreatingListing_Then_ReturnsValidationAndStoresNothing()
    {
        var sellerId = TestIds.SellerId;
        var command = new CreateListingCommand(sellerId, "Calculus I", null, ListingCategory.Textbook,
            ItemCondition.Good, 100m, null);

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be($"Seller {sellerId} does not exist.");
        _listings.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_OriginalPriceAndPurchaseDate_When_CreatingListing_Then_TheyAreStored()
    {
        var command = new CreateListingCommand(_seller.Id, "Calculus I", null, ListingCategory.Textbook,
            ItemCondition.Good, 50m, "RON", 120m, new DateOnly(2025, 9, 1));

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var stored = _listings.Stored.Should().ContainSingle().Subject;
        stored.OriginalPrice.Should().Be(Money.Create(120m).Value);
        stored.PurchasedOn.Should().Be(new DateOnly(2025, 9, 1));
    }

    [Fact]
    public async Task Given_NegativeOriginalPrice_When_CreatingListing_Then_ReturnsValidationAndStoresNothing()
    {
        var command = new CreateListingCommand(_seller.Id, "Calculus I", null, ListingCategory.Textbook,
            ItemCondition.Good, 50m, "RON", -1m);

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Amount cannot be negative.");
        _listings.Stored.Should().BeEmpty();
    }
}
