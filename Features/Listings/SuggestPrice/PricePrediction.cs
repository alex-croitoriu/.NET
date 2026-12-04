namespace CampusMarket.Features.Listings.SuggestPrice;

// The raw model output in RON, before rounding and clamping (it can be negative).
public sealed record PricePrediction(decimal Price);
