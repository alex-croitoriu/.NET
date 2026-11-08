using CampusMarket.Features.Auth.GetCurrentMember;
using CampusMarket.Features.Common;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Auth.GetCurrentMember;

public sealed class GetCurrentMemberHandlerTests
{
    private readonly FakeMemberRepository _members = new();
    private readonly GetCurrentMemberHandler _handler;

    public GetCurrentMemberHandlerTests() => _handler = new GetCurrentMemberHandler(_members);

    [Fact]
    public async Task Given_ExistingMember_When_GettingCurrentMember_Then_ReturnsOwnProfile()
    {
        var member = Build.NewMember();
        _members.Seed(member);

        var result = await _handler.HandleAsync(new GetCurrentMemberQuery(member.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new GetCurrentMemberResponse(member.Id, "Ana Pop", "ana@campus.ro", Build.Now));
    }

    [Fact]
    public async Task Given_MemberNoLongerExists_When_GettingCurrentMember_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new GetCurrentMemberQuery(id), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Member {id} was not found.");
    }

    [Fact]
    public async Task Given_ExistingMember_When_GettingCurrentMember_Then_NothingIsWritten()
    {
        var member = Build.NewMember();
        _members.Seed(member);

        await _handler.HandleAsync(new GetCurrentMemberQuery(member.Id), CancellationToken.None);

        _members.WriteCount.Should().Be(0);
    }
}
