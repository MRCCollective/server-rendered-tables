namespace ServerRenderedTables.AspNetCore;

public sealed record TableQueryState(
    string Search,
    string Sort,
    string Direction,
    int Page,
    int PageSize)
{
    public string ResolveNextSortDirection(string key, string firstDirection = TableSortDirections.Ascending)
    {
        if (!string.Equals(Sort, key, StringComparison.Ordinal))
        {
            return NormalizeDirection(firstDirection);
        }

        return string.Equals(Direction, TableSortDirections.Ascending, StringComparison.Ordinal)
            ? TableSortDirections.Descending
            : TableSortDirections.Ascending;
    }

    public string ResolveAriaSort(string key)
    {
        if (!string.Equals(Sort, key, StringComparison.Ordinal))
        {
            return "none";
        }

        return string.Equals(Direction, TableSortDirections.Ascending, StringComparison.Ordinal)
            ? "ascending"
            : "descending";
    }

    internal static string NormalizeDirection(string? direction)
    {
        return string.Equals(direction, TableSortDirections.Descending, StringComparison.OrdinalIgnoreCase)
            ? TableSortDirections.Descending
            : TableSortDirections.Ascending;
    }
}
