namespace CampusMarket.Features.Members.GetMembers;

public sealed record GetMembersResponse(IReadOnlyList<MemberSummary> Items, int Page, int PageSize, int TotalCount);