using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.Domain.Members;

public sealed class PasswordTests
{
    [Fact]
    public void Given_ValidValue_When_Creating_Then_ValueIsKeptUnchanged()
    {
        var password = Password.Create(" campus pass 123 ").Value;

        password.Value.Should().Be(" campus pass 123 ");
    }

    [Fact]
    public void Given_ExactlyMinLength_When_Creating_Then_IsAccepted()
    {
        var password = Password.Create("12345678").Value;

        password.Value.Should().Be("12345678");
    }

    [Fact]
    public void Given_ExactlyMaxLength_When_Creating_Then_IsAccepted()
    {
        var value = new string('p', 128);

        var password = Password.Create(value).Value;

        password.Value.Should().HaveLength(128);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankValue_When_Creating_Then_ReturnsValidation(string? value)
    {
        var result = Password.Create(value);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Password is required.");
    }

    [Fact]
    public void Given_ShorterThanMinLength_When_Creating_Then_ReturnsValidation()
    {
        var result = Password.Create("1234567");

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Password must be at least 8 characters.");
    }

    [Fact]
    public void Given_LongerThanMaxLength_When_Creating_Then_ReturnsValidation()
    {
        var value = new string('p', 129);

        var result = Password.Create(value);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Password must be at most 128 characters.");
    }

    [Fact]
    public void Given_Password_When_ConvertingToString_Then_ValueIsMasked()
    {
        var password = Password.Create("campus-pass-123").Value;

        var text = password.ToString();

        text.Should().Be("***");
    }
}
