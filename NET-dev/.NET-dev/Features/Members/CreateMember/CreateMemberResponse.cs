using CampusMarket.Domain.Members;

namespace CampusMarket.Features.Members.CreateMember;

public sealed record CreateMemberResponse(Guid Id, string DisplayName, string Email, DateTimeOffset CreatedAt)
{
    public static CreateMemberResponse From(Member m) => new(m.Id, m.DisplayName, m.Email.Value, m.CreatedAt);
}