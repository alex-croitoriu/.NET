using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Members.GetMyListings;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Members.GetMyListings;

public sealed class GetMyListingsHandlerTests
{
    private static readonly DateTimeOffset OneHourLater = new(2026, 1, 15, 11, 0, 0, TimeSpan.Zero);

    private readonly FakeMemberRepository _members = new();
    private readonly FakeListingRepository _listings = new();
    private readonly GetMyListingsHandler _handler;

    public GetMyListingsHandlerTests()
    {
        _members.Seed(Build.NewMember(id: TestIds.SellerId));
        _handler = new GetMyListingsHandler(_members, _listings);
    }

    [Fact]
    public async Task Given_AnotherMembersId_When_GettingListings_Then_ReturnsForbiddenAndNothingIsWritten()
    {
        _listings.Seed(Build.DraftListing(TestIds.SellerId));

        var result = await _handler.HandleAsync(
            new GetMyListingsQuery(TestIds.SellerId, TestIds.OtherMemberId), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("You can only view your own listings.");
        _listings.WriteCount.Should().Be(0);
        _members.WriteCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_MissingMember_When_GettingListings_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new GetMyListingsQuery(id, id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Member {id} was not found.");
    }

    [Fact]
    public async Task Given_OwnDraft_When_GettingListings_Then_ItemIsMapped()
    {
        _listings.Seed(Build.DraftListing(TestIds.SellerId));

        var result = await _handler.HandleAsync(
            new GetMyListingsQuery(TestIds.SellerId, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEquivalentTo([new MyListingItem(TestIds.ListingId, "Calculus I",
            ListingCategory.Textbook, ItemCondition.Good, 100m, "RON", ListingStatus.Draft, Build.Now, null)]);
    }

    [Fact]
    public async Task Given_ListingsOfOtherSellers_When_GettingListings_Then_OnlyOwnListingsAreReturned()
    {
        _listings.Seed(
            Build.DraftListing(TestIds.SellerId, id: TestIds.ListingId),
            Build.DraftListing(TestIds.OtherMemberId, id: TestIds.OtherListingId));

        var result = await _handler.HandleAsync(
            new GetMyListingsQuery(TestIds.SellerId, TestIds.SellerId), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(TestIds.ListingId);
    }

    [Fact]
    public async Task Given_DraftAndActiveListings_When_GettingDrafts_Then_OnlyDraftsAreReturned()
    {
        _listings.Seed(
            Build.DraftListing(TestIds.SellerId, id: TestIds.ListingId),
            Build.ActiveListing(TestIds.SellerId, TestIds.OtherListingId));

        var result = await _handler.HandleAsync(
            new GetMyListingsQuery(TestIds.SellerId, TestIds.SellerId, ListingStatus.Draft), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(TestIds.ListingId);
    }

    [Fact]
    public async Task Given_SeveralListings_When_GettingListings_Then_NewestComesFirst()
    {
        _listings.Seed(
            Build.DraftListing(TestIds.SellerId, id: TestIds.ListingId),
            Build.DraftListing(TestIds.SellerId, createdAt: OneHourLater, id: TestIds.OtherListingId));

        var result = await _handler.HandleAsync(
            new GetMyListingsQuery(TestIds.SellerId, TestIds.SellerId), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(TestIds.OtherListingId, TestIds.ListingId);
    }

    [Fact]
    public async Task Given_ListingsCreatedAtTheSameTime_When_GettingListings_Then_HigherIdComesFirst()
    {
        _listings.Seed(
            Build.DraftListing(TestIds.SellerId, id: TestIds.ListingId),
            Build.DraftListing(TestIds.SellerId, id: TestIds.OtherListingId));

        var result = await _handler.HandleAsync(
            new GetMyListingsQuery(TestIds.SellerId, TestIds.SellerId), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(TestIds.OtherListingId, TestIds.ListingId);
    }

    [Fact]
    public async Task Given_OwnListings_When_GettingListings_Then_NothingIsWritten()
    {
        _listings.Seed(Build.DraftListing(TestIds.SellerId));

        await _handler.HandleAsync(new GetMyListingsQuery(TestIds.SellerId, TestIds.SellerId), CancellationToken.None);

        _listings.WriteCount.Should().Be(0);
        _members.WriteCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_OwnListingWithPhoto_When_GettingListings_Then_CoverPhotoUrlIsSet()
    {
        var listing = Build.DraftListing(TestIds.SellerId);
        var photo = Build.AddPhoto(listing);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(
            new GetMyListingsQuery(TestIds.SellerId, TestIds.SellerId), CancellationToken.None);

        result.Value.Items.Single().CoverPhotoUrl.Should().Be($"/api/v1/listings/{listing.Id}/photos/{photo.Id}");
    }
}
