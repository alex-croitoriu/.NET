using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Auth.GetCurrentMember;

public static class GetCurrentMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/me", Handle).RequireAuthorization();

    private static async Task<Results<Ok<GetCurrentMemberResponse>, NotFound<ProblemDetails>>> Handle(
        ICurrentUser currentUser,
        IQueryHandler<GetCurrentMemberQuery, GetCurrentMemberResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCurrentMemberQuery(currentUser.MemberId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            _ => throw new UnreachableException($"GetCurrentMember cannot return {result.Error.Type}.")
        };
    }
}
