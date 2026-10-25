using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.Domain.Members;

public sealed class EmailTests
{
    [Fact]
    public void Given_PaddedMixedCaseAddress_When_Creating_Then_ValueIsTrimmedAndLowercased()
    {
        var email = Email.Create("  Ana.Pop@Campus.RO  ");

        email.Value.Should().Be("ana.pop@campus.ro");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_MissingAddress_When_Creating_Then_ThrowsDomainException(string? value)
    {
        var act = () => Email.Create(value);

        act.Should().Throw<DomainException>().WithMessage("Email is required.");
    }

    [Fact]
    public void Given_AddressLongerThanMaxLength_When_Creating_Then_ThrowsDomainException()
    {
        var value = new string('a', 245) + "@campus.ro";

        var act = () => Email.Create(value);

        act.Should().Throw<DomainException>().WithMessage("Email must be at most 254 characters.");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("Ana <ana@campus.ro>")]
    [InlineData("ana@localhost")]
    public void Given_InvalidAddress_When_Creating_Then_ThrowsDomainException(string value)
    {
        var act = () => Email.Create(value);

        act.Should().Throw<DomainException>().WithMessage("Email is not a valid address.");
    }

    [Fact]
    public void Given_Email_When_ConvertingToString_Then_ReturnsValue()
    {
        var email = Email.Create("ana@campus.ro");

        var text = email.ToString();

        text.Should().Be("ana@campus.ro");
    }
}
