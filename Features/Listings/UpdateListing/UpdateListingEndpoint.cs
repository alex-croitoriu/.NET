using System.Diagnostics;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.UpdateListing;

public static class UpdateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id}", Handle);

    private static async Task<Results<Ok<UpdateListingResponse>, BadRequest<ProblemDetails>, NotFound<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        Guid id,
        UpdateListingRequest request,
        ICommandHandler<UpdateListingCommand, UpdateListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new UpdateListingCommand(
            id, request.Title, request.Description,
            request.Category, request.Condition, request.Price, request.Currency), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"UpdateListing cannot return {result.Error.Type}.")
        };
    }
}
