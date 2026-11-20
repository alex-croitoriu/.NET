using CampusMarket.Domain.Common;
using CampusMarket.Features.Members.UpdateMember;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Members.UpdateMember;

public sealed class UpdateMemberHandlerTests
{
    private readonly FakeMemberRepository _members = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly UpdateMemberHandler _handler;

    public UpdateMemberHandlerTests() => _handler = new UpdateMemberHandler(_members, _unitOfWork);

    [Fact]
    public async Task Given_ExistingMember_When_Updating_Then_ReturnsUpdatedMember()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        var command = new UpdateMemberCommand(member.Id, member.Id, " Ana Ionescu ", "Ana.Ionescu@campus.ro");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new UpdateMemberResponse(member.Id, "Ana Ionescu", "ana.ionescu@campus.ro", Build.Now));
    }

    [Fact]
    public async Task Given_ExistingMember_When_Updating_Then_StoredMemberHasNewValues()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        var command = new UpdateMemberCommand(member.Id, member.Id, "Ana Ionescu", "ana.ionescu@campus.ro");

        await _handler.HandleAsync(command, CancellationToken.None);

        var stored = _members.Stored.Should().ContainSingle().Subject;
        stored.DisplayName.Should().Be("Ana Ionescu");
        stored.Email.Value.Should().Be("ana.ionescu@campus.ro");
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_InvalidEmail_When_Updating_Then_ReturnsValidationAndMemberIsUnchanged()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        var command = new UpdateMemberCommand(member.Id, member.Id, "Ana Ionescu", "ana@localhost");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is not a valid address.");
        _members.Stored.Single().DisplayName.Should().Be("Ana Pop");
        _members.Stored.Single().Email.Value.Should().Be("ana@campus.ro");
    }

    [Fact]
    public async Task Given_BlankDisplayName_When_Updating_Then_ReturnsValidationAndMemberIsUnchanged()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        var command = new UpdateMemberCommand(member.Id, member.Id, "  ", "ana.ionescu@campus.ro");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("DisplayName is required.");
        _members.Stored.Single().DisplayName.Should().Be("Ana Pop");
        _members.Stored.Single().Email.Value.Should().Be("ana@campus.ro");
    }

    [Fact]
    public async Task Given_AnotherMembersId_When_Updating_Then_ReturnsForbiddenAndNothingIsWritten()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        var command = new UpdateMemberCommand(member.Id, TestIds.OtherMemberId, "Ana Ionescu", "ana.ionescu@campus.ro");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("You can only update your own account.");
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_MissingMember_When_Updating_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new UpdateMemberCommand(id, id, "Ana Pop", "ana@campus.ro"),
            CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Member {id} was not found.");
    }

    [Fact]
    public async Task Given_EmailUsedByAnotherMember_When_Updating_Then_ReturnsConflictAndMemberIsUnchanged()
    {
        var member = Build.NewMember();
        var other = Build.NewMember("Ion Pop", "ion@campus.ro", id: TestIds.OtherMemberId);
        _members.Seed(member, other);
        var command = new UpdateMemberCommand(member.Id, member.Id, "Ana Ionescu", "ion@campus.ro");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A member with email ion@campus.ro already exists.");
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
    }

    [Fact]
    public async Task Given_MemberKeepsOwnEmail_When_Updating_Then_ReturnsUpdatedMember()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        var command = new UpdateMemberCommand(member.Id, member.Id, "Ana Ionescu", "ana@campus.ro");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new UpdateMemberResponse(member.Id, "Ana Ionescu", "ana@campus.ro", Build.Now));
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Updating_Then_ReturnsConflict()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        _unitOfWork.Conflict = new ConcurrencyConflictException(
            $"Member {member.Id} was changed by another request.");
        var command = new UpdateMemberCommand(member.Id, member.Id, "Ana Ionescu", "ana.ionescu@campus.ro");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Member {member.Id} was changed by another request.");
    }

    [Fact]
    public async Task Given_EmailTakenByConcurrentUpdate_When_Updating_Then_ReturnsConflict()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        _unitOfWork.Conflict = new UniqueConstraintException("A row with the same unique value already exists.");
        var command = new UpdateMemberCommand(member.Id, member.Id, "Ana Pop", "ion@campus.ro");

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A member with email ion@campus.ro already exists.");
    }
}
