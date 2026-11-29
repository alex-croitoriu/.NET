using System.ComponentModel;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.GetMembers;

public static class GetMembersEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle)
        .WithSummary("List members")
        .WithDescription("Pages through members, optionally filtered by display name.")
        .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<Results<Ok<GetMembersResponse>, ProblemHttpResult>> Handle(
        IQueryHandler<GetMembersQuery, GetMembersResponse> handler,
        [Description("Case-insensitive part of the display name.")] string? search,
        [Description("1-based page number.")] int page = 1,
        [Description("Items per page, 1 to 100.")] int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(new GetMembersQuery(search, page, pageSize), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
