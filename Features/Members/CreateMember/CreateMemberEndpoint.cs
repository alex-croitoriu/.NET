using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.CreateMember;

public static class CreateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle).AllowAnonymous()
        .WithSummary("Sign up")
        .WithDescription("Creates a member account. The email must be unique; the password must be at least 8 characters. No token is needed.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);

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
