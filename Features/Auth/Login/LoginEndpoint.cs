using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Auth.Login;

public static class LoginEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/login", Handle);

    private static async Task<Results<Ok<LoginResponse>, BadRequest<ProblemDetails>, ProblemHttpResult>> Handle(
        LoginRequest request,
        ICommandHandler<LoginCommand, LoginResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new LoginCommand(request.Email, request.Password), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            ErrorType.Unauthorized => ApiProblems.Unauthorized(result.Error.Message),
            _ => throw new UnreachableException($"Login cannot return {result.Error.Type}.")
        };
    }
}
