using Microsoft.AspNetCore.WebUtilities;

namespace ServerRenderedTables.AspNetCore;

public sealed class TableFrameModel
{
    public required string FormAction { get; init; }
    public required TableQueryState Query { get; init; }
    public required TablePage Page { get; init; }
    public required IReadOnlyCollection<int> PageSizeOptions { get; init; }
    public required string SearchPlaceholder { get; init; }
    public required string SearchAriaLabel { get; init; }
    public required string StatusText { get; init; }
    public required string ResultsPartialName { get; init; }
    public required object? ResultsModel { get; init; }
    public string PageLabel => Page.BuildPageLabel();

    public string BuildUrl(
        string? search = null,
        string? sort = null,
        string? direction = null,
        int? page = null,
        int? pageSize = null)
    {
        var query = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["sort"] = sort ?? Query.Sort,
            ["direction"] = direction ?? Query.Direction,
            ["page"] = (page ?? Query.Page).ToString(),
            ["pageSize"] = (pageSize ?? Query.PageSize).ToString()
        };

        var effectiveSearch = search ?? Query.Search;
        if (!string.IsNullOrWhiteSpace(effectiveSearch))
        {
            query["search"] = effectiveSearch;
        }

        return QueryHelpers.AddQueryString(FormAction, query!);
    }
}
