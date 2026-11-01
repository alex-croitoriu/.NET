using System;
using CampusMarket.Domain.Reservations;

namespace CampusMarket.Features.Members.GetMyReservations;

public sealed record MyReservationItem(
    Guid ReservationId,
    Guid ListingId,
    string ListingTitle,
    ReservationStatus Status,
    DateTimeOffset ExpiresAt);