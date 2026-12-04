using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.GetListings;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.GetListings;

public sealed class GetListingsHandlerTests
{
    private static readonly Guid FirstId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid SecondId = Guid.Parse("00000000-0000-0000-0000-000000000002");

    private readonly FakeListingRepository _listings = new();
    private readonly GetListingsHandler _handler;

    // Published: drafts never appear in GetListings (see the Draft tests below).
    private readonly Listing _cheapTextbook = Published(Build.DraftListing(price: 50m, category: ListingCategory.Textbook,
        createdAt: Build.Now, id: TestIds.ListingId));
    private readonly Listing _laptop = Published(Build.DraftListing(price: 100m, category: ListingCategory.Laptop,
        createdAt: Build.Now + TimeSpan.FromHours(1), id: TestIds.OtherListingId));
    private readonly Listing _expensiveTextbook = Published(Build.DraftListing(price: 150m, category: ListingCategory.Textbook,
        createdAt: Build.Now + TimeSpan.FromHours(2), id: TestIds.ThirdListingId));

    private static Listing Published(Listing listing)
    {
        listing.Publish();
        return listing;
    }

    public GetListingsHandlerTests() => _handler = new GetListingsHandler(_listings);

    private static GetListingsQuery Query(
        ListingCategory? category = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int page = 1,
        int pageSize = 20,
        ListingStatus? status = null,
        ListingSort sort = ListingSort.Oldest,
        string? search = null) =>
        new(category, minPrice, maxPrice, page, pageSize, status, sort, search);

    private static Listing Titled(Guid id, string title, string? description = null) =>
        Published(Listing.Create(TestIds.SellerId, title, description, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(10m).Value, Build.Now, id).Value);

    private static Listing ListingWithId(Guid id, DateTimeOffset createdAt) =>
        Published(Listing.Create(TestIds.SellerId, "Calculus I", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(10m).Value, createdAt, id).Value);

    [Fact]
    public async Task Given_NoFilters_When_GettingListings_Then_ReturnsAllListings()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Select(i => i.Id).Should().Equal(_cheapTextbook.Id, _laptop.Id, _expensiveTextbook.Id);
        result.Value.Page.Should().Be(1);
        result.Value.PageSize.Should().Be(20);
        result.Value.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Given_StoredListing_When_GettingListings_Then_ItemIsMappedToSummary()
    {
        _listings.Seed(_laptop);

        var result = await _handler.HandleAsync(Query(), CancellationToken.None);

        result.Value.Items.Should().BeEquivalentTo([new ListingSummary(_laptop.Id, TestIds.SellerId, "Calculus I",
            ListingCategory.Laptop, ItemCondition.Good, 100m, "RON", ListingStatus.Active, null)]);
    }

    [Fact]
    public async Task Given_NoListings_When_GettingListings_Then_ReturnsEmptyPage()
    {
        var result = await _handler.HandleAsync(Query(), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_CategoryFilter_When_GettingListings_Then_ReturnsOnlyThatCategory()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(category: ListingCategory.Textbook), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_cheapTextbook.Id, _expensiveTextbook.Id);
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Given_MinPrice_When_GettingListings_Then_ReturnsListingsAtOrAboveIt()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(minPrice: 100m), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_laptop.Id, _expensiveTextbook.Id);
    }

    [Fact]
    public async Task Given_MaxPrice_When_GettingListings_Then_ReturnsListingsAtOrBelowIt()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(maxPrice: 100m), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_cheapTextbook.Id, _laptop.Id);
    }

    [Fact]
    public async Task Given_EqualMinAndMaxPrice_When_GettingListings_Then_ReturnsListingsAtExactlyThatPrice()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(minPrice: 100m, maxPrice: 100m), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_laptop.Id);
    }

    [Fact]
    public async Task Given_ListingsSeededOutOfOrder_When_GettingListings_Then_OrderedByCreatedAt()
    {
        _listings.Seed(_expensiveTextbook, _cheapTextbook, _laptop);

        var result = await _handler.HandleAsync(Query(), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_cheapTextbook.Id, _laptop.Id, _expensiveTextbook.Id);
    }

    [Fact]
    public async Task Given_ListingsWithSameCreatedAt_When_GettingListings_Then_OrderedById()
    {
        _listings.Seed(ListingWithId(SecondId, Build.Now), ListingWithId(FirstId, Build.Now));

        var result = await _handler.HandleAsync(Query(), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(FirstId, SecondId);
    }

    [Fact]
    public async Task Given_StatusFilter_When_GettingListings_Then_ReturnsOnlyListingsInThatStatus()
    {
        _laptop.Reserve(TestIds.BuyerId, 0, Build.Now);
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(status: ListingStatus.Reserved), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_laptop.Id);
        result.Value.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_SortNewest_When_GettingListings_Then_OrderedByCreatedAtDescending()
    {
        _listings.Seed(_cheapTextbook, _expensiveTextbook, _laptop);

        var result = await _handler.HandleAsync(Query(sort: ListingSort.Newest), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_expensiveTextbook.Id, _laptop.Id, _cheapTextbook.Id);
    }

    [Fact]
    public async Task Given_SortNewestAndSameCreatedAt_When_GettingListings_Then_OrderedByIdDescending()
    {
        _listings.Seed(ListingWithId(FirstId, Build.Now), ListingWithId(SecondId, Build.Now));

        var result = await _handler.HandleAsync(Query(sort: ListingSort.Newest), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(SecondId, FirstId);
    }

    [Fact]
    public async Task Given_SortNewestAndPageSize_When_GettingListings_Then_FirstPageHoldsTheNewest()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(pageSize: 2, sort: ListingSort.Newest), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_expensiveTextbook.Id, _laptop.Id);
        result.Value.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Given_ThreeListings_When_GettingSecondPageOfTwo_Then_ReturnsLastListingAndFullCount()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(page: 2, pageSize: 2), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_expensiveTextbook.Id);
        result.Value.Page.Should().Be(2);
        result.Value.PageSize.Should().Be(2);
        result.Value.TotalCount.Should().Be(3);
    }

    [Theory]
    [InlineData(0, 20, "page must be 1 or greater.")]
    [InlineData(1, 0, "pageSize must be between 1 and 100.")]
    [InlineData(1, 101, "pageSize must be between 1 and 100.")]
    public async Task Given_InvalidPaging_When_GettingListings_Then_ReturnsValidation(int page, int pageSize, string message)
    {
        var query = Query(page: page, pageSize: pageSize);

        var result = await _handler.HandleAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be(message);
    }

    [Fact]
    public async Task Given_MinPriceAboveMaxPrice_When_GettingListings_Then_ReturnsValidation()
    {
        var query = Query(minPrice: 200m, maxPrice: 100m);

        var result = await _handler.HandleAsync(query, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("minPrice cannot be greater than maxPrice.");
    }

    [Fact]
    public async Task Given_StoredListings_When_GettingListings_Then_NothingIsWritten()
    {
        _listings.Seed(_cheapTextbook, _laptop, _expensiveTextbook);

        await _handler.HandleAsync(Query(), CancellationToken.None);

        _listings.WriteCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_SearchTerm_When_GettingListings_Then_MatchesTitleOrDescriptionIgnoringCase()
    {
        var inTitle = Titled(TestIds.ListingId, "Calculus Textbook");
        var inDescription = Titled(TestIds.OtherListingId, "Old book", "Great for CALCULUS students");
        var other = Titled(TestIds.ThirdListingId, "Physics II");
        _listings.Seed(inTitle, inDescription, other);

        var result = await _handler.HandleAsync(Query(search: "calculus"), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().BeEquivalentTo([inTitle.Id, inDescription.Id]);
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Given_SearchWithoutDiacritics_When_GettingListings_Then_MatchesTextWithDiacritics()
    {
        var listing = Titled(TestIds.ListingId, "Cărți de Matematică", "Ștampilă pe copertă");
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(Query(search: "carti stampila"), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.Id.Should().Be(listing.Id);
    }

    [Fact]
    public async Task Given_SeveralTerms_When_GettingListings_Then_EveryTermMustMatch()
    {
        var both = Titled(TestIds.ListingId, "Calculus I", "Hardcover edition");
        var onlyOne = Titled(TestIds.OtherListingId, "Calculus II", "Paperback");
        _listings.Seed(both, onlyOne);

        var result = await _handler.HandleAsync(Query(search: "  calculus   hardcover "), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.Id.Should().Be(both.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_BlankSearch_When_GettingListings_Then_ReturnsAllListings(string? search)
    {
        _listings.Seed(_cheapTextbook, _laptop);

        var result = await _handler.HandleAsync(Query(search: search), CancellationToken.None);

        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Given_SearchAndCategory_When_GettingListings_Then_BothFiltersApply()
    {
        _listings.Seed(_cheapTextbook, _laptop);

        var result = await _handler.HandleAsync(
            Query(category: ListingCategory.Laptop, search: "calculus"), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_laptop.Id);
    }

    [Fact]
    public async Task Given_SearchOverTheLimit_When_GettingListings_Then_ReturnsValidationError()
    {
        var result = await _handler.HandleAsync(Query(search: new string('a', 101)), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("search must be at most 100 characters.");
    }

    [Fact]
    public async Task Given_ListingWithPhotos_When_GettingListings_Then_CoverPhotoUrlIsTheFirstPhoto()
    {
        var cover = Build.AddPhoto(_laptop);
        Build.AddPhoto(_laptop);
        _listings.Seed(_laptop);

        var result = await _handler.HandleAsync(Query(), CancellationToken.None);

        result.Value.Items.Single().CoverPhotoUrl.Should().Be($"/api/v1/listings/{_laptop.Id}/photos/{cover.Id}");
    }

    [Fact]
    public async Task Given_DraftAndPublishedListings_When_GettingListingsWithoutStatus_Then_DraftsAreLeftOut()
    {
        var draft = Build.DraftListing(id: TestIds.ListingId, createdAt: Build.Now - TimeSpan.FromHours(1));
        _laptop.Reserve(TestIds.BuyerId, 0, Build.Now);
        _listings.Seed(draft, _laptop, _expensiveTextbook);

        var result = await _handler.HandleAsync(Query(), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_laptop.Id, _expensiveTextbook.Id);
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Given_OnlyDrafts_When_SearchingForThem_Then_ReturnsEmptyPage()
    {
        _listings.Seed(Build.DraftListing());

        var result = await _handler.HandleAsync(Query(search: "calculus"), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_DraftStatusFilter_When_GettingListings_Then_ReturnsValidationError()
    {
        _listings.Seed(Build.DraftListing());

        var result = await _handler.HandleAsync(Query(status: ListingStatus.Draft), CancellationToken.None);

        result.Error.Should().Be(ListingErrors.DraftsNotListed);
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }
}
