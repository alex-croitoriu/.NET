using Microsoft.ML.Data;

namespace CampusMarket.Infrastructure.Pricing;

public sealed class PriceModelOutput
{
    [ColumnName("Score")]
    public float Score { get; set; }
}
