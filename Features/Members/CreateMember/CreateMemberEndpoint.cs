using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.CreateMember;

public static class CreateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle).AllowAnonymous();

    private static async Task<Results<CreatedAtRoute<CreateMemberResponse>, ProblemHttpResult>> Handle(
        CreateMemberRequest request,
        ICommandHandler<CreateMemberCommand, CreateMemberResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateMemberCommand(request.DisplayName, request.Email, request.Password), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.CreatedAtRoute(result.Value, "GetMemberById", new { id = result.Value.Id });
    }
}
