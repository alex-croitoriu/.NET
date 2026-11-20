using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.GetMemberById;

public static class GetMemberByIdEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id:guid}", Handle).WithName("GetMemberById");

    private static async Task<Results<Ok<GetMemberByIdResponse>, ProblemHttpResult>> Handle(
        Guid id,
        IQueryHandler<GetMemberByIdQuery, GetMemberByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMemberByIdQuery(id), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
