using System.Reflection;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace CampusMarket.Infrastructure.OpenApi;

public static class OpenApiServiceCollectionExtensions
{
    public const string SwaggerUiRoutePrefix = "swagger";

    private const string EndpointSuffix = "Endpoint";
    private const string BearerSchemeId = "Bearer";
    // Registered by the endpoints' .ProducesProblem(...) calls.
    private const string ProblemDetailsSchemaId = "ProblemDetails";

    private static readonly Dictionary<string, string> TagDescriptions = new()
    {
        ["Auth"] = "Log in with email and password or with a Google ID token to get a JWT access token, and read the logged-in member.",
        ["Members"] = "Student accounts: sign up, browse, update or delete your own account, and see your own listings and reservations.",
        ["Listings"] = "Items for sale: create a draft, publish it, browse and filter, reserve it as a buyer and confirm the sale as the seller.",
        ["Reservations"] = "Cancel a reservation you made as a buyer."
    };

    // One Development-only OpenAPI document per API version (/openapi/v1.json, ...), named by the
    // API explorer's GroupNameFormat in Program.cs. Consumed by Swagger UI (/swagger) and by the web
    // client's code generator (web/orval.config.ts).
    public static IApiVersioningBuilder AddCampusMarketOpenApi(this IApiVersioningBuilder builder)
    {
        builder.AddOpenApi(versioned =>
        {
            var options = versioned.Document;

            options.AddDocumentTransformer((document, context, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "CampusMarket API",
                    Version = context.DocumentName,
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
                    Description = "Access token from POST /api/v1/auth/login or POST /api/v1/auth/google (the `accessToken` field)."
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

                    // The JWT middleware answers before the handler runs; UseStatusCodePages gives that empty 401
                    // the same ProblemDetails body as every other error.
                    operation.Responses ??= new OpenApiResponses();
                    operation.Responses.TryAdd("401", new OpenApiResponse
                    {
                        Description = "Missing, invalid or expired access token.",
                        Content = new Dictionary<string, OpenApiMediaType>
                        {
                            ["application/problem+json"] = new()
                            {
                                Schema = new OpenApiSchemaReference(ProblemDetailsSchemaId, context.Document)
                            }
                        }
                    });
                }

                return Task.CompletedTask;
            });
        });

        return builder;
    }

    // Swagger UI over the same document, so what it shows is exactly what the API serves.
    // One entry in the Swagger UI version picker per API version.
    public static WebApplication UseCampusMarketSwaggerUi(this WebApplication app)
    {
        var versions = app.DescribeApiVersions();

        app.UseSwaggerUI(options =>
        {
            foreach (var version in versions)
                options.SwaggerEndpoint($"/openapi/{version.GroupName}.json", $"CampusMarket API {version.GroupName}");

            options.RoutePrefix = SwaggerUiRoutePrefix;
            options.DocumentTitle = "CampusMarket API";
            options.EnablePersistAuthorization();
            options.DisplayRequestDuration();
        });

        return app;
    }
}
