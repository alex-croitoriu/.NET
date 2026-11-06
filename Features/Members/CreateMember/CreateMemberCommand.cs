namespace CampusMarket.Features.Members.CreateMember;

public sealed record CreateMemberCommand(string? DisplayName, string? Email, string? Password);
