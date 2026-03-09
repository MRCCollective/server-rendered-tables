namespace ServerRenderedTables.AspNetCore;

public sealed class TableQueryOptions
{
    public required string DefaultSort { get; init; }
    public string DefaultDirection { get; init; } = TableSortDirections.Ascending;
    public int DefaultPageSize { get; init; } = 25;
    public IReadOnlyCollection<string> AllowedSorts { get; init; } = [];
    public IReadOnlyCollection<int> AllowedPageSizes { get; init; } = [10, 25, 50, 100];
}
