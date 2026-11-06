using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.TestData;

public static class Build
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    public static Member NewMember(string displayName = "Ana Pop", string email = "ana@campus.ro",
        DateTimeOffset? createdAt = null, Guid? id = null) =>
        Member.Create(displayName, Email.Create(email), "password-hash", createdAt ?? Now, id ?? TestIds.MemberId);

    public static Listing DraftListing(
        Guid? sellerId = null,
        decimal price = 100m,
        ListingCategory category = ListingCategory.Textbook,
        DateTimeOffset? createdAt = null,
        Guid? id = null) =>
        Listing.Create(sellerId ?? TestIds.SellerId, "Calculus I", "Barely used", category,
            ItemCondition.Good, Money.Create(price), createdAt ?? Now, id ?? TestIds.ListingId);

    public static Listing ActiveListing(Guid? sellerId = null)
    {
        var listing = DraftListing(sellerId);
        listing.Publish();
        return listing;
    }

    public static Listing ReservedListing(Guid buyerId, DateTimeOffset? reservedAt = null, Guid? sellerId = null)
    {
        var listing = ActiveListing(sellerId);
        listing.Reserve(buyerId, 0, reservedAt ?? Now);
        return listing;
    }

    public static Listing SoldListing(Guid? sellerId = null)
    {
        var seller = sellerId ?? TestIds.SellerId;
        var listing = ReservedListing(TestIds.BuyerId, Now, seller);
        listing.ConfirmSale(seller, Now);
        return listing;
    }
}
