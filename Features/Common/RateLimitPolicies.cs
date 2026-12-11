namespace CampusMarket.Features.Common;

// Names of the rate limiting policies registered in Infrastructure/RateLimiting; endpoints opt in with
// .RequireRateLimiting(RateLimitPolicies.X).
public static class RateLimitPolicies
{
    // Brute-force protection for POST /auth/login: a few attempts per client IP per window.
    public const string Login = "login";
}
