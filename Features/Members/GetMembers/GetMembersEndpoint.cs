using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.GetMembers;

public static class GetMembersEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle);

    private static async Task<Results<Ok<GetMembersResponse>, BadRequest<ProblemDetails>>> Handle(
        IQueryHandler<GetMembersQuery, GetMembersResponse> handler,
        string? search,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(new GetMembersQuery(search, page, pageSize), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            _ => throw new UnreachableException($"GetMembers cannot return {result.Error.Type}.")
        };
    }
}
