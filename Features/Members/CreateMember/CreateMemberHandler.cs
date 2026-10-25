using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.CreateMember;

public sealed class CreateMemberHandler(IMemberRepository members, TimeProvider clock)
    : ICommandHandler<CreateMemberCommand, CreateMemberResponse>
{
    public async Task<Result<CreateMemberResponse>> HandleAsync(
        CreateMemberCommand command,
        CancellationToken cancellationToken)
    {
        Member member;
        try
        {
            member = Member.Create(command.DisplayName, Email.Create(command.Email), clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (!await members.AddAsync(member, cancellationToken))
            return Error.Conflict($"A member with Id {member.Id} already exists.");

        return CreateMemberResponse.From(member);
    }
}
