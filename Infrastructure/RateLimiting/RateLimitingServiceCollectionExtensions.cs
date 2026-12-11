using System.Globalization;
using System.Threading.RateLimiting;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace CampusMarket.Infrastructure.RateLimiting;

public static class RateLimitingServiceCollectionExtensions
{
    public const string TooManyRequestsTitle = "Too many requests";

    public static IServiceCollection AddCampusMarketRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.SectionName))
            .Validate(o => o.Login.PermitLimit > 0, "RateLimiting:Login:PermitLimit must be greater than zero.")
            .Validate(o => o.Login.WindowSeconds > 0, "RateLimiting:Login:WindowSeconds must be greater than zero.")
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            // One fixed window per client IP. Every request counts, successful or not, so a script can't try
            // more than PermitLimit passwords per window. Behind a reverse proxy RemoteIpAddress is the proxy's,
            // so add UseForwardedHeaders first or every client shares one bucket.
            options.AddPolicy(RateLimitPolicies.Login, httpContext =>
            {
                var login = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value.Login;

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = login.PermitLimit,
                        Window = TimeSpan.FromSeconds(login.WindowSeconds),
                        QueueLimit = 0 // reject at once instead of holding the request until the window ends
                    });
            });

            // The default is 503 with an empty body; every error of this API is ProblemDetails.
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteTooManyRequestsAsync;
        });

        return services;
    }

    private static async ValueTask WriteTooManyRequestsAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        var detail = "Too many attempts. Try again later.";

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
            detail = $"Too many attempts. Try again in {seconds} seconds.";
        }

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = TooManyRequestsTitle,
                Detail = detail
            }
        });
    }
}
