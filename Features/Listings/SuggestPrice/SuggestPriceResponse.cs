namespace CampusMarket.Features.Listings.SuggestPrice;

public sealed record SuggestPriceResponse(
    decimal SuggestedPrice,
    decimal MinPrice,
    decimal MaxPrice,
    string Currency,
    SuggestionBasis Basis,
    string? Warning,
    string ModelDataSource,
    DateTimeOffset ModelTrainedAt,
    string Note);
