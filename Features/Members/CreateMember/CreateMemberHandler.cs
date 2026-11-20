using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.CreateMember;

public sealed class CreateMemberHandler(IMemberRepository members, IPasswordHasher passwords, TimeProvider clock)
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
            return Error.Conflict($"A member with email {email.Value} already exists.");

        var password = Password.Create(command.Password);
        if (password.IsFailure)
            return password.Error;

        var member = Member.Create(
            command.DisplayName, email.Value, passwords.Hash(password.Value), clock.GetUtcNow());
        if (member.IsFailure)
            return member.Error;

        if (!await members.AddAsync(member.Value, cancellationToken))
            return Error.Conflict($"A member with Id {member.Value.Id} already exists.");

        return CreateMemberResponse.From(member.Value);
    }
}
