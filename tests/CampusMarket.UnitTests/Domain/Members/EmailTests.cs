using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.Domain.Members;

public sealed class EmailTests
{
    [Fact]
    public void Given_PaddedMixedCaseAddress_When_Creating_Then_ValueIsTrimmedAndLowercased()
    {
        var email = Email.Create("  Ana.Pop@Campus.RO  ").Value;

        email.Value.Should().Be("ana.pop@campus.ro");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_MissingAddress_When_Creating_Then_ReturnsValidation(string? value)
    {
        var result = Email.Create(value);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is required.");
    }

    [Fact]
    public void Given_AddressLongerThanMaxLength_When_Creating_Then_ReturnsValidation()
    {
        var value = new string('a', 245) + "@campus.ro";

        var result = Email.Create(value);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email must be at most 254 characters.");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("Ana <ana@campus.ro>")]
    [InlineData("ana@localhost")]
    public void Given_InvalidAddress_When_Creating_Then_ReturnsValidation(string value)
    {
        var result = Email.Create(value);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is not a valid address.");
    }

    [Fact]
    public void Given_Email_When_ConvertingToString_Then_ReturnsValue()
    {
        var email = Email.Create("ana@campus.ro").Value;

        var text = email.ToString();

        text.Should().Be("ana@campus.ro");
    }
}
