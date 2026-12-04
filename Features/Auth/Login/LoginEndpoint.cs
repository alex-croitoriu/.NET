using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Auth.Login;

public static class LoginEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/login", Handle)
        .WithSummary("Log in")
        .WithDescription("Exchanges email and password for a JWT access token. Send it as `Authorization: Bearer <accessToken>` until `expiresAt`.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> Handle(
        LoginRequest request,
        ICommandHandler<LoginCommand, LoginResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new LoginCommand(request.Email, request.Password), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
