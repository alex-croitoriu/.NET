using CampusMarket.Domain.Common;
using CampusMarket.Features.Members.DeleteMember;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Members.DeleteMember;

public sealed class DeleteMemberHandlerTests
{
    private readonly FakeMemberRepository _members = new();
    private readonly FakeListingRepository _listings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly DeleteMemberHandler _handler;

    public DeleteMemberHandlerTests() => _handler = new DeleteMemberHandler(_members, _listings, _unitOfWork);

    [Fact]
    public async Task Given_MemberWithoutListings_When_Deleting_Then_ReturnsSuccessAndMemberIsRemoved()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        _listings.Seed(Build.DraftListing());

        var result = await _handler.HandleAsync(new DeleteMemberCommand(member.Id, member.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _members.Stored.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_MemberWithListing_When_Deleting_Then_ReturnsConflictAndMemberIsKept()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        _listings.Seed(Build.DraftListing(member.Id));

        var result = await _handler.HandleAsync(new DeleteMemberCommand(member.Id, member.Id), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be(
            "A member who still has listings cannot be deleted. Delete their listings first.");
        _members.Stored.Should().ContainSingle().Which.Should().BeSameAs(member);
    }

    [Fact]
    public async Task Given_AnotherMembersId_When_Deleting_Then_ReturnsForbiddenAndNothingIsWritten()
    {
        var member = Build.NewMember();
        _members.Seed(member);

        var result = await _handler.HandleAsync(
            new DeleteMemberCommand(member.Id, TestIds.OtherMemberId), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("You can only delete your own account.");
        _members.Stored.Should().ContainSingle().Which.Should().BeSameAs(member);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_MissingMember_When_Deleting_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new DeleteMemberCommand(id, id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Member {id} was not found.");
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Deleting_Then_ReturnsConflict()
    {
        var member = Build.NewMember();
        _members.Seed(member);
        _unitOfWork.Conflict = new ConcurrencyConflictException(
            $"Member {member.Id} was changed by another request.");

        var result = await _handler.HandleAsync(new DeleteMemberCommand(member.Id, member.Id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Member {member.Id} was changed by another request.");
    }
}
