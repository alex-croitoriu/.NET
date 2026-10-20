using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.DeleteMember;

public static class DeleteMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapDelete("/{id}", Handle);

    private static async Task<Results<NoContent, NotFound, BadRequest<ProblemDetails>>> Handle(
        Guid id,
        IMemberRepository members,
        IListingRepository listings,
        CancellationToken cancellationToken)
    {
        var member = await members.GetByIdAsync(id, cancellationToken);
        if (member is null)
            return TypedResults.NotFound();

        var allListings = await listings.GetAllAsync(cancellationToken);

        try
        {
            member.EnsureCanBeRemoved(allListings);
        }
        catch (DomainException ex)
        {
            return ApiProblems.Invalid(ex.Message);
        }

        if (!await members.DeleteAsync(id, cancellationToken))
            return TypedResults.NotFound();

        return TypedResults.NoContent();
    }
}