using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Auth.GetCurrentMember;

public static class GetCurrentMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/me", Handle).RequireAuthorization();

    private static async Task<Results<Ok<GetCurrentMemberResponse>, ProblemHttpResult>> Handle(
        ICurrentUser currentUser,
        IQueryHandler<GetCurrentMemberQuery, GetCurrentMemberResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCurrentMemberQuery(currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
