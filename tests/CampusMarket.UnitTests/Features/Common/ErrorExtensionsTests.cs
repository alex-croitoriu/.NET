using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;

namespace CampusMarket.UnitTests.Features.Common;

public sealed class ErrorExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400, "Bad request")]
    [InlineData(ErrorType.Unauthorized, 401, "Unauthorized")]
    [InlineData(ErrorType.Forbidden, 403, "Forbidden")]
    [InlineData(ErrorType.NotFound, 404, "Not found")]
    [InlineData(ErrorType.Conflict, 409, "Conflict")]
    [InlineData(ErrorType.Unavailable, 503, "Service unavailable")]
    public void Given_Error_When_ConvertingToProblem_Then_StatusTitleAndDetailMatch(ErrorType type, int status, string title)
    {
        var error = new Error(type, "Something went wrong.");

        var problem = error.ToProblem();

        problem.StatusCode.Should().Be(status);
        problem.ProblemDetails.Status.Should().Be(status);
        problem.ProblemDetails.Title.Should().Be(title);
        problem.ProblemDetails.Detail.Should().Be("Something went wrong.");
    }

    [Fact]
    public void Given_UndefinedErrorType_When_ConvertingToProblem_Then_ThrowsUnreachableException()
    {
        var error = new Error((ErrorType)99, "Something went wrong.");

        var act = () => error.ToProblem();

        act.Should().Throw<UnreachableException>().WithMessage("ErrorType 99 has no HTTP status.");
    }
}