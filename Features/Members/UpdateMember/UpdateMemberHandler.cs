using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.UpdateMember;

public sealed class UpdateMemberHandler(IMemberRepository members)
    : ICommandHandler<UpdateMemberCommand, UpdateMemberResponse>
{
    public async Task<Result<UpdateMemberResponse>> HandleAsync(
        UpdateMemberCommand command,
        CancellationToken cancellationToken)
    {
        var member = await members.GetByIdAsync(command.Id, cancellationToken);
        if (member is null)
            return Error.NotFound($"Member {command.Id} was not found.");

        try
        {
            var email = Email.Create(command.Email);
            var owner = await members.GetByEmailAsync(email, cancellationToken);
            if (owner is not null && owner.Id != member.Id)
                return Error.Conflict($"A member with email {email} already exists.");

            member.Update(command.DisplayName, email);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (!await members.UpdateAsync(member, cancellationToken))
            return Error.NotFound($"Member {command.Id} was not found.");

        return UpdateMemberResponse.From(member);
    }
}
