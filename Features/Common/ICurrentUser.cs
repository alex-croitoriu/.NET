namespace CampusMarket.Features.Common;

public interface ICurrentUser
{
    Guid MemberId { get; }
}
