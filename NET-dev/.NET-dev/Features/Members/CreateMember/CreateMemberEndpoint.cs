using CampusMarket.Domain.Common;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Members.CreateMember;

public static class CreateMemberEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle);

    private static async Task<Results<Created<CreateMemberResponse>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        CreateMemberRequest request,
        IMemberRepository members,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        Member member;
        try
        {
            member = Member.Create(request.DisplayName, Email.Create(request.Email), clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return ApiProblems.Invalid(ex.Message);
        }

        if (!await members.AddAsync(member, cancellationToken))
            return ApiProblems.Duplicate($"A member with Id {member.Id} already exists.");

        return TypedResults.Created($"/api/v1/members/{member.Id}", CreateMemberResponse.From(member));
    }
}