using CampusMarket.Domain.Members;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.GetMemberById;

public static class GetMemberByIdEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id}", Handle);

    private static async Task<Results<Ok<GetMemberByIdResponse>, NotFound>> Handle(
        Guid id,
        IMemberRepository members,
        CancellationToken cancellationToken)
    {
        var member = await members.GetByIdAsync(id, cancellationToken);
        if (member is null)
            return TypedResults.NotFound();

        return TypedResults.Ok(GetMemberByIdResponse.From(member));
    }
}