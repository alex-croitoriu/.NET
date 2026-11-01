using CampusMarket.Features.Common;
using CampusMarket.Features.Members.GetMemberById;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Members.GetMemberById;

public sealed class GetMemberByIdHandlerTests
{
    private readonly FakeMemberRepository _members = new();
    private readonly GetMemberByIdHandler _handler;

    public GetMemberByIdHandlerTests() => _handler = new GetMemberByIdHandler(_members);

    [Fact]
    public async Task Given_ExistingMember_When_GettingById_Then_ReturnsMember()
    {
        var member = Build.NewMember();
        _members.Seed(member);

        var result = await _handler.HandleAsync(new GetMemberByIdQuery(member.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new GetMemberByIdResponse(member.Id, "Ana Pop", "ana@campus.ro", Build.Now));
    }

    [Fact]
    public async Task Given_MissingMember_When_GettingById_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new GetMemberByIdQuery(id), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Member {id} was not found.");
    }

    [Fact]
    public async Task Given_ExistingMember_When_GettingById_Then_NothingIsWritten()
    {
        var member = Build.NewMember();
        _members.Seed(member);

        await _handler.HandleAsync(new GetMemberByIdQuery(member.Id), CancellationToken.None);

        _members.WriteCount.Should().Be(0);
    }
}
