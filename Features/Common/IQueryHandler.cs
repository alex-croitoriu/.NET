using CampusMarket.Domain.Common;

namespace CampusMarket.Features.Common;

public interface IQueryHandler<in TQuery, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
