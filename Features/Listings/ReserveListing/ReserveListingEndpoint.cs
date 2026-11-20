using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.ReserveListing;

public static class ReserveListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/reservations", Handle);

    private static async Task<Results<Created<ReserveListingResponse>, ProblemHttpResult>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<ReserveListingCommand, ReserveListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ReserveListingCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Created($"/api/v1/listings/{id}", result.Value);
    }
}
