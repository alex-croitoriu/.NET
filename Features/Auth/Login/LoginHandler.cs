using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Auth.Login;

public sealed class LoginHandler(
    IMemberRepository members,
    IPasswordHasher passwords,
    IAccessTokenIssuer tokens)
    : ICommandHandler<LoginCommand, LoginResponse>
{
    public async Task<Result<LoginResponse>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var email = Email.Create(command.Email);
        if (email.IsFailure)
            return email.Error;

        var member = await members.GetByEmailAsync(email.Value, cancellationToken);

        if (member?.PasswordHash is null || command.Password is null || !passwords.Verify(member.PasswordHash, command.Password))
            return Error.Unauthorized("Invalid email or password.");

        return LoginResponse.From(tokens.Issue(member));
    }
}
