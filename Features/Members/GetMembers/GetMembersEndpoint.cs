using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.GetMembers;

public static class GetMembersEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle);

    private static async Task<Results<Ok<GetMembersResponse>, ProblemHttpResult>> Handle(
        IQueryHandler<GetMembersQuery, GetMembersResponse> handler,
        string? search,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(new GetMembersQuery(search, page, pageSize), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
