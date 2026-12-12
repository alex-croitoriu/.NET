using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Auth.LoginWithGoogle;

public static class LoginWithGoogleEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/google", Handle)
        .WithSummary("Log in with Google")
        .WithDescription("Exchanges a Google ID token (the `credential` Google Identity Services gives the browser) for a JWT access token, " +
                         "the same kind `POST /auth/login` returns. The first Google sign-in creates the member account (`isNewMember` is true). " +
                         "An email already registered with a password gets 409: log in with the password instead. " +
                         "Answers 503 when the API has no Google client ID configured. " +
                         "Shares the login rate limit per client IP: further attempts get 429 with a `Retry-After` header.")
        .RequireRateLimiting(RateLimitPolicies.Login)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status429TooManyRequests)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<Ok<LoginWithGoogleResponse>, ProblemHttpResult>> Handle(
        LoginWithGoogleRequest request,
        ICommandHandler<LoginWithGoogleCommand, LoginWithGoogleResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new LoginWithGoogleCommand(request.IdToken), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
