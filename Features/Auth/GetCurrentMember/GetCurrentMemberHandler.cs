using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Auth.GetCurrentMember;

public sealed class GetCurrentMemberHandler(IMemberRepository members)
    : IQueryHandler<GetCurrentMemberQuery, GetCurrentMemberResponse>
{
    public async Task<Result<GetCurrentMemberResponse>> HandleAsync(
        GetCurrentMemberQuery query,
        CancellationToken cancellationToken)
    {
        var member = await members.GetByIdReadOnlyAsync(query.MemberId, cancellationToken);
        if (member is null)
            return Error.NotFound($"Member {query.MemberId} was not found.");

        return GetCurrentMemberResponse.From(member);
    }
}
