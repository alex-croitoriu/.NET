namespace CampusMarket.Features.Common;

public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static string? Validate(int page, int pageSize)
    {
        if (page < 1)
            return "page must be 1 or greater.";
        if (pageSize < 1 || pageSize > MaxPageSize)
            return $"pageSize must be between 1 and {MaxPageSize}.";

        return null;
    }

    public static int Skip(int page, int pageSize) =>
        (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
}
