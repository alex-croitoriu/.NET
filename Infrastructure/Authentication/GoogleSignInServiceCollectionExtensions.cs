using CampusMarket.Features.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace CampusMarket.Infrastructure.Authentication;

public static class GoogleSignInServiceCollectionExtensions
{
    public static IServiceCollection AddGoogleSignIn(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GoogleOptions>()
            .Bind(configuration.GetSection(GoogleOptions.SectionName));

        // Optional, like the price model: without a client ID the API starts and only POST /auth/google answers 503.
        services.AddSingleton<IGoogleIdTokenValidator>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<GoogleOptions>>().Value;
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(GoogleSignInServiceCollectionExtensions));

            if (string.IsNullOrWhiteSpace(options.ClientId))
            {
                logger.LogWarning(
                    "Google sign-in is off: Google:ClientId is not set. POST /api/v1/auth/google will answer 503 until it is " +
                    "set (user secrets or the Google__ClientId environment variable) and the API restarted.");
                return new UnconfiguredGoogleIdTokenValidator();
            }

            // Downloads Google's OpenID configuration and signing keys over HTTPS on first use and caches them.
            var googleConfiguration = new ConfigurationManager<OpenIdConnectConfiguration>(
                GoogleOptions.OpenIdConfigurationUrl,
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever { RequireHttps = true });

            logger.LogInformation("Google sign-in is on for client {ClientId}.", options.ClientId);
            return new GoogleIdTokenValidator(googleConfiguration, options.ClientId.Trim(), sp.GetRequiredService<TimeProvider>());
        });

        return services;
    }
}
