using System.Diagnostics;
using CampusMarket.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Common;

public static class ErrorExtensions
{
    // The single place that turns a domain Error into an RFC 9457 ProblemDetails response.
    public static ProblemHttpResult ToProblem(this Error error)
    {
        var (status, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Bad request"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => throw new UnreachableException($"ErrorType {error.Type} has no HTTP status.")
        };

        return TypedResults.Problem(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = error.Message
        });
    }
}
