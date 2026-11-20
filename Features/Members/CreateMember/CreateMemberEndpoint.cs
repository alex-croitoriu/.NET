using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.CreateMember;

public static class CreateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle).AllowAnonymous();

    private static async Task<Results<Created<CreateMemberResponse>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        CreateMemberRequest request,
        ICommandHandler<CreateMemberCommand, CreateMemberResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateMemberCommand(request.DisplayName, request.Email, request.Password), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Created($"/api/v1/members/{result.Value.Id}", result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"CreateMember cannot return {result.Error.Type}.")
        };
    }
}
