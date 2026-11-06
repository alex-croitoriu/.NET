using CampusMarket.Features.Common;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CampusMarket.Infrastructure.Authentication;

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid MemberId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id)
            ? id
            : throw new InvalidOperationException("ICurrentUser was used on an endpoint that does not require authorization.");
}
