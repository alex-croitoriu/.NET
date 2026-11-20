using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.PublishListing;

public static class PublishListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id}/publish", Handle);

    private static async Task<Results<Ok<PublishListingResponse>, ProblemHttpResult, NotFound<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<PublishListingCommand, PublishListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new PublishListingCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Forbidden => ApiProblems.Forbidden(result.Error.Message),
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"PublishListing cannot return {result.Error.Type}.")
        };
    }
}
