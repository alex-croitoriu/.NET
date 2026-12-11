namespace CampusMarket.Infrastructure.ErrorHandling;

public static class ErrorHandlingServiceCollectionExtensions
{
    // Every error leaves the API as ProblemDetails (RFC 9457): ToProblem() for business failures, the framework
    // for responses that would otherwise have no body (unknown route, 401/403 from the JWT middleware, binding
    // errors outside Development) and GlobalExceptionHandler for unexpected exceptions.
    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        return services;
    }

    // First in the pipeline, so it also catches what authentication, authorization and the endpoints throw.
    public static WebApplication UseErrorHandling(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }

    // HTTPS only in Production: Development, CI and the integration tests run on http://localhost:5080.
    // Behind a proxy that terminates TLS, add UseForwardedHeaders before this so the original scheme is known.
    public static WebApplication UseHttpsInProduction(this WebApplication app)
    {
        if (!app.Environment.IsProduction())
            return app;

        app.UseHsts();
        app.UseHttpsRedirection();
        return app;
    }
}
