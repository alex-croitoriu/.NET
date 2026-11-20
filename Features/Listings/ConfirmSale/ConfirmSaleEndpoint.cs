using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.ConfirmSale;

public static class ConfirmSaleEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id}/confirm-sale", Handle);

    private static async Task<Results<Ok<ConfirmSaleResponse>, ProblemHttpResult, NotFound<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<ConfirmSaleCommand, ConfirmSaleResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ConfirmSaleCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Forbidden => ApiProblems.Forbidden(result.Error.Message),
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"ConfirmSale cannot return {result.Error.Type}.")
        };
    }
}
