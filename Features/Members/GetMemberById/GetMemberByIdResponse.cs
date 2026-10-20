using CampusMarket.Domain.Members;

namespace CampusMarket.Features.Members.GetMemberById;

public sealed record GetMemberByIdResponse(Guid Id, string DisplayName, string Email, DateTimeOffset CreatedAt)
{
    public static GetMemberByIdResponse From(Member m) => new(m.Id, m.DisplayName, m.Email.Value, m.CreatedAt);
}