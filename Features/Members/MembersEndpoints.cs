using Asp.Versioning.Builder;
using CampusMarket.Features.Common;
using CampusMarket.Features.Members.CreateMember;
using CampusMarket.Features.Members.DeleteMember;
using CampusMarket.Features.Members.GetMemberById;
using CampusMarket.Features.Members.GetMembers;
using CampusMarket.Features.Members.UpdateMember;
using CampusMarket.Features.Members.GetMyReservations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.Features.Members;

public static class MembersEndpoints
{
    public static IServiceCollection AddMembersHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateMemberCommand, CreateMemberResponse>, CreateMemberHandler>();
        services.AddScoped<ICommandHandler<UpdateMemberCommand, UpdateMemberResponse>, UpdateMemberHandler>();
        services.AddScoped<ICommandHandler<DeleteMemberCommand>, DeleteMemberHandler>();
        services.AddScoped<IQueryHandler<GetMemberByIdQuery, GetMemberByIdResponse>, GetMemberByIdHandler>();
        services.AddScoped<IQueryHandler<GetMembersQuery, GetMembersResponse>, GetMembersHandler>();
        services.AddScoped<IQueryHandler<GetMyReservationsQuery, GetMyReservationsResponse>, GetMyReservationsHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapMembersEndpoints(this IEndpointRouteBuilder app, ApiVersionSet versionSet)
    {
        var group = app.MapGroup("/api/v{version:apiVersion}/members")
            .WithTags("Members")
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();        

        CreateMemberEndpoint.Map(group);
        GetMemberByIdEndpoint.Map(group);
        GetMembersEndpoint.Map(group);
        UpdateMemberEndpoint.Map(group);
        DeleteMemberEndpoint.Map(group);
        GetMyReservationsEndpoint.Map(group);

        return app;
    }
}
