using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.UpdateMember;

public static class UpdateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id}", Handle);

    private static async Task<Results<Ok<UpdateMemberResponse>, BadRequest<ProblemDetails>, NotFound>> Handle(
        Guid id,
        UpdateMemberRequest request,
        IMemberRepository members,
        CancellationToken cancellationToken)
    {
        var member = await members.GetByIdAsync(id, cancellationToken);
        if (member is null)
            return TypedResults.NotFound();

        try
        {
            member.Update(request.DisplayName, Email.Create(request.Email));
        }
        catch (DomainException ex)
        {
            return ApiProblems.Invalid(ex.Message);
        }

        if (!await members.UpdateAsync(member, cancellationToken))
            return TypedResults.NotFound();

        return TypedResults.Ok(UpdateMemberResponse.From(member));
    }
}