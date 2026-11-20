using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.DeleteMember;

public sealed class DeleteMemberHandler(IMemberRepository members, IListingRepository listings, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteMemberCommand>
{
    public async Task<Result> HandleAsync(DeleteMemberCommand command, CancellationToken cancellationToken)
    {
        if (command.CallerId != command.Id)
            return Error.Forbidden("You can only delete your own account.");

        var member = await members.GetByIdAsync(command.Id, cancellationToken);
        if (member is null)
            return Error.NotFound($"Member {command.Id} was not found.");

        var allListings = await listings.GetAllAsync(cancellationToken);

        var delete = member.CheckCanBeDeleted(allListings);
        if (delete.IsFailure)
            return delete.Error;

        members.Remove(member);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return Result.Success();
    }
}
