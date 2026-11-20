using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.CreateListing;

public static class CreateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle);

    private static async Task<Results<Created<CreateListingResponse>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        CreateListingRequest request,
        ICurrentUser currentUser,
        ICommandHandler<CreateListingCommand, CreateListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateListingCommand(
            currentUser.MemberId, request.Title, request.Description,
            request.Category, request.Condition, request.Price, request.Currency), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Created($"/api/v1/listings/{result.Value.Id}", result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"CreateListing cannot return {result.Error.Type}.")
        };
    }
}