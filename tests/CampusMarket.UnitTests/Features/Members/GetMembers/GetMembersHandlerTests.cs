using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Members.GetMembers;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Members.GetMembers;

public sealed class GetMembersHandlerTests
{
    private static readonly Guid FirstId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid SecondId = Guid.Parse("00000000-0000-0000-0000-000000000002");

    private readonly FakeMemberRepository _members = new();
    private readonly GetMembersHandler _handler;

    private readonly Member _ana = Build.NewMember("Ana Pop", "ana@campus.ro", Build.Now, TestIds.MemberId);
    private readonly Member _ioana = Build.NewMember("Ioana Ionescu", "ioana@campus.ro", Build.Now + TimeSpan.FromHours(1), TestIds.OtherMemberId);
    private readonly Member _mihai = Build.NewMember("Mihai Radu", "mihai@campus.ro", Build.Now + TimeSpan.FromHours(2), TestIds.ThirdMemberId);

    public GetMembersHandlerTests() => _handler = new GetMembersHandler(_members);

    private static Member MemberWithId(Guid id) =>
        Member.Create("Ana Pop", Email.Create("ana@campus.ro").Value, "password-hash", Build.Now, id).Value;

    [Fact]
    public async Task Given_SearchWithPaddingAndUppercase_When_GettingMembers_Then_ReturnsCaseInsensitiveMatches()
    {
        _members.Seed(_ana, _ioana, _mihai);

        var result = await _handler.HandleAsync(new GetMembersQuery("  ANA ", 1, 20), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Select(i => i.Id).Should().Equal(_ana.Id, _ioana.Id);
        result.Value.TotalCount.Should().Be(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_BlankSearch_When_GettingMembers_Then_ReturnsAllMembers(string? search)
    {
        _members.Seed(_ana, _ioana, _mihai);

        var result = await _handler.HandleAsync(new GetMembersQuery(search, 1, 20), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_ana.Id, _ioana.Id, _mihai.Id);
        result.Value.Page.Should().Be(1);
        result.Value.PageSize.Should().Be(20);
        result.Value.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Given_StoredMember_When_GettingMembers_Then_ItemIsMappedToSummary()
    {
        _members.Seed(_ioana);

        var result = await _handler.HandleAsync(new GetMembersQuery(null, 1, 20), CancellationToken.None);

        result.Value.Items.Should().Equal(new MemberSummary(_ioana.Id, "Ioana Ionescu", "ioana@campus.ro"));
    }

    [Fact]
    public async Task Given_MembersSeededOutOfOrder_When_GettingMembers_Then_OrderedByCreatedAt()
    {
        _members.Seed(_mihai, _ana, _ioana);

        var result = await _handler.HandleAsync(new GetMembersQuery(null, 1, 20), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_ana.Id, _ioana.Id, _mihai.Id);
    }

    [Fact]
    public async Task Given_MembersWithSameCreatedAt_When_GettingMembers_Then_OrderedById()
    {
        _members.Seed(MemberWithId(SecondId), MemberWithId(FirstId));

        var result = await _handler.HandleAsync(new GetMembersQuery(null, 1, 20), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(FirstId, SecondId);
    }

    [Fact]
    public async Task Given_ThreeMembers_When_GettingSecondPageOfTwo_Then_ReturnsLastMemberAndFullCount()
    {
        _members.Seed(_ana, _ioana, _mihai);

        var result = await _handler.HandleAsync(new GetMembersQuery(null, 2, 2), CancellationToken.None);

        result.Value.Items.Select(i => i.Id).Should().Equal(_mihai.Id);
        result.Value.Page.Should().Be(2);
        result.Value.PageSize.Should().Be(2);
        result.Value.TotalCount.Should().Be(3);
    }

    [Theory]
    [InlineData(0, 20, "page must be 1 or greater.")]
    [InlineData(1, 0, "pageSize must be between 1 and 100.")]
    [InlineData(1, 101, "pageSize must be between 1 and 100.")]
    public async Task Given_InvalidPaging_When_GettingMembers_Then_ReturnsValidation(int page, int pageSize, string message)
    {
        var query = new GetMembersQuery(null, page, pageSize);

        var result = await _handler.HandleAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be(message);
    }

    [Fact]
    public async Task Given_StoredMembers_When_GettingMembers_Then_NothingIsWritten()
    {
        _members.Seed(_ana, _ioana, _mihai);

        await _handler.HandleAsync(new GetMembersQuery("ana", 1, 20), CancellationToken.None);

        _members.WriteCount.Should().Be(0);
    }
}
