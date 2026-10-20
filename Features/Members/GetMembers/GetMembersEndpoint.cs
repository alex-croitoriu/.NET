using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.GetMembers;

public static class GetMembersEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle);

    private static async Task<Results<Ok<GetMembersResponse>, BadRequest<ProblemDetails>>> Handle(
        IMemberRepository members,
        CancellationToken cancellationToken,
        string? search,
        int page = 1,
        int pageSize = Paging.DefaultPageSize)
    {
        if (Paging.Validate(page, pageSize) is { } error)
            return ApiProblems.Invalid(error);

        var all = await members.GetAllAsync(cancellationToken);

        var filtered = all
            .Where(m => string.IsNullOrWhiteSpace(search)
                        || m.DisplayName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .ToList();

        var items = filtered
            .Skip(Paging.Skip(page, pageSize))
            .Take(pageSize)
            .Select(MemberSummary.From)
            .ToList();

        return TypedResults.Ok(new GetMembersResponse(items, page, pageSize, filtered.Count));
    }
}