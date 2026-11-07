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

namespace CampusMarket.Features.Members.UpdateMember;

public static class UpdateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id}", Handle);

    private static async Task<Results<Ok<UpdateMemberResponse>, BadRequest<ProblemDetails>, ProblemHttpResult, NotFound<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        Guid id,
        UpdateMemberRequest request,
        ICurrentUser currentUser,
        ICommandHandler<UpdateMemberCommand, UpdateMemberResponse> handler,
        CancellationToken cancellationToken)
    {
        if (id != currentUser.MemberId)
            return ApiProblems.Forbidden("You can only update your own account.");
        var result = await handler.HandleAsync(
            new UpdateMemberCommand(id, request.DisplayName, request.Email), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"UpdateMember cannot return {result.Error.Type}.")
        };
    }
}
