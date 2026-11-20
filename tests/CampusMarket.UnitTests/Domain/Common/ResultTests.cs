using CampusMarket.Domain.Common;

namespace CampusMarket.UnitTests.Domain.Common;

public sealed class ResultTests
{
    private static readonly Error SomeError = Error.Validation("Something is wrong.");

    [Fact]
    public void Given_Nothing_When_CreatingSuccess_Then_IsSuccessWithoutError()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Given_Error_When_CreatingFailure_Then_IsFailureWithThatError()
    {
        var result = Result.Failure(SomeError);

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(SomeError);
    }

    [Fact]
    public void Given_Error_When_ConvertingImplicitlyToResult_Then_IsFailureWithThatError()
    {
        Result result = SomeError;

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(SomeError);
    }

    [Fact]
    public void Given_Value_When_CreatingGenericSuccess_Then_IsSuccessWithValue()
    {
        var result = Result<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Error.Should().BeNull();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Given_Error_When_CreatingGenericFailure_Then_IsFailureWithThatError()
    {
        var result = Result<int>.Failure(SomeError);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(SomeError);
    }

    [Fact]
    public void Given_Value_When_ConvertingImplicitlyToGenericResult_Then_IsSuccessWithValue()
    {
        Result<string> result = "done";

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("done");
    }

    [Fact]
    public void Given_Error_When_ConvertingImplicitlyToGenericResult_Then_IsFailureWithThatError()
    {
        Result<string> result = SomeError;

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(SomeError);
    }

    [Fact]
    public void Given_FailedGenericResult_When_ReadingValue_Then_ThrowsInvalidOperationException()
    {
        var result = Result<int>.Failure(SomeError);

        var act = () => result.Value;

        act.Should().Throw<InvalidOperationException>().WithMessage("A failed result has no value.");
    }
}
