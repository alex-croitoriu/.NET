using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.SuggestPrice;

public sealed record SuggestPriceQuery(
    ListingCategory Category,
    ItemCondition Condition,
    int AgeInMonths,
    decimal ListPriceAmount,
    string? ListPriceCurrency);
