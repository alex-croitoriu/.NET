using CampusMarket.Features.Members.CreateMember;

namespace CampusMarket.UnitTests.Features.Members.CreateMember;

public sealed class CreateMemberRequestTests
{
    [Fact]
    public void Given_Values_When_CreatingRequest_Then_PropertiesExposeThem()
    {
        var request = new CreateMemberRequest("Ana Pop", "ana@campus.ro", "campus-pass-123");

        request.DisplayName.Should().Be("Ana Pop");
        request.Email.Should().Be("ana@campus.ro");
    }
}
