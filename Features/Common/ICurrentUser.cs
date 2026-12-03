namespace CampusMarket.Features.Common;

public interface ICurrentUser
{
    // The signed-in member. Only for endpoints that require authorization: throws when nobody is signed in.
    Guid MemberId { get; }

    // The signed-in member, or null for an anonymous request. For anonymous endpoints whose answer
    // depends on who is asking (a seller sees their own draft). A token sent to an anonymous endpoint
    // is still validated; an invalid or expired one counts as anonymous.
    Guid? SignedInMemberId { get; }
}
