using CampusMarket.Features.Members.UpdateMember;

namespace CampusMarket.UnitTests.Features.Members.UpdateMember;

public sealed class UpdateMemberRequestTests
{
    [Fact]
    public void Given_Values_When_CreatingRequest_Then_PropertiesExposeThem()
    {
        var request = new UpdateMemberRequest("Ana Ionescu", "ana.ionescu@campus.ro");

        request.DisplayName.Should().Be("Ana Ionescu");
        request.Email.Should().Be("ana.ionescu@campus.ro");
    }
}
