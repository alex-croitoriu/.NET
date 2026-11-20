using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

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
        var result = await handler.HandleAsync(
            new DeleteMemberCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.Forbidden => ApiProblems.Forbidden(result.Error.Message),
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"DeleteMember cannot return {result.Error.Type}.")
        };
    }
}
