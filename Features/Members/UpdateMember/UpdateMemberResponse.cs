using CampusMarket.Domain.Members;

namespace CampusMarket.Features.Members.UpdateMember;

public sealed record UpdateMemberResponse(Guid Id, string DisplayName, string Email, DateTimeOffset CreatedAt)
{
    public static UpdateMemberResponse From(Member m) => new(m.Id, m.DisplayName, m.Email.Value, m.CreatedAt);
}