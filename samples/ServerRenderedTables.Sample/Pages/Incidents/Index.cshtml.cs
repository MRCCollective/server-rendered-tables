using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ServerRenderedTables.AspNetCore;

namespace ServerRenderedTables.Sample.Pages.Incidents;

public class IndexModel : PageModel
{
    private static readonly TableQueryOptions QueryOptions = new()
    {
        DefaultSort = "opened",
        DefaultDirection = TableSortDirections.Descending,
        DefaultPageSize = 10,
        AllowedSorts = ["title", "status", "severity", "opened"],
        AllowedPageSizes = [10, 25, 50]
    };

    private static readonly IReadOnlyList<IncidentRow> Incidents = BuildIncidents();

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Direction { get; set; }

    [BindProperty(Name = "page", SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = 10;

    public TableFrameModel Table { get; private set; } = EmptyTable();

    public void OnGet()
    {
        LoadTable();
    }

    public IActionResult OnGetTable()
    {
        LoadTable();

        return new PartialViewResult
        {
            ViewName = "_AjaxTableFrame",
            ViewData = new ViewDataDictionary<TableFrameModel>(ViewData, Table)
        };
    }

    private void LoadTable()
    {
        var query = TableQueryNormalizer.Normalize(new TableQueryInput
        {
            Search = Search,
            Sort = Sort,
            Direction = Direction,
            Page = PageNumber,
            PageSize = PageSize
        }, QueryOptions);

        Search = query.Search;
        Sort = query.Sort;
        Direction = query.Direction;
        PageNumber = query.Page;
        PageSize = query.PageSize;

        IEnumerable<IncidentRow> filteredRows = Incidents;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            filteredRows = filteredRows.Where(row =>
                row.Title.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                row.Service.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                row.Owner.Contains(query.Search, StringComparison.OrdinalIgnoreCase));
        }

        filteredRows = (query.Sort, query.Direction) switch
        {
            ("title", TableSortDirections.Ascending) => filteredRows
                .OrderBy(row => row.Title, StringComparer.OrdinalIgnoreCase),
            ("title", _) => filteredRows
                .OrderByDescending(row => row.Title, StringComparer.OrdinalIgnoreCase),
            ("status", TableSortDirections.Ascending) => filteredRows
                .OrderBy(row => StatusRank(row.Status))
                .ThenBy(row => row.OpenedUtc),
            ("status", _) => filteredRows
                .OrderByDescending(row => StatusRank(row.Status))
                .ThenByDescending(row => row.OpenedUtc),
            ("severity", TableSortDirections.Ascending) => filteredRows
                .OrderBy(row => SeverityRank(row.Severity))
                .ThenByDescending(row => row.OpenedUtc),
            ("severity", _) => filteredRows
                .OrderByDescending(row => SeverityRank(row.Severity))
                .ThenByDescending(row => row.OpenedUtc),
            ("opened", TableSortDirections.Ascending) => filteredRows.OrderBy(row => row.OpenedUtc),
            _ => filteredRows.OrderByDescending(row => row.OpenedUtc)
        };

        var totalCount = filteredRows.Count();
        var pageCount = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize);
        var currentPage = pageCount == 0 ? 1 : Math.Clamp(query.Page, 1, pageCount);
        var rows = filteredRows
            .Skip((currentPage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var normalizedQuery = query with { Page = currentPage };
        var page = new TablePage(currentPage, query.PageSize, totalCount);
        var results = new IncidentsResultsViewModel(BuildBasePageUrl(), normalizedQuery, rows);

        Table = new TableFrameModel
        {
            FormAction = results.FormAction,
            Query = results.Query,
            Page = page,
            PageSizeOptions = QueryOptions.AllowedPageSizes,
            SearchPlaceholder = "Search incidents",
            SearchAriaLabel = "Search incidents",
            StatusText = page.BuildStatusText("incidents"),
            ResultsPartialName = "_IncidentsResults",
            ResultsModel = results
        };
    }

    private string BuildBasePageUrl()
    {
        return Url.Page("./Index") ?? "/Incidents";
    }

    private static int SeverityRank(string severity)
    {
        return severity switch
        {
            "Critical" => 4,
            "High" => 3,
            "Medium" => 2,
            _ => 1
        };
    }

    private static int StatusRank(string status)
    {
        return status switch
        {
            "Open" => 3,
            "Investigating" => 2,
            _ => 1
        };
    }

    private static IReadOnlyList<IncidentRow> BuildIncidents()
    {
        var owners = new[] { "Ava", "Elias", "Nora", "Liam", "Mira", "Oscar" };
        var services = new[] { "Checkout API", "Identity", "Public site", "Warehouse sync", "Billing", "Notifications" };
        var severities = new[] { "Low", "Medium", "High", "Critical" };
        var statuses = new[] { "Resolved", "Investigating", "Open" };
        var titles = new[]
        {
            "Spike in 5xx responses",
            "Slow admin sign-in",
            "Webhook retries backing up",
            "Delayed inventory refresh",
            "Payment authorization failures",
            "Email delivery lag"
        };

        var rows = new List<IncidentRow>();
        var now = new DateTime(2026, 3, 9, 18, 0, 0, DateTimeKind.Utc);
        for (var index = 0; index < 36; index++)
        {
            rows.Add(new IncidentRow(
                index + 1,
                titles[index % titles.Length],
                services[index % services.Length],
                owners[index % owners.Length],
                severities[(index * 3) % severities.Length],
                statuses[(index * 5) % statuses.Length],
                now.AddHours(-(index * 7 + 3))));
        }

        return rows;
    }

    public sealed record IncidentRow(
        int Id,
        string Title,
        string Service,
        string Owner,
        string Severity,
        string Status,
        DateTime OpenedUtc);

    public sealed class IncidentsResultsViewModel
    {
        public IncidentsResultsViewModel(string formAction, TableQueryState query, IReadOnlyList<IncidentRow> rows)
        {
            FormAction = formAction;
            Query = query;
            Rows = rows;
        }

        public string FormAction { get; }
        public TableQueryState Query { get; }
        public IReadOnlyList<IncidentRow> Rows { get; }
    }

    private static TableFrameModel EmptyTable()
    {
        var query = new TableQueryState(string.Empty, "opened", TableSortDirections.Descending, 1, 10);
        var page = new TablePage(1, 10, 0);
        var results = new IncidentsResultsViewModel("/Incidents", query, []);

        return new TableFrameModel
        {
            FormAction = results.FormAction,
            Query = results.Query,
            Page = page,
            PageSizeOptions = QueryOptions.AllowedPageSizes,
            SearchPlaceholder = "Search incidents",
            SearchAriaLabel = "Search incidents",
            StatusText = page.BuildStatusText("incidents"),
            ResultsPartialName = "_IncidentsResults",
            ResultsModel = results
        };
    }
}
