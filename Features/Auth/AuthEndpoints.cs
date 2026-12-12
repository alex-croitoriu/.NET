using Asp.Versioning.Builder;
using CampusMarket.Features.Auth.GetCurrentMember;
using CampusMarket.Features.Auth.Login;
using CampusMarket.Features.Auth.LoginWithGoogle;

namespace CampusMarket.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app, ApiVersionSet versionSet)
    {
        var group = app.MapGroup("/api/v{version:apiVersion}/auth")
            .WithTags("Auth")
            .WithApiVersionSet(versionSet);

        LoginEndpoint.Map(group);
        LoginWithGoogleEndpoint.Map(group);
        GetCurrentMemberEndpoint.Map(group);

        return app;
    }
}
