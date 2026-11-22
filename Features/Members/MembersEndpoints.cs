using Asp.Versioning.Builder;
using CampusMarket.Features.Members.CreateMember;
using CampusMarket.Features.Members.DeleteMember;
using CampusMarket.Features.Members.GetMemberById;
using CampusMarket.Features.Members.GetMembers;
using CampusMarket.Features.Members.UpdateMember;
using CampusMarket.Features.Members.GetMyListings;
using CampusMarket.Features.Members.GetMyReservations;

namespace CampusMarket.Features.Members;

public static class MembersEndpoints
{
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
        GetMyListingsEndpoint.Map(group);

        return app;
    }
}
