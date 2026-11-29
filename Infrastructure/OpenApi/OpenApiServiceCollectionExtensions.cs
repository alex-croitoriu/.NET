using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace CampusMarket.Infrastructure.OpenApi;

public static class OpenApiServiceCollectionExtensions
{
    public const string DocumentName = "v1";
    public const string DocumentPath = $"/openapi/{DocumentName}.json";
    public const string SwaggerUiRoutePrefix = "swagger";

    private const string EndpointSuffix = "Endpoint";
    private const string BearerSchemeId = "Bearer";

    private static readonly Dictionary<string, string> TagDescriptions = new()
    {
        ["Auth"] = "Log in with email and password to get a JWT access token, and read the logged-in member.",
        ["Members"] = "Student accounts: sign up, browse, update or delete your own account, and see your own listings and reservations.",
        ["Listings"] = "Items for sale: create a draft, publish it, browse and filter, reserve it as a buyer and confirm the sale as the seller.",
        ["Reservations"] = "Cancel a reservation you made as a buyer."
    };

    // Development-only OpenAPI document. Consumed by Swagger UI (/swagger) and by the web client's
    // code generator (web/orval.config.ts).
    public static IServiceCollection AddCampusMarketOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(DocumentName, options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "CampusMarket API",
                    Version = "v1",
                    Description =
                        "Second-hand marketplace for students. Every route is versioned in the URL (`/api/v1/...`).\n\n" 
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerSchemeId] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Access token from POST /api/v1/auth/login (the `accessToken` field)."
                };

                document.Tags ??= new HashSet<OpenApiTag>();
                foreach (var (name, description) in TagDescriptions)
                {
                    var tag = document.Tags.FirstOrDefault(t => t.Name == name);
                    if (tag is null)
                        document.Tags.Add(new OpenApiTag { Name = name, Description = description });
                    else
                        tag.Description = description;
                }

                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;

                // Each slice maps its endpoint from a static <UseCase>Endpoint class, so the class name
                // is a stable, unique operationId: GetListingsEndpoint -> "GetListings".
                var slice = metadata.OfType<MethodInfo>().FirstOrDefault()?.DeclaringType?.Name;

                if (operation.OperationId is null && slice is not null && slice.EndsWith(EndpointSuffix, StringComparison.Ordinal))
                    operation.OperationId = slice[..^EndpointSuffix.Length];

                // Same rule the authorization middleware applies: [AllowAnonymous] anywhere wins over RequireAuthorization().
                var requiresToken = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
                if (requiresToken)
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(BearerSchemeId, context.Document)] = []
                    });

                    // The JWT middleware answers before the handler runs, with an empty body.
                    operation.Responses ??= new OpenApiResponses();
                    operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Missing, invalid or expired access token." });
                }

                return Task.CompletedTask;
            });
        });

        return services;
    }

    // Swagger UI over the same document, so what it shows is exactly what the API serves.
    public static WebApplication UseCampusMarketSwaggerUi(this WebApplication app)
    {
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint(DocumentPath, "CampusMarket API v1");
            options.RoutePrefix = SwaggerUiRoutePrefix;
            options.DocumentTitle = "CampusMarket API";
            options.EnablePersistAuthorization();
            options.DisplayRequestDuration();
        });

        return app;
    }
}
