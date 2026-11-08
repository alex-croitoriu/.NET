using Asp.Versioning.Builder;
using CampusMarket.Features.Auth.GetCurrentMember;
using CampusMarket.Features.Auth.Login;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Auth;

public static class AuthEndpoints
{
    public static IServiceCollection AddAuthHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<LoginCommand, LoginResponse>, LoginHandler>();
        services.AddScoped<IQueryHandler<GetCurrentMemberQuery, GetCurrentMemberResponse>, GetCurrentMemberHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app, ApiVersionSet versionSet)
    {
        var group = app.MapGroup("/api/v{version:apiVersion}/auth")
            .WithTags("Auth")
            .WithApiVersionSet(versionSet);

        LoginEndpoint.Map(group);
        GetCurrentMemberEndpoint.Map(group);

        return app;
    }
}
