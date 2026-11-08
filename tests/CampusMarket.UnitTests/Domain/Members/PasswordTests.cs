using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.Domain.Members;

public sealed class PasswordTests
{
    [Fact]
    public void Given_ValidValue_When_Creating_Then_ValueIsKeptUnchanged()
    {
        var password = Password.Create(" campus pass 123 ");

        password.Value.Should().Be(" campus pass 123 ");
    }

    [Fact]
    public void Given_ExactlyMinLength_When_Creating_Then_IsAccepted()
    {
        var password = Password.Create("12345678");

        password.Value.Should().Be("12345678");
    }

    [Fact]
    public void Given_ExactlyMaxLength_When_Creating_Then_IsAccepted()
    {
        var value = new string('p', 128);

        var password = Password.Create(value);

        password.Value.Should().HaveLength(128);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankValue_When_Creating_Then_ThrowsDomainException(string? value)
    {
        var act = () => Password.Create(value);

        act.Should().Throw<DomainException>().WithMessage("Password is required.");
    }

    [Fact]
    public void Given_ShorterThanMinLength_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Password.Create("1234567");

        act.Should().Throw<DomainException>().WithMessage("Password must be at least 8 characters.");
    }

    [Fact]
    public void Given_LongerThanMaxLength_When_Creating_Then_ThrowsDomainException()
    {
        var value = new string('p', 129);

        var act = () => Password.Create(value);

        act.Should().Throw<DomainException>().WithMessage("Password must be at most 128 characters.");
    }

    [Fact]
    public void Given_Password_When_ConvertingToString_Then_ValueIsMasked()
    {
        var password = Password.Create("campus-pass-123");

        var text = password.ToString();

        text.Should().Be("***");
    }
}
