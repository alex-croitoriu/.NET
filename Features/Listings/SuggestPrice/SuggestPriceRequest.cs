using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.SuggestPrice;
public sealed record SuggestPriceRequest(
    ListingCategory Category,
    ItemCondition Condition,
    int AgeInMonths,
    ListPriceRequest? ListPrice);
