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
        Email email;
        try
        {
            email = Email.Create(command.Email);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (await members.GetByEmailAsync(email, cancellationToken) is not null)
            return Error.Conflict($"A member with email {email} already exists.");

        Member member;
        try
        {
            member = Member.Create(
                command.DisplayName, email, passwords.Hash(Password.Create(command.Password)), clock.GetUtcNow());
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
