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
            ItemCondition.Good, Money.Create(100m).Value, Build.Now, id).Value;

        listing.Id.Should().Be(id);
        listing.SellerId.Should().Be(sellerId);
        listing.Title.Should().Be("Calculus I");
        listing.Description.Should().Be("Barely used");
        listing.Category.Should().Be(ListingCategory.Textbook);
        listing.Condition.Should().Be(ItemCondition.Good);
        listing.AskingPrice.Should().Be(Money.Create(100m).Value);
        listing.CreatedAt.Should().Be(Build.Now);
        listing.Status.Should().Be(ListingStatus.Draft);
        listing.Version.Should().Be(1);
        listing.Reservations.Should().BeEmpty();
    }

    [Fact]
    public void Given_NoId_When_Creating_Then_IdIsGenerated()
    {
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now).Value;

        listing.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void Given_NullDescription_When_Creating_Then_DescriptionIsEmpty()
    {
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", null, ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now).Value;

        listing.Description.Should().BeEmpty();
    }

    [Fact]
    public void Given_EmptyId_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now, Guid.Empty);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("id cannot be an empty GUID.");
    }

    [Fact]
    public void Given_EmptySellerId_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(Guid.Empty, "Calculus I", "desc", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("sellerId cannot be an empty GUID.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankTitle_When_Creating_Then_ReturnsValidation(string? title)
    {
        var result = Listing.Create(TestIds.SellerId, title, "desc", ListingCategory.Laptop,
            ItemCondition.New, Money.Create(10m).Value, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Title is required.");
    }

    [Fact]
    public void Given_TitleLongerThan120Characters_When_Creating_Then_ReturnsValidation()
    {
        var title = new string('t', 121);

        var result = Listing.Create(TestIds.SellerId, title, "desc", ListingCategory.Laptop,
            ItemCondition.New, Money.Create(10m).Value, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Title must be at most 120 characters.");
    }

    [Fact]
    public void Given_DescriptionLongerThan2000Characters_When_Creating_Then_ReturnsValidation()
    {
        var description = new string('d', 2001);

        var result = Listing.Create(TestIds.SellerId, "Calculus I", description, ListingCategory.Laptop,
            ItemCondition.New, Money.Create(10m).Value, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Description must be at most 2000 characters.");
    }

    [Fact]
    public void Given_UndefinedCategory_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "desc", (ListingCategory)99,
            ItemCondition.New, Money.Create(10m).Value, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Category has an invalid value.");
    }

    [Fact]
    public void Given_UndefinedCondition_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Laptop,
            (ItemCondition)99, Money.Create(10m).Value, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Condition has an invalid value.");
    }

    [Fact]
    public void Given_NullPrice_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Laptop,
            ItemCondition.New, null, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Price is required.");
    }

    [Fact]
    public void Given_ZeroPrice_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "desc", ListingCategory.Laptop,
            ItemCondition.New, Money.Create(0m).Value, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Price must be greater than zero.");
    }

    [Fact]
    public void Given_DraftListing_When_Updating_Then_FieldsChangeAndVersionIncrements()
    {
        var listing = Build.DraftListing();

        var result = listing.Update(" Linear Algebra ", "Some notes", ListingCategory.ProblemSet, ItemCondition.Worn,
            Money.Create(45.5m, "EUR").Value, null, null, Build.Now);

        result.IsSuccess.Should().BeTrue();
        listing.Title.Should().Be("Linear Algebra");
        listing.Description.Should().Be("Some notes");
        listing.Category.Should().Be(ListingCategory.ProblemSet);
        listing.Condition.Should().Be(ItemCondition.Worn);
        listing.AskingPrice.Should().Be(Money.Create(45.5m, "EUR").Value);
        listing.Status.Should().Be(ListingStatus.Draft);
        listing.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ActiveListing_When_Updating_Then_ListingStaysActiveAndVersionIncrements()
    {
        var listing = Build.ActiveListing();

        var result = listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good, Money.Create(80m).Value, null, null, Build.Now);

        result.IsSuccess.Should().BeTrue();
        listing.Title.Should().Be("Linear Algebra");
        listing.Status.Should().Be(ListingStatus.Active);
        listing.Version.Should().Be(3);
    }

    [Fact]
    public void Given_ReservationExpired_When_Updating_Then_ReservationIsReleasedAndListingIsUpdated()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);

        var result = listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(80m).Value, null, null, Build.Now + Reservation.Lifetime);

        result.IsSuccess.Should().BeTrue();
        listing.Title.Should().Be("Linear Algebra");
        listing.Status.Should().Be(ListingStatus.Active);
        listing.Reservations.Single().Status.Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public void Given_ReservedListing_When_Updating_Then_ReturnsValidation()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var result = listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(80m).Value, null, null, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("A Reserved listing cannot be edited.");
    }

    [Fact]
    public void Given_SoldListing_When_Updating_Then_ReturnsValidation()
    {
        var listing = Build.SoldListing();

        var result = listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(80m).Value, null, null, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("A Sold listing cannot be edited.");
    }

    [Fact]
    public void Given_DraftListing_When_UpdatingWithZeroPrice_Then_ReturnsValidationAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();

        var result = listing.Update("Linear Algebra", "Some notes", ListingCategory.Laptop, ItemCondition.New,
            Money.Create(0m).Value, null, null, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Price must be greater than zero.");
        listing.Title.Should().Be("Calculus I");
        listing.Description.Should().Be("Barely used");
        listing.Category.Should().Be(ListingCategory.Textbook);
        listing.Condition.Should().Be(ItemCondition.Good);
        listing.AskingPrice.Should().Be(Money.Create(100m).Value);
        listing.Version.Should().Be(1);
    }

    [Fact]
    public void Given_DraftListing_When_UpdatingWithBlankTitle_Then_ReturnsValidationAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();

        var result = listing.Update("  ", "Some notes", ListingCategory.Laptop, ItemCondition.New,
            Money.Create(50m).Value, null, null, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Title is required.");
        listing.Title.Should().Be("Calculus I");
        listing.Version.Should().Be(1);
    }

    [Fact]
    public void Given_DraftListing_When_Publishing_Then_StatusIsActiveAndVersionIncrements()
    {
        var listing = Build.DraftListing();

        var result = listing.Publish();

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Active);
        listing.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ActiveListing_When_Publishing_Then_ReturnsConflict()
    {
        var listing = Build.ActiveListing();

        var result = listing.Publish();

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only a draft listing can be published (current status: Active).");
    }

    [Fact]
    public void Given_ActiveListing_When_Reserving_Then_StatusIsReservedAndReservationExpiresIn48Hours()
    {
        var listing = Build.ActiveListing();

        var reservation = listing.Reserve(TestIds.BuyerId, 0, Build.Now).Value;

        listing.Status.Should().Be(ListingStatus.Reserved);
        listing.Version.Should().Be(3);
        listing.Reservations.Should().ContainSingle().Which.Should().BeSameAs(reservation);
        reservation.ExpiresAt.Should().Be(ReservationExpiresAt);
    }

    [Fact]
    public void Given_EmptyBuyerId_When_Reserving_Then_ReturnsValidation()
    {
        var listing = Build.ActiveListing();

        var result = listing.Reserve(Guid.Empty, 0, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("buyerId cannot be an empty GUID.");
    }

    [Fact]
    public void Given_SellerAsBuyer_When_Reserving_Then_ReturnsConflict()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ActiveListing(sellerId);

        var result = listing.Reserve(sellerId, 0, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Sellers cannot reserve their own listing.");
    }

    [Fact]
    public void Given_DraftListing_When_Reserving_Then_ReturnsConflict()
    {
        var listing = Build.DraftListing();

        var result = listing.Reserve(TestIds.BuyerId, 0, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only published listings can be reserved.");
    }

    [Fact]
    public void Given_ReservedListing_When_Reserving_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var result = listing.Reserve(TestIds.OtherBuyerId, 0, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("This listing is already reserved.");
    }

    [Fact]
    public void Given_SoldListing_When_Reserving_Then_ReturnsConflict()
    {
        var listing = Build.SoldListing();

        var result = listing.Reserve(TestIds.BuyerId, 0, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A sold listing cannot be reserved.");
    }

    [Fact]
    public void Given_BuyerWithTwoActiveReservations_When_Reserving_Then_ListingIsReserved()
    {
        var listing = Build.ActiveListing();

        var result = listing.Reserve(TestIds.BuyerId, 2, Build.Now);

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public void Given_BuyerWithThreeActiveReservations_When_Reserving_Then_ReturnsConflict()
    {
        var listing = Build.ActiveListing();

        var result = listing.Reserve(TestIds.BuyerId, 3, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A buyer can hold at most 3 active reservations.");
    }

    [Fact]
    public void Given_ReservationYoungerThan48Hours_When_AnotherBuyerReserves_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);

        var result = listing.Reserve(TestIds.OtherBuyerId, 0, Build.Now + JustUnder48Hours);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("This listing is already reserved.");
    }

    [Fact]
    public void Given_ReservationOlderThan48Hours_When_Reserving_Then_PreviousReservationIsExpired()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);
        var previous = listing.Reservations.Single();

        var result = listing.Reserve(TestIds.OtherBuyerId, 0, ReservationExpiresAt);

        result.IsSuccess.Should().BeTrue();
        previous.Status.Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public void Given_ReservationOlderThan48Hours_When_NewBuyerReserves_Then_ListingIsReservedByNewBuyer()
    {
        var newBuyerId = TestIds.OtherBuyerId;
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);

        var reservation = listing.Reserve(newBuyerId, 0, ReservationExpiresAt).Value;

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

        var result = listing.CancelReservation(reservation.Id, Build.Now + JustUnder48Hours);

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Active);
        listing.Version.Should().Be(4);
        reservation.Status.Should().Be(ReservationStatus.Cancelled);
    }

    [Fact]
    public void Given_UnknownReservationId_When_CancellingReservation_Then_ReturnsNotFound()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var result = listing.CancelReservation(TestIds.UnknownId, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be("Reservation not found on this listing.");
    }

    [Fact]
    public void Given_AlreadyCancelledReservation_When_CancellingReservation_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        var reservationId = listing.Reservations.Single().Id;
        listing.CancelReservation(reservationId, Build.Now);

        var result = listing.CancelReservation(reservationId, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Cancelled reservation cannot become Cancelled.");
    }

    [Fact]
    public void Given_ExpiredReservation_When_CancellingReservation_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);
        var reservationId = listing.Reservations.Single().Id;

        var result = listing.CancelReservation(reservationId, ReservationExpiresAt);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Expired reservation cannot become Cancelled.");
    }

    [Fact]
    public void Given_ActiveReservation_When_ConfirmingSale_Then_ListingIsSoldAndReservationConfirmed()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now, sellerId);
        var reservation = listing.Reservations.Single();

        var result = listing.ConfirmSale(sellerId, Build.Now + JustUnder48Hours);

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Sold);
        listing.Version.Should().Be(4);
        reservation.Status.Should().Be(ReservationStatus.Confirmed);
    }

    [Fact]
    public void Given_OtherMemberThanSeller_When_ConfirmingSale_Then_ReturnsForbidden()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var result = listing.ConfirmSale(TestIds.OtherMemberId, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("Only the seller can confirm the sale.");
    }

    [Fact]
    public void Given_ActiveListing_When_ConfirmingSale_Then_ReturnsConflict()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ActiveListing(sellerId);

        var result = listing.ConfirmSale(sellerId, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only a reserved listing can be sold (current status: Active).");
    }

    [Fact]
    public void Given_ExpiredReservation_When_ConfirmingSale_Then_ReturnsConflict()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now, sellerId);

        var result = listing.ConfirmSale(sellerId, Build.Now + Reservation.Lifetime);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only a reserved listing can be sold (current status: Active).");
    }

    [Fact]
    public void Given_DraftListing_When_CheckingCanBeDeleted_Then_Succeeds()
    {
        var listing = Build.DraftListing();

        var result = listing.CheckCanBeDeleted();

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_ActiveListing_When_CheckingCanBeDeleted_Then_Succeeds()
    {
        var listing = Build.ActiveListing();

        var result = listing.CheckCanBeDeleted();

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_ReservedListing_When_CheckingCanBeDeleted_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var result = listing.CheckCanBeDeleted();

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Reserved listing cannot be deleted.");
    }

    [Fact]
    public void Given_SoldListing_When_CheckingCanBeDeleted_Then_ReturnsConflict()
    {
        var listing = Build.SoldListing();

        var result = listing.CheckCanBeDeleted();

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Sold listing cannot be deleted.");
    }

    [Fact]
    public void Given_ReservedListing_When_ConfirmingSale_Then_SoldPriceAndSoldAtAreSet()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        var soldAt = Build.Now.AddHours(1);

        var result = listing.ConfirmSale(TestIds.SellerId, soldAt);

        result.IsSuccess.Should().BeTrue();
        listing.SoldPrice.Should().Be(listing.AskingPrice);
        listing.SoldAt.Should().Be(soldAt);
    }

    [Fact]
    public void Given_DraftListing_When_Created_Then_SoldDataIsEmpty()
    {
        var listing = Build.DraftListing();

        listing.OriginalPrice.Should().BeNull();
        listing.PurchasedOn.Should().BeNull();
        listing.SoldPrice.Should().BeNull();
        listing.SoldAt.Should().BeNull();
    }

    [Fact]
    public void Given_OriginalPriceAndPurchaseDate_When_Creating_Then_TheyAreStored()
    {
        var purchasedOn = new DateOnly(2025, 9, 1);

        var listing = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now,
            originalPrice: Money.Create(200m).Value, purchasedOn: purchasedOn).Value;

        listing.OriginalPrice.Should().Be(Money.Create(200m).Value);
        listing.PurchasedOn.Should().Be(purchasedOn);
    }

    [Fact]
    public void Given_PurchaseDateToday_When_Creating_Then_Succeeds()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now,
            purchasedOn: DateOnly.FromDateTime(Build.Now.UtcDateTime));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_ZeroOriginalPrice_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now, originalPrice: Money.Create(0m).Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ListingErrors.OriginalPriceNotPositive);
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_OriginalPriceInOtherCurrency_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now, originalPrice: Money.Create(50m, "EUR").Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ListingErrors.CurrencyMismatch);
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_PurchaseDateInFuture_When_Creating_Then_ReturnsValidation()
    {
        var result = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now,
            purchasedOn: DateOnly.FromDateTime(Build.Now.UtcDateTime).AddDays(1));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ListingErrors.PurchaseDateInFuture);
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_DraftListing_When_UpdatingWithOriginalPriceAndDate_Then_FieldsAreStored()
    {
        var listing = Build.DraftListing();
        var purchasedOn = new DateOnly(2025, 6, 1);

        var result = listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(80m).Value, Money.Create(160m).Value, purchasedOn, Build.Now);

        result.IsSuccess.Should().BeTrue();
        listing.OriginalPrice.Should().Be(Money.Create(160m).Value);
        listing.PurchasedOn.Should().Be(purchasedOn);
    }

    [Fact]
    public void Given_ListingWithPricingData_When_UpdateFails_Then_PricingDataIsUnchanged()
    {
        var purchasedOn = new DateOnly(2025, 6, 1);
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now,
            originalPrice: Money.Create(200m).Value, purchasedOn: purchasedOn).Value;

        var result = listing.Update("Linear Algebra", null, ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(80m).Value, Money.Create(0m).Value, new DateOnly(2025, 1, 1), Build.Now);

        result.IsFailure.Should().BeTrue();
        listing.OriginalPrice.Should().Be(Money.Create(200m).Value);
        listing.PurchasedOn.Should().Be(purchasedOn);
        listing.Title.Should().Be("Calculus I");
        listing.Version.Should().Be(1);
    }

    [Theory]
    [InlineData("2025-10-20", 2)]
    [InlineData("2025-10-15", 3)]
    [InlineData("2026-01-15", 0)]
    public void Given_PurchaseDate_When_ComputingAge_Then_ReturnsCompleteMonths(string purchasedOn, int expected)
    {
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", null, ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now,
            purchasedOn: DateOnly.Parse(purchasedOn)).Value;

        listing.AgeInMonthsAt(Build.Now).Should().Be(expected);
    }

    [Fact]
    public void Given_MomentBeforePurchase_When_ComputingAge_Then_ReturnsZero()
    {
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", null, ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now,
            purchasedOn: new DateOnly(2026, 1, 15)).Value;

        listing.AgeInMonthsAt(Build.Now.AddMonths(-2)).Should().Be(0);
    }

    [Fact]
    public void Given_NoPurchaseDate_When_ComputingAge_Then_ReturnsNull()
    {
        var listing = Build.DraftListing();

        listing.AgeInMonthsAt(Build.Now).Should().BeNull();
    }

    [Fact]
    public void Given_DraftListing_When_CheckingVisibility_Then_OnlyTheSellerSeesIt()
    {
        var listing = Build.DraftListing();

        listing.IsPublic.Should().BeFalse();
        listing.IsVisibleTo(TestIds.SellerId).Should().BeTrue();
        listing.IsVisibleTo(TestIds.OtherMemberId).Should().BeFalse();
        listing.IsVisibleTo(null).Should().BeFalse();
    }

    [Fact]
    public void Given_PublishedListings_When_CheckingVisibility_Then_EveryoneSeesThem()
    {
        var listings = new[] { Build.ActiveListing(), Build.ReservedListing(TestIds.BuyerId), Build.SoldListing() };

        listings.Should().OnlyContain(l => l.IsPublic && l.IsVisibleTo(null) && l.IsVisibleTo(TestIds.OtherMemberId));
    }
}
