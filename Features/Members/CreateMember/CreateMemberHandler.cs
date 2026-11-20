using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.CreateMember;

public sealed class CreateMemberHandler(
    IMemberRepository members,
    IPasswordHasher passwords,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : ICommandHandler<CreateMemberCommand, CreateMemberResponse>
{
    public async Task<Result<CreateMemberResponse>> HandleAsync(
        CreateMemberCommand command,
        CancellationToken cancellationToken)
    {
        var email = Email.Create(command.Email);
        if (email.IsFailure)
            return email.Error;

        if (await members.GetByEmailAsync(email.Value, cancellationToken) is not null)
            return MemberErrors.EmailAlreadyUsed(email.Value);

        var password = Password.Create(command.Password);
        if (password.IsFailure)
            return password.Error;

        var member = Member.Create(
            command.DisplayName, email.Value, passwords.Hash(password.Value), clock.GetUtcNow());
        if (member.IsFailure)
            return member.Error;

        members.Add(member.Value);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintException)
        {
            // Another request registered the same email between the check above and this save.
            return MemberErrors.EmailAlreadyUsed(email.Value);
        }

        return CreateMemberResponse.From(member.Value);
    }
}
