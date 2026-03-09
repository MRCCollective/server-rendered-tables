using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ServerRenderedTables.AspNetCore;

namespace ServerRenderedTables.Sample.Pages.Products;

public class IndexModel : PageModel
{
    private static readonly TableQueryOptions QueryOptions = new()
    {
        DefaultSort = "name",
        DefaultDirection = TableSortDirections.Ascending,
        DefaultPageSize = 25,
        AllowedSorts = ["name", "category", "price", "stock"],
        AllowedPageSizes = [10, 25, 50]
    };

    private static readonly IReadOnlyList<ProductRow> Catalog = BuildCatalog();

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Direction { get; set; }

    [BindProperty(Name = "page", SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = 25;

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

        IEnumerable<ProductRow> filteredRows = Catalog;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            filteredRows = filteredRows.Where(row =>
                row.Name.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                row.Category.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                row.Sku.Contains(query.Search, StringComparison.OrdinalIgnoreCase));
        }

        filteredRows = (query.Sort, query.Direction) switch
        {
            ("category", TableSortDirections.Descending) => filteredRows
                .OrderByDescending(row => row.Category, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ("category", _) => filteredRows
                .OrderBy(row => row.Category, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ("price", TableSortDirections.Descending) => filteredRows
                .OrderByDescending(row => row.Price)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ("price", _) => filteredRows
                .OrderBy(row => row.Price)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ("stock", TableSortDirections.Descending) => filteredRows
                .OrderByDescending(row => row.Stock)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ("stock", _) => filteredRows
                .OrderBy(row => row.Stock)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            (_, TableSortDirections.Descending) => filteredRows
                .OrderByDescending(row => row.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Category, StringComparer.OrdinalIgnoreCase),
            _ => filteredRows
                .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Category, StringComparer.OrdinalIgnoreCase)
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
        var results = new ProductsResultsViewModel(
            BuildBasePageUrl(),
            normalizedQuery,
            rows);

        Table = new TableFrameModel
        {
            FormAction = results.FormAction,
            Query = results.Query,
            Page = page,
            PageSizeOptions = QueryOptions.AllowedPageSizes,
            SearchPlaceholder = "Search products",
            SearchAriaLabel = "Search products",
            StatusText = page.BuildStatusText("products"),
            ResultsPartialName = "_ProductsResults",
            ResultsModel = results
        };
    }

    private string BuildBasePageUrl()
    {
        return Url.Page("./Index") ?? "/Products";
    }

    private static IReadOnlyList<ProductRow> BuildCatalog()
    {
        var categories = new[]
        {
            "Analytics",
            "Automation",
            "Collaboration",
            "Commerce",
            "Infrastructure",
            "Security"
        };
        var prefixes = new[]
        {
            "Atlas",
            "Beacon",
            "Canvas",
            "Drift",
            "Flux",
            "Harbor",
            "Orbit",
            "Signal",
            "Summit",
            "Vector",
            "Vista",
            "Wave"
        };

        var rows = new List<ProductRow>();
        var id = 1;
        foreach (var category in categories)
        {
            foreach (var prefix in prefixes)
            {
                var price = 19m + (id * 3.75m);
                var stock = 5 + ((id * 7) % 180);
                var sku = $"{category[..3].ToUpperInvariant()}-{id:000}";
                rows.Add(new ProductRow(id, sku, $"{prefix} {category}", category, price, stock));
                id++;
            }
        }

        return rows;
    }

    public sealed record ProductRow(
        int Id,
        string Sku,
        string Name,
        string Category,
        decimal Price,
        int Stock);

    public sealed class ProductsResultsViewModel
    {
        public ProductsResultsViewModel(
            string formAction,
            TableQueryState query,
            IReadOnlyList<ProductRow> rows)
        {
            FormAction = formAction;
            Query = query;
            Rows = rows;
        }

        public string FormAction { get; }
        public IReadOnlyList<ProductRow> Rows { get; }
        public TableQueryState Query { get; }
    }

    private static TableFrameModel EmptyTable()
    {
        var query = new TableQueryState(string.Empty, "name", TableSortDirections.Ascending, 1, 25);
        var page = new TablePage(1, 25, 0);
        var results = new ProductsResultsViewModel("/Products", query, []);

        return new TableFrameModel
        {
            FormAction = results.FormAction,
            Query = results.Query,
            Page = page,
            PageSizeOptions = QueryOptions.AllowedPageSizes,
            SearchPlaceholder = "Search products",
            SearchAriaLabel = "Search products",
            StatusText = page.BuildStatusText("products"),
            ResultsPartialName = "_ProductsResults",
            ResultsModel = results
        };
    }
}
