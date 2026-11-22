using System.Reflection;

namespace CampusMarket.Infrastructure.OpenApi;

public static class OpenApiServiceCollectionExtensions
{
    private const string EndpointSuffix = "Endpoint";

    // Development-only OpenAPI document consumed by the web client's code generator (web/orval.config.ts).
    public static IServiceCollection AddCampusMarketOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options =>
            options.AddOperationTransformer((operation, context, _) =>
            {
                // Each slice maps its endpoint from a static <UseCase>Endpoint class, so the class name
                // is a stable, unique operationId: GetListingsEndpoint -> "GetListings".
                var slice = context.Description.ActionDescriptor.EndpointMetadata
                    .OfType<MethodInfo>()
                    .FirstOrDefault()?.DeclaringType?.Name;

                if (operation.OperationId is null && slice is not null && slice.EndsWith(EndpointSuffix, StringComparison.Ordinal))
                    operation.OperationId = slice[..^EndpointSuffix.Length];

                return Task.CompletedTask;
            }));

        return services;
    }
}
