namespace ServerRenderedTables.AspNetCore;

public sealed class TablePage
{
    public TablePage(int currentPage, int pageSize, int totalItemCount)
    {
        CurrentPage = Math.Max(currentPage, 1);
        PageSize = Math.Max(pageSize, 1);
        TotalItemCount = Math.Max(totalItemCount, 0);
    }

    public int CurrentPage { get; }
    public int PageSize { get; }
    public int TotalItemCount { get; }
    public bool HasResults => TotalItemCount > 0;
    public int PageCount => HasResults ? (int)Math.Ceiling(TotalItemCount / (double)PageSize) : 0;
    public int FirstItemNumber => HasResults ? ((CurrentPage - 1) * PageSize) + 1 : 0;
    public int LastItemNumber => HasResults ? Math.Min(CurrentPage * PageSize, TotalItemCount) : 0;
    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < PageCount;
    public int PreviousPage => Math.Max(CurrentPage - 1, 1);
    public int NextPage => Math.Min(CurrentPage + 1, Math.Max(PageCount, 1));

    public string BuildStatusText(string pluralItemLabel, string? emptyText = null)
    {
        return HasResults
            ? $"Showing {FirstItemNumber}-{LastItemNumber} of {TotalItemCount} {pluralItemLabel}"
            : emptyText ?? $"No matching {pluralItemLabel}.";
    }

    public string BuildPageLabel()
    {
        return PageCount == 0
            ? "Page 0 of 0"
            : $"Page {CurrentPage} of {PageCount}";
    }
}
