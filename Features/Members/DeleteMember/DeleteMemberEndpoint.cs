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

namespace CampusMarket.Features.Members.DeleteMember;

public static class DeleteMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapDelete("/{id}", Handle);

    private static async Task<Results<NoContent, ProblemHttpResult, NotFound<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<DeleteMemberCommand> handler,
        CancellationToken cancellationToken)
    {
        if (id != currentUser.MemberId)
            return ApiProblems.Forbidden("You can only delete your own account.");

        var result = await handler.HandleAsync(
            new DeleteMemberCommand(id), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"DeleteMember cannot return {result.Error.Type}.")
        };
    }
}
