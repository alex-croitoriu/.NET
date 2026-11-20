using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.GetMembers;

public sealed class GetMembersHandler(IMemberRepository members)
    : IQueryHandler<GetMembersQuery, GetMembersResponse>
{
    public async Task<Result<GetMembersResponse>> HandleAsync(
        GetMembersQuery query,
        CancellationToken cancellationToken)
    {
        if (Paging.Validate(query.Page, query.PageSize) is { } error)
            return Error.Validation(error);

        var all = await members.GetAllAsync(cancellationToken);

        var filtered = all
            .Where(m => string.IsNullOrWhiteSpace(query.Search)
                        || m.DisplayName.Contains(query.Search.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .ToList();

        var items = filtered
            .Skip(Paging.Skip(query.Page, query.PageSize))
            .Take(query.PageSize)
            .Select(MemberSummary.From)
            .ToList();

        return new GetMembersResponse(items, query.Page, query.PageSize, filtered.Count);
    }
}
