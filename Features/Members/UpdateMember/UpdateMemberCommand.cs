namespace CampusMarket.Features.Members.UpdateMember;

public sealed record UpdateMemberCommand(Guid Id, string? DisplayName, string? Email);
