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
            return MemberErrors.NotOwnAccountToDelete;

        var member = await members.GetByIdAsync(command.Id, cancellationToken);
        if (member is null)
            return MemberErrors.NotFound(command.Id);

        var sellerListings = await listings.GetBySellerIdAsync(member.Id, cancellationToken);

        var delete = member.CheckCanBeDeleted(sellerListings);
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
