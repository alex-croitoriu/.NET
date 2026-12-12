using CampusMarket.Domain.Common;
using CampusMarket.Features.Auth.Login;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Auth.Login;

public sealed class LoginHandlerTests
{
    private static readonly DateTimeOffset TokenExpiresAt = new(2026, 1, 15, 11, 0, 0, TimeSpan.Zero);

    private readonly FakeMemberRepository _members = new();
    private readonly LoginHandler _handler;

    public LoginHandlerTests()
    {
        _members.Seed(Build.NewMember(passwordHash: "hashed:campus-pass-123"));
        _handler = new LoginHandler(_members, new FakePasswordHasher(), new FakeAccessTokenIssuer(TokenExpiresAt));
    }

    [Fact]
    public async Task Given_ValidCredentials_When_LoggingIn_Then_ReturnsTokenForMember()
    {
        var command = new LoginCommand("ana@campus.ro", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new LoginResponse($"token-for:{TestIds.MemberId}", TokenExpiresAt));
    }

    [Fact]
    public async Task Given_EmailWithSpacesAndUppercase_When_LoggingIn_Then_ReturnsToken()
    {
        var command = new LoginCommand(" ANA@Campus.ro ", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Value.AccessToken.Should().Be($"token-for:{TestIds.MemberId}");
    }

    [Fact]
    public async Task Given_InvalidEmail_When_LoggingIn_Then_ReturnsValidation()
    {
        var command = new LoginCommand("not-an-email", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is not a valid address.");
    }

    [Fact]
    public async Task Given_UnknownEmail_When_LoggingIn_Then_ReturnsUnauthorized()
    {
        var command = new LoginCommand("ion@campus.ro", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be("Invalid email or password.");
    }

    [Fact]
    public async Task Given_WrongPassword_When_LoggingIn_Then_ReturnsUnauthorized()
    {
        var command = new LoginCommand("ana@campus.ro", "wrong-password");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be("Invalid email or password.");
    }

    [Fact]
    public async Task Given_MemberWhoOnlySignsInWithGoogle_When_LoggingInWithPassword_Then_ReturnsUnauthorized()
    {
        _members.Seed(Build.NewGoogleMember(email: "ion@campus.ro", id: TestIds.OtherMemberId));
        var command = new LoginCommand("ion@campus.ro", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be("Invalid email or password.");
    }

    [Fact]
    public async Task Given_NullPassword_When_LoggingIn_Then_ReturnsUnauthorized()
    {
        var command = new LoginCommand("ana@campus.ro", null);

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be("Invalid email or password.");
    }
}
