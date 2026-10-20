using CampusMarket.Domain.Members;

namespace CampusMarket.Features.Members.GetMembers;

public sealed record MemberSummary(Guid Id, string DisplayName, string Email)
{
    public static MemberSummary From(Member m) => new(m.Id, m.DisplayName, m.Email.Value);
}