namespace CampusMarket.Features.Members.CreateMember;

public sealed record CreateMemberRequest(string? DisplayName, string? Email, string? Password);