using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.UpdateMember;

public sealed class UpdateMemberHandler(IMemberRepository members, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateMemberCommand, UpdateMemberResponse>
{
    public async Task<Result<UpdateMemberResponse>> HandleAsync(
        UpdateMemberCommand command,
        CancellationToken cancellationToken)
    {
        if (command.CallerId != command.Id)
            return Error.Forbidden("You can only update your own account.");

        var member = await members.GetByIdAsync(command.Id, cancellationToken);
        if (member is null)
            return Error.NotFound($"Member {command.Id} was not found.");

        var email = Email.Create(command.Email);
        if (email.IsFailure)
            return email.Error;

        var owner = await members.GetByEmailAsync(email.Value, cancellationToken);
        if (owner is not null && owner.Id != member.Id)
            return Error.Conflict($"A member with email {email.Value} already exists.");

        var update = member.Update(command.DisplayName, email.Value);
        if (update.IsFailure)
            return update.Error;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return UpdateMemberResponse.From(member);
    }
}
