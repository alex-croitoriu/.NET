using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.GetMemberById;

public static class GetMemberByIdEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id}", Handle);

    private static async Task<Results<Ok<GetMemberByIdResponse>, NotFound<ProblemDetails>>> Handle(
        Guid id,
        IQueryHandler<GetMemberByIdQuery, GetMemberByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMemberByIdQuery(id), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            _ => throw new UnreachableException($"GetMemberById cannot return {result.Error.Type}.")
        };
    }
}
