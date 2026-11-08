using CampusMarket.Features.Common;

namespace CampusMarket.UnitTests.Features.Common;

public sealed class ErrorTests
{
    [Fact]
    public void Given_Message_When_CreatingValidationError_Then_TypeIsValidation()
    {
        var error = Error.Validation("Title is required.");

        error.Type.Should().Be(ErrorType.Validation);
        error.Message.Should().Be("Title is required.");
    }

    [Fact]
    public void Given_Message_When_CreatingNotFoundError_Then_TypeIsNotFound()
    {
        var error = Error.NotFound("Listing was not found.");

        error.Type.Should().Be(ErrorType.NotFound);
        error.Message.Should().Be("Listing was not found.");
    }

    [Fact]
    public void Given_Message_When_CreatingConflictError_Then_TypeIsConflict()
    {
        var error = Error.Conflict("Already exists.");

        error.Type.Should().Be(ErrorType.Conflict);
        error.Message.Should().Be("Already exists.");
    }

    [Fact]
    public void Given_Message_When_CreatingUnauthorizedError_Then_TypeIsUnauthorized()
    {
        var error = Error.Unauthorized("Invalid email or password.");

        error.Type.Should().Be(ErrorType.Unauthorized);
        error.Message.Should().Be("Invalid email or password.");
    }

    [Fact]
    public void Given_Message_When_CreatingForbiddenError_Then_TypeIsForbidden()
    {
        var error = Error.Forbidden("Only the seller can delete this listing.");

        error.Type.Should().Be(ErrorType.Forbidden);
        error.Message.Should().Be("Only the seller can delete this listing.");
    }
}
