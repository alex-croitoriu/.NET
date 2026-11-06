using System.Diagnostics;
using CampusMarket.Features.Common;
using CampusMarket.Features.Members.GetMemberById;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Auth.GetCurrentMember;

public static class GetCurrentMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/me", Handle).RequireAuthorization();

    private static async Task<Results<Ok<GetMemberByIdResponse>, NotFound<ProblemDetails>>> Handle(
        ICurrentUser currentUser,
        IQueryHandler<GetMemberByIdQuery, GetMemberByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMemberByIdQuery(currentUser.MemberId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            _ => throw new UnreachableException($"GetCurrentMember cannot return {result.Error.Type}.")
        };
    }
}
