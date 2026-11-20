using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.UpdateMember;

public static class UpdateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id:guid}", Handle);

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
