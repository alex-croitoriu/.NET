using CampusMarket.Domain.Common;
using CampusMarket.Features.Members.CreateMember;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Members.CreateMember;

public sealed class CreateMemberHandlerTests
{
    private readonly FakeMemberRepository _members = new();
    private readonly FakeClock _clock = new(Build.Now);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CreateMemberHandler _handler;

    public CreateMemberHandlerTests() => _handler = new CreateMemberHandler(_members, new FakePasswordHasher(), _unitOfWork, _clock);

    [Fact]
    public async Task Given_ValidData_When_CreatingMember_Then_ReturnsCreatedMember()
    {
        var command = new CreateMemberCommand("  Ana Pop ", " Ana@Campus.ro ", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new
        {
            DisplayName = "Ana Pop",
            Email = "ana@campus.ro",
            CreatedAt = Build.Now
        });
        result.Value.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_ValidData_When_CreatingMember_Then_MemberIsStoredWithReturnedId()
    {
        var command = new CreateMemberCommand("Ana Pop", "ana@campus.ro", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        var stored = _members.Stored.Should().ContainSingle().Subject;
        stored.Id.Should().Be(result.Value.Id);
        stored.DisplayName.Should().Be("Ana Pop");
        stored.Email.Value.Should().Be("ana@campus.ro");
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ClockAdvancedOneHour_When_CreatingMember_Then_CreatedAtIsClockTime()
    {
        _clock.Advance(TimeSpan.FromHours(1));

        var result = await _handler.HandleAsync(new CreateMemberCommand("Ana Pop", "ana@campus.ro", "campus-pass-123"),
            CancellationToken.None);

        result.Value.CreatedAt.Should().Be(new DateTimeOffset(2026, 1, 15, 11, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Given_InvalidEmail_When_CreatingMember_Then_ReturnsValidationAndStoresNothing()
    {
        var command = new CreateMemberCommand("Ana Pop", "not-an-email", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is not a valid address.");
        _members.Stored.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_BlankDisplayName_When_CreatingMember_Then_ReturnsValidationAndStoresNothing(string? displayName)
    {
        var command = new CreateMemberCommand(displayName, "ana@campus.ro", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("DisplayName is required.");
        _members.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ValidPassword_When_CreatingMember_Then_StoredMemberHasHashedPassword()
    {
        var command = new CreateMemberCommand("Ana Pop", "ana@campus.ro", "campus-pass-123");

        await _handler.HandleAsync(command, CancellationToken.None);

        _members.Stored.Should().ContainSingle().Which.PasswordHash.Should().Be("hashed:campus-pass-123");
    }

    [Fact]
    public async Task Given_ShortPassword_When_CreatingMember_Then_ReturnsValidationAndStoresNothing()
    {
        var command = new CreateMemberCommand("Ana Pop", "ana@campus.ro", "short");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Password must be at least 8 characters.");
        _members.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_EmailAlreadyUsed_When_CreatingMember_Then_ReturnsConflictAndStoresNothingNew()
    {
        var existing = Build.NewMember();
        _members.Seed(existing);
        var command = new CreateMemberCommand("Other Person", " ANA@campus.ro ", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A member with email ana@campus.ro already exists.");
        _members.Stored.Should().ContainSingle().Which.Should().BeSameAs(existing);
    }

    [Fact]
    public async Task Given_EmailRegisteredByConcurrentSignUp_When_CreatingMember_Then_ReturnsConflict()
    {
        _unitOfWork.Conflict = new UniqueConstraintException("A row with the same unique value already exists.");
        var command = new CreateMemberCommand("Ana Pop", "ana@campus.ro", "campus-pass-123");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A member with email ana@campus.ro already exists.");
    }
}
