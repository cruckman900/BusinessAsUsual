using BusinessAsUsual.Admin.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace BusinessAsUsual.Admin.Components
{
    /// <summary>
    /// Component that renders a feature-rich data grid: global search, per-column filtering,
    /// multi-column sorting, hideable columns, pagination, and customizable row actions. Mirrors
    /// the capabilities of the Blazor <c>CustomDataGrid</c> component (search/filter/sort/hide)
    /// for use in the Admin MVC project's plain Razor views.
    /// </summary>
    public class LegacyDataGridViewComponent : ViewComponent
    {
        /// <summary>
        /// Invokes the LegacyDataGridViewComponent to render a data grid.
        /// </summary>
        /// <param name="model">The row data to render. Each item's public properties become columns.</param>
        /// <param name="gridId">A unique DOM id for this grid instance (required when multiple grids appear on one page).</param>
        /// <param name="rowActions">Name of a global JS function (e.g. <c>globalThis.renderInventoryActions</c>) invoked per-row to render the Actions cell HTML. Pass empty to omit the Actions column.</param>
        /// <param name="title">Optional title displayed in the grid's toolbar.</param>
        /// <param name="showSearch">Whether to show the global quick-search box. Defaults to true.</param>
        /// <param name="showColumnFilters">Whether to show a per-column filter row below the headers. Defaults to true.</param>
        /// <param name="hideableColumns">Whether to show a column-visibility toggle menu. Defaults to true.</param>
        /// <param name="striped">Whether to render alternating row stripes. Defaults to true.</param>
        /// <param name="hover">Whether to highlight rows on hover. Defaults to true.</param>
        /// <param name="bordered">Whether to render cell borders. Defaults to false.</param>
        /// <param name="defaultHiddenColumns">Column keys that should be hidden by default (still usable by row actions). Useful for data needed by <paramref name="rowActions"/> but not meant for display.</param>
        /// <param name="cellRenderers">Optional map of column key -> global JS function name (e.g. <c>renderSeverityBadge</c>) invoked as <c>fn(value, row)</c> to render that column's cell HTML instead of plain escaped text.</param>
        /// <returns>The rendered grid view component result.</returns>
        public Task<IViewComponentResult> InvokeAsync(
            IEnumerable<object> model,
            string gridId,
            string rowActions = "",
            string title = "",
            bool showSearch = true,
            bool showColumnFilters = true,
            bool hideableColumns = true,
            bool striped = true,
            bool hover = true,
            bool bordered = false,
            IEnumerable<string>? defaultHiddenColumns = null,
            Dictionary<string, string>? cellRenderers = null)
        {
            ViewData["GridId"] = gridId;
            ViewData["RowActions"] = rowActions;
            ViewData["Title"] = title;
            ViewData["ShowSearch"] = showSearch;
            ViewData["ShowColumnFilters"] = showColumnFilters;
            ViewData["HideableColumns"] = hideableColumns;
            ViewData["Striped"] = striped;
            ViewData["Hover"] = hover;
            ViewData["Bordered"] = bordered;
            ViewData["DefaultHiddenColumns"] = defaultHiddenColumns ?? Enumerable.Empty<string>();
            ViewData["CellRenderers"] = cellRenderers ?? new Dictionary<string, string>();
            return Task.FromResult<IViewComponentResult>(View(model)); // Renders Views/Shared/Components/LegacyDataGrid/Default.cshtml
        }
    }
}