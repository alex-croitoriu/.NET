using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.GetListings;

public sealed class GetListingsHandler(IListingRepository listings)
    : IQueryHandler<GetListingsQuery, GetListingsResponse>
{
    public async Task<Result<GetListingsResponse>> HandleAsync(
        GetListingsQuery query,
        CancellationToken cancellationToken)
    {
        if (Paging.Validate(query.Page, query.PageSize) is { } error)
            return Error.Validation(error);

        if (query.MinPrice > query.MaxPrice)
            return Error.Validation("minPrice cannot be greater than maxPrice.");

        if (query.Status == ListingStatus.Draft)
            return ListingErrors.DraftsNotListed;

        if (query.Search?.Length > ListingTextSearch.MaxLength)
            return Error.Validation($"search must be at most {ListingTextSearch.MaxLength} characters.");

        var search = ListingTextSearch.Parse(query.Search);
        var all = await listings.GetAllAsync(cancellationToken);

        var matching = all
            .Where(l => l.IsPublic)
            .Where(l => query.Category is null || l.Category == query.Category)
            .Where(l => query.Status is null || l.Status == query.Status)
            .Where(l => query.MinPrice is null || l.AskingPrice.Amount >= query.MinPrice)
            .Where(l => query.MaxPrice is null || l.AskingPrice.Amount <= query.MaxPrice)
            .Where(search.Matches);

        var filtered = (query.Sort == ListingSort.Newest
                ? matching.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                : matching.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id))
            .ToList();

        var items = filtered
            .Skip(Paging.Skip(query.Page, query.PageSize))
            .Take(query.PageSize)
            .Select(ListingSummary.From)
            .ToList();

        return new GetListingsResponse(items, query.Page, query.PageSize, filtered.Count);
    }
}
