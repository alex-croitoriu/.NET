using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.UnitTests.TestData;

namespace CampusMarket.UnitTests.Domain.Listings;

public sealed class ListingTests
{
    private static readonly DateTimeOffset ReservationExpiresAt = new(2026, 1, 17, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan JustUnder48Hours = new(47, 59, 0);

    [Fact]
    public void Given_ValidDataAndId_When_Creating_Then_ListingIsDraftWithVersion1AndTrimmedTitle()
    {
        var id = TestIds.ListingId;
        var sellerId = TestIds.SellerId;

        var listing = Listing.Create(sellerId, "  Calculus I  ", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m), Build.Now, id);

        listing.Id.Should().Be(id);
        listing.SellerId.Should().Be(sellerId);
        listing.Title.Should().Be("Calculus I");
        listing.Description.Should().Be("Barely used");
        listing.Category.Should().Be(ListingCategory.Textbook);
        listing.Condition.Should().Be(ItemCondition.Good);
        listing.AskingPrice.Should().Be(Money.Create(100m));
        listing.CreatedAt.Should().Be(Build.Now);
        listing.Status.Should().Be(ListingStatus.Draft);
        listing.Version.Should().Be(1);
        listing.Reservations.Should().BeEmpty();
    }

    [Fact]
    public void Given_NoId_When_Creating_Then_IdIsGenerated()
    {
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m), Build.Now);

        listing.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void Given_NullDescription_When_Creating_Then_DescriptionIsEmpty()
    {
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", null, ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m), Build.Now);

        listing.Description.Should().BeEmpty();
    }

    [Fact]
    public void Given_EmptyId_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m), Build.Now, Guid.Empty);

        act.Should().Throw<DomainException>().WithMessage("id cannot be an empty GUID.");
    }

    [Fact]
    public void Given_EmptySellerId_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Listing.Create(Guid.Empty, "Calculus I", "desc", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("sellerId cannot be an empty GUID.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankTitle_When_Creating_Then_ThrowsDomainException(string? title)
    {
        var act = () => Listing.Create(TestIds.SellerId, title, "desc", ListingCategory.Laptop,
            ItemCondition.New, Money.Create(10m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Title is required.");
    }

    [Fact]
    public void Given_TitleLongerThan120Characters_When_Creating_Then_ThrowsDomainException()
    {
        var title = new string('t', 121);

        var act = () => Listing.Create(TestIds.SellerId, title, "desc", ListingCategory.Laptop,
            ItemCondition.New, Money.Create(10m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Title must be at most 120 characters.");
    }

    [Fact]
    public void Given_DescriptionLongerThan2000Characters_When_Creating_Then_ThrowsDomainException()
    {
        var description = new string('d', 2001);

        var act = () => Listing.Create(TestIds.SellerId, "Calculus I", description, ListingCategory.Laptop,
            ItemCondition.New, Money.Create(10m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Description must be at most 2000 characters.");
    }

    [Fact]
    public void Given_UndefinedCategory_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Listing.Create(TestIds.SellerId, "Calculus I", "desc", (ListingCategory)99,
            ItemCondition.New, Money.Create(10m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Category has an invalid value.");
    }

    [Fact]
    public void Given_UndefinedCondition_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Laptop,
            (ItemCondition)99, Money.Create(10m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Condition has an invalid value.");
    }

    [Fact]
    public void Given_NullPrice_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Laptop,
            ItemCondition.New, null, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Price is required.");
    }

    [Fact]
    public void Given_ZeroPrice_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Laptop,
            ItemCondition.New, Money.Create(0m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Price must be greater than zero.");
    }

    [Fact]
    public void Given_DraftListing_When_Updating_Then_FieldsChangeAndVersionIncrements()
    {
        var listing = Build.DraftListing();

        listing.Update(" Linear Algebra ", "Some notes", ListingCategory.ProblemSet, ItemCondition.Worn,
            Money.Create(45.5m, "EUR"));

        listing.Title.Should().Be("Linear Algebra");
        listing.Description.Should().Be("Some notes");
        listing.Category.Should().Be(ListingCategory.ProblemSet);
        listing.Condition.Should().Be(ItemCondition.Worn);
        listing.AskingPrice.Should().Be(Money.Create(45.5m, "EUR"));
        listing.Status.Should().Be(ListingStatus.Draft);
        listing.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ActiveListing_When_Updating_Then_ListingStaysActiveAndVersionIncrements()
    {
        var listing = Build.ActiveListing();

        listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good, Money.Create(80m));

        listing.Title.Should().Be("Linear Algebra");
        listing.Status.Should().Be(ListingStatus.Active);
        listing.Version.Should().Be(3);
    }

    [Fact]
    public void Given_ReservedListing_When_Updating_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var act = () => listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(80m));

        act.Should().Throw<DomainException>().WithMessage("A Reserved listing cannot be edited.");
    }

    [Fact]
    public void Given_SoldListing_When_Updating_Then_ThrowsDomainException()
    {
        var listing = Build.SoldListing();

        var act = () => listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(80m));

        act.Should().Throw<DomainException>().WithMessage("A Sold listing cannot be edited.");
    }

    [Fact]
    public void Given_DraftListing_When_UpdatingWithZeroPrice_Then_ThrowsAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();

        var act = () => listing.Update("Linear Algebra", "Some notes", ListingCategory.Laptop, ItemCondition.New,
            Money.Create(0m));

        act.Should().Throw<DomainException>().WithMessage("Price must be greater than zero.");
        listing.Title.Should().Be("Calculus I");
        listing.Description.Should().Be("Barely used");
        listing.Category.Should().Be(ListingCategory.Textbook);
        listing.Condition.Should().Be(ItemCondition.Good);
        listing.AskingPrice.Should().Be(Money.Create(100m));
        listing.Version.Should().Be(1);
    }

    [Fact]
    public void Given_DraftListing_When_UpdatingWithBlankTitle_Then_ThrowsAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();

        var act = () => listing.Update("  ", "Some notes", ListingCategory.Laptop, ItemCondition.New,
            Money.Create(50m));

        act.Should().Throw<DomainException>().WithMessage("Title is required.");
        listing.Title.Should().Be("Calculus I");
        listing.Version.Should().Be(1);
    }

    [Fact]
    public void Given_DraftListing_When_Publishing_Then_StatusIsActiveAndVersionIncrements()
    {
        var listing = Build.DraftListing();

        listing.Publish();

        listing.Status.Should().Be(ListingStatus.Active);
        listing.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ActiveListing_When_Publishing_Then_ThrowsDomainException()
    {
        var listing = Build.ActiveListing();

        var act = () => listing.Publish();

        act.Should().Throw<DomainException>()
            .WithMessage("Only a draft listing can be published (current status: Active).");
    }

    [Fact]
    public void Given_ActiveListing_When_Reserving_Then_StatusIsReservedAndReservationExpiresIn48Hours()
    {
        var listing = Build.ActiveListing();

        var reservation = listing.Reserve(TestIds.BuyerId, 0, Build.Now);

        listing.Status.Should().Be(ListingStatus.Reserved);
        listing.Version.Should().Be(3);
        listing.Reservations.Should().ContainSingle().Which.Should().BeSameAs(reservation);
        reservation.ExpiresAt.Should().Be(ReservationExpiresAt);
    }

    [Fact]
    public void Given_EmptyBuyerId_When_Reserving_Then_ThrowsDomainException()
    {
        var listing = Build.ActiveListing();

        var act = () => listing.Reserve(Guid.Empty, 0, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("buyerId cannot be an empty GUID.");
    }

    [Fact]
    public void Given_SellerAsBuyer_When_Reserving_Then_ThrowsDomainException()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ActiveListing(sellerId);

        var act = () => listing.Reserve(sellerId, 0, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Sellers cannot reserve their own listing.");
    }

    [Fact]
    public void Given_DraftListing_When_Reserving_Then_ThrowsDomainException()
    {
        var listing = Build.DraftListing();

        var act = () => listing.Reserve(TestIds.BuyerId, 0, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Only published listings can be reserved.");
    }

    [Fact]
    public void Given_ReservedListing_When_Reserving_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var act = () => listing.Reserve(TestIds.OtherBuyerId, 0, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("This listing is already reserved.");
    }

    [Fact]
    public void Given_SoldListing_When_Reserving_Then_ThrowsDomainException()
    {
        var listing = Build.SoldListing();

        var act = () => listing.Reserve(TestIds.BuyerId, 0, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("A sold listing cannot be reserved.");
    }

    [Fact]
    public void Given_BuyerWithTwoActiveReservations_When_Reserving_Then_ListingIsReserved()
    {
        var listing = Build.ActiveListing();

        listing.Reserve(TestIds.BuyerId, 2, Build.Now);

        listing.Status.Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public void Given_BuyerWithThreeActiveReservations_When_Reserving_Then_ThrowsDomainException()
    {
        var listing = Build.ActiveListing();

        var act = () => listing.Reserve(TestIds.BuyerId, 3, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("A buyer can hold at most 3 active reservations.");
    }

    [Fact]
    public void Given_ReservationYoungerThan48Hours_When_AnotherBuyerReserves_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);

        var act = () => listing.Reserve(TestIds.OtherBuyerId, 0, Build.Now + JustUnder48Hours);

        act.Should().Throw<DomainException>().WithMessage("This listing is already reserved.");
    }

    [Fact]
    public void Given_ReservationOlderThan48Hours_When_Reserving_Then_PreviousReservationIsExpired()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);
        var previous = listing.Reservations.Single();

        listing.Reserve(TestIds.OtherBuyerId, 0, ReservationExpiresAt);

        previous.Status.Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public void Given_ReservationOlderThan48Hours_When_NewBuyerReserves_Then_ListingIsReservedByNewBuyer()
    {
        var newBuyerId = TestIds.OtherBuyerId;
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);

        var reservation = listing.Reserve(newBuyerId, 0, ReservationExpiresAt);

        listing.Status.Should().Be(ListingStatus.Reserved);
        listing.Version.Should().Be(5);
        reservation.BuyerId.Should().Be(newBuyerId);
        reservation.Status.Should().Be(ReservationStatus.Active);
    }

    [Fact]
    public void Given_ActiveReservation_When_CancellingReservation_Then_ListingIsActiveAndReservationCancelled()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);
        var reservation = listing.Reservations.Single();

        listing.CancelReservation(reservation.Id, Build.Now + JustUnder48Hours);

        listing.Status.Should().Be(ListingStatus.Active);
        listing.Version.Should().Be(4);
        reservation.Status.Should().Be(ReservationStatus.Cancelled);
    }

    [Fact]
    public void Given_UnknownReservationId_When_CancellingReservation_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var act = () => listing.CancelReservation(TestIds.UnknownId, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Reservation not found on this listing.");
    }

    [Fact]
    public void Given_AlreadyCancelledReservation_When_CancellingReservation_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        var reservationId = listing.Reservations.Single().Id;
        listing.CancelReservation(reservationId, Build.Now);

        var act = () => listing.CancelReservation(reservationId, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("A Cancelled reservation cannot become Cancelled.");
    }

    [Fact]
    public void Given_ExpiredReservation_When_CancellingReservation_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);
        var reservationId = listing.Reservations.Single().Id;

        var act = () => listing.CancelReservation(reservationId, ReservationExpiresAt);

        act.Should().Throw<DomainException>().WithMessage("A Expired reservation cannot become Cancelled.");
    }

    [Fact]
    public void Given_ActiveReservation_When_ConfirmingSale_Then_ListingIsSoldAndReservationConfirmed()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now, sellerId);
        var reservation = listing.Reservations.Single();

        listing.ConfirmSale(sellerId, Build.Now + JustUnder48Hours);

        listing.Status.Should().Be(ListingStatus.Sold);
        listing.Version.Should().Be(4);
        reservation.Status.Should().Be(ReservationStatus.Confirmed);
    }

    [Fact]
    public void Given_OtherMemberThanSeller_When_ConfirmingSale_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var act = () => listing.ConfirmSale(TestIds.OtherMemberId, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Only the seller can confirm the sale.");
    }

    [Fact]
    public void Given_ActiveListing_When_ConfirmingSale_Then_ThrowsDomainException()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ActiveListing(sellerId);

        var act = () => listing.ConfirmSale(sellerId, Build.Now);

        act.Should().Throw<DomainException>()
            .WithMessage("Only a reserved listing can be sold (current status: Active).");
    }

    [Fact]
    public void Given_ExpiredReservation_When_ConfirmingSale_Then_ThrowsDomainException()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now, sellerId);

        var act = () => listing.ConfirmSale(sellerId, Build.Now + Reservation.Lifetime);

        act.Should().Throw<DomainException>()
            .WithMessage("Only a reserved listing can be sold (current status: Active).");
    }

    [Fact]
    public void Given_DraftListing_When_EnsuringCanBeDeleted_Then_DoesNotThrow()
    {
        var listing = Build.DraftListing();

        var act = () => listing.EnsureCanBeDeleted();

        act.Should().NotThrow();
    }

    [Fact]
    public void Given_ActiveListing_When_EnsuringCanBeDeleted_Then_DoesNotThrow()
    {
        var listing = Build.ActiveListing();

        var act = () => listing.EnsureCanBeDeleted();

        act.Should().NotThrow();
    }

    [Fact]
    public void Given_ReservedListing_When_EnsuringCanBeDeleted_Then_ThrowsDomainException()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var act = () => listing.EnsureCanBeDeleted();

        act.Should().Throw<DomainException>().WithMessage("A Reserved listing cannot be deleted.");
    }

    [Fact]
    public void Given_SoldListing_When_EnsuringCanBeDeleted_Then_ThrowsDomainException()
    {
        var listing = Build.SoldListing();

        var act = () => listing.EnsureCanBeDeleted();

        act.Should().Throw<DomainException>().WithMessage("A Sold listing cannot be deleted.");
    }
}
