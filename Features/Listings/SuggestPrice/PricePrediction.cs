namespace CampusMarket.Features.Listings.SuggestPrice;

// The predicted price in RON, before rounding and before the handler caps it at the list price.
public sealed record PricePrediction(decimal Price);
