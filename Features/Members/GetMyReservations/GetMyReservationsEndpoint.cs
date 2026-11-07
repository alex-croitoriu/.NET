using System.Diagnostics;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.GetMyReservations;

public static class GetMyReservationsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{memberId}/reservations", Handle);

    private static async Task<Results<Ok<GetMyReservationsResponse>, ProblemHttpResult, NotFound<ProblemDetails>>> Handle(
        Guid memberId,
        ICurrentUser currentUser,
        IQueryHandler<GetMyReservationsQuery, GetMyReservationsResponse> handler,
        CancellationToken cancellationToken)
    {
        if (memberId != currentUser.MemberId)
            return ApiProblems.Forbidden("You can only view your own reservations.");

        var result = await handler.HandleAsync(
            new GetMyReservationsQuery(memberId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            _ => throw new UnreachableException($"GetMyReservations cannot return {result.Error.Type}.")
        };
    }
}