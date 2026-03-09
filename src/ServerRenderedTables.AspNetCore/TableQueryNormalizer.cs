namespace ServerRenderedTables.AspNetCore;

public static class TableQueryNormalizer
{
    public static TableQueryState Normalize(TableQueryInput input, TableQueryOptions options)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(options);

        var normalizedSearch = (input.Search ?? string.Empty).Trim();
        var normalizedSort = NormalizeSort(input.Sort, options);
        var normalizedDirection = NormalizeDirection(input.Direction, options);
        var normalizedPage = Math.Max(input.Page, 1);
        var normalizedPageSize = NormalizePageSize(input.PageSize, options);

        return new TableQueryState(
            normalizedSearch,
            normalizedSort,
            normalizedDirection,
            normalizedPage,
            normalizedPageSize);
    }

    private static string NormalizeSort(string? sort, TableQueryOptions options)
    {
        var allowedSorts = options.AllowedSorts.Count == 0
            ? [options.DefaultSort]
            : options.AllowedSorts;

        var normalizedSort = (sort ?? string.Empty).Trim().ToLowerInvariant();
        if (allowedSorts.Any(candidate => string.Equals(candidate, normalizedSort, StringComparison.Ordinal)))
        {
            return normalizedSort;
        }

        return options.DefaultSort;
    }

    private static string NormalizeDirection(string? direction, TableQueryOptions options)
    {
        if (string.Equals(direction, TableSortDirections.Ascending, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(direction, TableSortDirections.Descending, StringComparison.OrdinalIgnoreCase))
        {
            return TableQueryState.NormalizeDirection(direction);
        }

        return TableQueryState.NormalizeDirection(options.DefaultDirection);
    }

    private static int NormalizePageSize(int pageSize, TableQueryOptions options)
    {
        return options.AllowedPageSizes.Contains(pageSize)
            ? pageSize
            : options.DefaultPageSize;
    }
}
