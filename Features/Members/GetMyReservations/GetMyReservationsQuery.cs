namespace CampusMarket.Features.Members.GetMyReservations;

public sealed record GetMyReservationsQuery(Guid MemberId, Guid CallerId);