namespace CampusMarket.Infrastructure.RateLimiting;

// Bound from the "RateLimiting" section of appsettings.json, which holds the only copy of the values:
// a missing setting fails validation at startup instead of silently using a default.
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public FixedWindowSettings Login { get; init; } = new();

    // At most PermitLimit requests per client IP in each window of WindowSeconds; the rest get 429 until it ends.
    public sealed class FixedWindowSettings
    {
        public int PermitLimit { get; init; }
        public int WindowSeconds { get; init; }
    }
}
