using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.CreateListing;

public static class CreateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle);

    private static async Task<Results<CreatedAtRoute<CreateListingResponse>, ProblemHttpResult>> Handle(
        CreateListingRequest request,
        ICurrentUser currentUser,
        ICommandHandler<CreateListingCommand, CreateListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateListingCommand(
            currentUser.MemberId, request.Title, request.Description,
            request.Category, request.Condition, request.Price, request.Currency,
            request.OriginalPrice, request.PurchasedOn), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.CreatedAtRoute(result.Value, "GetListingById", new { id = result.Value.Id });
    }
}