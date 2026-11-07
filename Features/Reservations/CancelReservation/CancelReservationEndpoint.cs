using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace CampusMarket.Features.Reservations.CancelReservation;

public static class CancelReservationEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapDelete("/{id}", Handle);

    private static async Task<Results<NoContent, BadRequest<ProblemDetails>, ProblemHttpResult, NotFound<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<CancelReservationCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CancelReservationCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            ErrorType.Forbidden => ApiProblems.Forbidden(result.Error.Message),
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"CancelReservation cannot return {result.Error.Type}.")
        };
    }
}