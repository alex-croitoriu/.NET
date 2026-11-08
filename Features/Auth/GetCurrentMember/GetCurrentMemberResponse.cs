using CampusMarket.Domain.Members;

namespace CampusMarket.Features.Auth.GetCurrentMember;

public sealed record GetCurrentMemberResponse(Guid Id, string DisplayName, string Email, DateTimeOffset CreatedAt)
{
    public static GetCurrentMemberResponse From(Member m) => new(m.Id, m.DisplayName, m.Email.Value, m.CreatedAt);
}
