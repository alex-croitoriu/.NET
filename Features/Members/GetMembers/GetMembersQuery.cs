namespace CampusMarket.Features.Members.GetMembers;

public sealed record GetMembersQuery(string? Search, int Page, int PageSize);
