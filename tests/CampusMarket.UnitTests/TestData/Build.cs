using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.TestData;

public static class Build
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    public const string GoogleSubject = "109876543210987654321";

    public static Member NewMember(string displayName = "Ana Pop", string email = "ana@campus.ro",
        DateTimeOffset? createdAt = null, Guid? id = null, string passwordHash = "password-hash") =>
        Member.Create(displayName, Email.Create(email).Value, passwordHash, createdAt ?? Now, id ?? TestIds.MemberId).Value;

    public static Member NewGoogleMember(string displayName = "Ana Pop", string email = "ana@campus.ro",
        string googleSubject = GoogleSubject, Guid? id = null) =>
        Member.CreateWithGoogle(displayName, Email.Create(email).Value, googleSubject, Now, id ?? TestIds.MemberId).Value;

    public static Listing DraftListing(
        Guid? sellerId = null,
        decimal price = 100m,
        ListingCategory category = ListingCategory.Textbook,
        DateTimeOffset? createdAt = null,
        Guid? id = null) =>
        Listing.Create(sellerId ?? TestIds.SellerId, "Calculus I", "Barely used", category,
            ItemCondition.Good, Money.Create(price).Value, createdAt ?? Now, id ?? TestIds.ListingId).Value;

    public static Listing ActiveListing(Guid? sellerId = null, Guid? id = null)
    {
        var listing = DraftListing(sellerId, id: id);
        listing.Publish();
        return listing;
    }

    public static Listing ReservedListing(Guid buyerId, DateTimeOffset? reservedAt = null, Guid? sellerId = null, Guid? id = null)
    {
        var listing = ActiveListing(sellerId, id);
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

    // A valid photo (JPEG, 1 KB) added by the listing's seller.
    public static ListingPhoto AddPhoto(Listing listing, string contentType = "image/jpeg", long sizeBytes = 1024) =>
        listing.AddPhoto(listing.SellerId, contentType, sizeBytes, Now).Value;
}
