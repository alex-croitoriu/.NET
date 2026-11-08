namespace CampusMarket.Features.Members.DeleteMember;

public sealed record DeleteMemberCommand(Guid Id, Guid CallerId);
