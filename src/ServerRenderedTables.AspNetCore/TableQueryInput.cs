namespace ServerRenderedTables.AspNetCore;

public sealed class TableQueryInput
{
    public string? Search { get; init; }
    public string? Sort { get; init; }
    public string? Direction { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
}
