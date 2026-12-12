using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Auth.LoginWithGoogle;

public sealed class LoginWithGoogleHandler(
    IGoogleIdTokenValidator google,
    IMemberRepository members,
    IAccessTokenIssuer tokens,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : ICommandHandler<LoginWithGoogleCommand, LoginWithGoogleResponse>
{
    public async Task<Result<LoginWithGoogleResponse>> HandleAsync(
        LoginWithGoogleCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.IdToken))
            return Error.Validation("IdToken is required.");

        if (!google.IsConfigured)
            return Error.Unavailable("Google sign-in is not configured.");

        var identity = await google.ValidateAsync(command.IdToken, cancellationToken);
        if (identity is null)
            return Error.Unauthorized("Invalid Google ID token.");

        if (!identity.EmailVerified)
            return Error.Unauthorized("The email address of this Google account is not verified.");

        var linked = await members.GetByGoogleSubjectAsync(identity.Subject, cancellationToken);
        if (linked is not null)
            return LoginWithGoogleResponse.From(tokens.Issue(linked), isNewMember: false);

        var email = Email.Create(identity.Email);
        if (email.IsFailure)
            return email.Error;

        if (await members.GetByEmailAsync(email.Value, cancellationToken) is not null)
            return MemberErrors.EmailUsedByAnotherSignIn(email.Value);

        var member = Member.CreateWithGoogle(
            DisplayNameFor(identity, email.Value), email.Value, identity.Subject, clock.GetUtcNow());
        if (member.IsFailure)
            return member.Error;

        members.Add(member.Value);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintException)
        {
            // Another request signed up the same Google account or email between the checks above and this save.
            return Error.Conflict("Another sign-up with this Google account or email happened at the same time. Try again.");
        }

        return LoginWithGoogleResponse.From(tokens.Issue(member.Value), isNewMember: true);
    }

    // Google's `name` claim, or the part of the email before @ for an account without a name, cut to the domain's limit.
    private static string DisplayNameFor(GoogleIdentity identity, Email email)
    {
        var name = string.IsNullOrWhiteSpace(identity.Name)
            ? email.Value[..email.Value.IndexOf('@')]
            : identity.Name.Trim();

        return name.Length <= Member.MaxDisplayNameLength ? name : name[..Member.MaxDisplayNameLength];
    }
}
