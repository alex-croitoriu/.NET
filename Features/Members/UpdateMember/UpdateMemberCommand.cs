namespace CampusMarket.Features.Members.UpdateMember;

public sealed record UpdateMemberCommand(Guid Id, Guid CallerId, string? DisplayName, string? Email);
