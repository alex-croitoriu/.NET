namespace CampusMarket.Features.Common;

// Names of the rate limiting policies registered in Infrastructure/RateLimiting; endpoints opt in with
// .RequireRateLimiting(RateLimitPolicies.X).
public static class RateLimitPolicies
{
    // Brute-force protection for POST /auth/login and POST /auth/google: a few attempts per client IP per window, shared by both.
    public const string Login = "login";
}
