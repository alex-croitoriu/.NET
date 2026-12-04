using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.UpdateMember;

public static class UpdateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id:guid}", Handle)
        .WithSummary("Update your account")
        .WithDescription("Changes the display name and email of your own account. The email must stay unique.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<UpdateMemberResponse>, ProblemHttpResult>> Handle(
        Guid id,
        UpdateMemberRequest request,
        ICurrentUser currentUser,
        ICommandHandler<UpdateMemberCommand, UpdateMemberResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateMemberCommand(id, currentUser.MemberId, request.DisplayName, request.Email), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
