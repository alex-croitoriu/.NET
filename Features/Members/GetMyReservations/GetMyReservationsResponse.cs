namespace CampusMarket.Features.Members.GetMyReservations;

public sealed record GetMyReservationsResponse(IReadOnlyList<MyReservationItem> Items);