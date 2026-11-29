using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.DeleteMember;

public static class DeleteMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapDelete("/{id:guid}", Handle)
        .WithSummary("Delete your account")
        .WithDescription("Deletes your own account. Fails with 409 while you still have listings.")
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<DeleteMemberCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new DeleteMemberCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.NoContent();
    }
}
