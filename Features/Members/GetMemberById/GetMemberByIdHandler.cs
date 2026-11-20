using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.GetMemberById;

public sealed class GetMemberByIdHandler(IMemberRepository members)
    : IQueryHandler<GetMemberByIdQuery, GetMemberByIdResponse>
{
    public async Task<Result<GetMemberByIdResponse>> HandleAsync(
        GetMemberByIdQuery query,
        CancellationToken cancellationToken)
    {
        var member = await members.GetByIdReadOnlyAsync(query.Id, cancellationToken);
        if (member is null)
            return Error.NotFound($"Member {query.Id} was not found.");

        return GetMemberByIdResponse.From(member);
    }
}
