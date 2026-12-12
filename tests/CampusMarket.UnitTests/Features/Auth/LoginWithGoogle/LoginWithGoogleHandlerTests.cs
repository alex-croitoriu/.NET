using CampusMarket.Domain.Common;
using CampusMarket.Features.Auth;
using CampusMarket.Features.Auth.LoginWithGoogle;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Auth.LoginWithGoogle;

public sealed class LoginWithGoogleHandlerTests
{
    private const string IdToken = "google-id-token";
    private static readonly DateTimeOffset TokenExpiresAt = new(2026, 1, 15, 11, 0, 0, TimeSpan.Zero);
    private static readonly GoogleIdentity Ana = new(Build.GoogleSubject, "Ana@Campus.ro", EmailVerified: true, "Ana Pop");

    private readonly FakeGoogleIdTokenValidator _google = new();
    private readonly FakeMemberRepository _members = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeClock _clock = new(Build.Now);
    private readonly LoginWithGoogleHandler _handler;

    public LoginWithGoogleHandlerTests() =>
        _handler = new LoginWithGoogleHandler(_google, _members, new FakeAccessTokenIssuer(TokenExpiresAt), _unitOfWork, _clock);

    [Fact]
    public async Task Given_NewGoogleAccount_When_LoggingIn_Then_ReturnsTokenForNewMember()
    {
        _google.Accept(IdToken, Ana);

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        var stored = _members.Stored.Should().ContainSingle().Subject;
        result.Value.Should().Be(new LoginWithGoogleResponse($"token-for:{stored.Id}", TokenExpiresAt, IsNewMember: true));
    }

    [Fact]
    public async Task Given_NewGoogleAccount_When_LoggingIn_Then_MemberIsStoredWithGoogleSubjectAndNoPassword()
    {
        _google.Accept(IdToken, Ana);

        await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        var stored = _members.Stored.Should().ContainSingle().Subject;
        stored.DisplayName.Should().Be("Ana Pop");
        stored.Email.Value.Should().Be("ana@campus.ro");
        stored.GoogleSubject.Should().Be(Build.GoogleSubject);
        stored.PasswordHash.Should().BeNull();
        stored.CreatedAt.Should().Be(Build.Now);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_MemberLinkedToGoogleAccount_When_LoggingIn_Then_ReturnsTokenForThatMemberAndStoresNothing()
    {
        _members.Seed(Build.NewGoogleMember());
        _google.Accept(IdToken, Ana);

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Value.Should().Be(new LoginWithGoogleResponse($"token-for:{TestIds.MemberId}", TokenExpiresAt, IsNewMember: false));
        _members.WriteCount.Should().Be(0);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_LinkedMemberWhoseGoogleEmailChanged_When_LoggingIn_Then_SignsInBySubject()
    {
        _members.Seed(Build.NewGoogleMember());
        _google.Accept(IdToken, Ana with { Email = "ana.pop@gmail.com" });

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Value.AccessToken.Should().Be($"token-for:{TestIds.MemberId}");
    }

    [Fact]
    public async Task Given_EmailRegisteredWithPassword_When_LoggingIn_Then_ReturnsConflictAndLinksNothing()
    {
        var existing = Build.NewMember();
        _members.Seed(existing);
        _google.Accept(IdToken, Ana);

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A member with email ana@campus.ro already exists. Log in with your email and password.");
        _members.Stored.Should().ContainSingle().Which.Should().BeSameAs(existing);
        existing.GoogleSubject.Should().BeNull();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_GoogleAccountWithoutName_When_LoggingIn_Then_DisplayNameIsEmailLocalPart(string? name)
    {
        _google.Accept(IdToken, Ana with { Name = name });

        await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        _members.Stored.Should().ContainSingle().Which.DisplayName.Should().Be("ana");
    }

    [Fact]
    public async Task Given_NameLongerThan80Characters_When_LoggingIn_Then_DisplayNameIsCutTo80()
    {
        _google.Accept(IdToken, Ana with { Name = new string('a', 81) });

        await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        _members.Stored.Should().ContainSingle().Which.DisplayName.Should().Be(new string('a', 80));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_BlankIdToken_When_LoggingIn_Then_ReturnsValidation(string? idToken)
    {
        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(idToken), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("IdToken is required.");
    }

    [Fact]
    public async Task Given_GoogleSignInNotConfigured_When_LoggingIn_Then_ReturnsUnavailable()
    {
        _google.IsConfigured = false;

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Unavailable);
        result.Error.Message.Should().Be("Google sign-in is not configured.");
    }

    [Fact]
    public async Task Given_InvalidIdToken_When_LoggingIn_Then_ReturnsUnauthorizedAndStoresNothing()
    {
        var result = await _handler.HandleAsync(new LoginWithGoogleCommand("made-up-token"), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be("Invalid Google ID token.");
        _members.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_UnverifiedGoogleEmail_When_LoggingIn_Then_ReturnsUnauthorizedAndStoresNothing()
    {
        _google.Accept(IdToken, Ana with { EmailVerified = false });

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be("The email address of this Google account is not verified.");
        _members.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_GoogleEmailRejectedByCampusMarket_When_LoggingIn_Then_ReturnsValidation()
    {
        _google.Accept(IdToken, Ana with { Email = "not-an-email" });

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is not a valid address.");
    }

    [Fact]
    public async Task Given_GoogleSubjectLongerThan255Characters_When_LoggingIn_Then_ReturnsValidation()
    {
        _google.Accept(IdToken, Ana with { Subject = new string('1', 256) });

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("GoogleSubject must be at most 255 characters.");
    }

    [Fact]
    public async Task Given_ConcurrentSignUp_When_LoggingIn_Then_ReturnsConflict()
    {
        _google.Accept(IdToken, Ana);
        _unitOfWork.Conflict = new UniqueConstraintException("A row with the same unique value already exists.");

        var result = await _handler.HandleAsync(new LoginWithGoogleCommand(IdToken), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Another sign-up with this Google account or email happened at the same time. Try again.");
    }
}
