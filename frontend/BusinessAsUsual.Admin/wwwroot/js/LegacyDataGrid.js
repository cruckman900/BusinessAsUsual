// LegacyDataGrid.js
// Feature-rich reusable grid for Admin Razor views: global search, per-column filters,
// multi-column sort (shift-click a header to add a secondary sort key), hideable columns,
// pagination, and customizable row actions. Mirrors the capability set of the Web project's
// Blazor CustomDataGrid (search / filter / sort / hide) for use in plain Razor MVC views.

(function () {
    const gridStates = {};

    function escapeHtml(value) {
        if (value === null || value === undefined) return "";
        return String(value)
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#39;");
    }

    function displayName(state, col) {
        return state.displayNames[col] || state.displayNames[col.toLowerCase()] || col;
    }

    function applyFiltersAndSearch(state) {
        const { data, columns, searchTerm, columnFilters } = state;
        const term = (searchTerm || "").trim().toLowerCase();

        let filtered = data;

        if (term) {
            filtered = filtered.filter((row) =>
                columns.some((col) => {
                    if (state.hiddenColumns.has(col)) return false;
                    const value = row[col];
                    return value !== null && value !== undefined &&
                        String(value).toLowerCase().includes(term);
                })
            );
        }

        const activeFilters = Object.entries(columnFilters || {}).filter(([, v]) => v && v.trim());
        if (activeFilters.length) {
            filtered = filtered.filter((row) =>
                activeFilters.every(([col, val]) => {
                    const value = row[col];
                    return value !== null && value !== undefined &&
                        String(value).toLowerCase().includes(val.trim().toLowerCase());
                })
            );
        }

        if (state.sortColumns.length) {
            filtered = [...filtered].sort((a, b) => {
                for (const { column, direction } of state.sortColumns) {
                    const av = a[column];
                    const bv = b[column];
                    let cmp = 0;
                    if (av === bv) cmp = 0;
                    else if (av === null || av === undefined) cmp = -1;
                    else if (bv === null || bv === undefined) cmp = 1;
                    else if (!isNaN(av) && !isNaN(bv) && av !== "" && bv !== "") cmp = Number(av) - Number(bv);
                    else cmp = String(av).localeCompare(String(bv));
                    if (cmp !== 0) return direction === "asc" ? cmp : -cmp;
                }
                return 0;
            });
        }

        state.filteredData = filtered;
        const totalPages = Math.max(1, Math.ceil(filtered.length / state.pageSize));
        if (state.currentPage > totalPages - 1) {
            state.currentPage = totalPages - 1;
        }
    }

    function csvEscape(value) {
        const str = value === null || value === undefined ? "" : String(value);
        if (/[",\n]/.test(str)) {
            return `"${str.replaceAll('"', '""')}"`;
        }
        return str;
    }

    function exportToCsv(state) {
        const visibleColumns = state.columns.filter((c) => !state.hiddenColumns.has(c));
        const headerRow = visibleColumns.map((col) => csvEscape(displayName(state, col))).join(",");
        const dataRows = state.filteredData.map((row) =>
            visibleColumns.map((col) => csvEscape(row[col])).join(",")
        );
        const csvContent = [headerRow, ...dataRows].join("\r\n");

        const blob = new Blob([csvContent], { type: "text/csv;charset=utf-8;" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = `${state.gridId}-export.csv`;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        URL.revokeObjectURL(url);
    }

    function renderToolbar(state) {
        const container = document.getElementById(state.gridId);
        const searchInput = container.querySelector(".grid-search");
        if (searchInput) {
            searchInput.value = state.searchTerm;
            searchInput.oninput = (e) => {
                state.searchTerm = e.target.value;
                state.currentPage = 0;
                renderGrid(state.gridId);
            };
        }

        const exportBtn = container.querySelector(".grid-export-btn");
        if (exportBtn) {
            exportBtn.onclick = () => exportToCsv(state);
        }

        const toggleBtn = container.querySelector(".grid-column-toggle-btn");
        const menu = container.querySelector(".grid-column-menu");
        if (toggleBtn && menu) {
            toggleBtn.onclick = (e) => {
                e.stopPropagation();
                menu.classList.toggle("open");
            };
            menu.innerHTML = state.columns.map((col) => {
                const label = displayName(state, col);
                const checked = state.hiddenColumns.has(col) ? "" : "checked";
                return `<label class="grid-column-menu-item">
                    <input type="checkbox" data-col="${escapeHtml(col)}" ${checked} /> ${escapeHtml(label)}
                </label>`;
            }).join("");
            menu.querySelectorAll("input[type=checkbox]").forEach((cb) => {
                cb.onchange = (e) => {
                    const col = e.target.getAttribute("data-col");
                    if (e.target.checked) state.hiddenColumns.delete(col);
                    else state.hiddenColumns.add(col);
                    renderGrid(state.gridId);
                };
            });
            if (!state.docClickBound) {
                document.addEventListener("click", (e) => {
                    if (!toggleBtn.contains(e.target) && !menu.contains(e.target)) {
                        menu.classList.remove("open");
                    }
                });
                state.docClickBound = true;
            }
        }
    }

    function renderHeaders(state) {
        const container = document.getElementById(state.gridId);
        const thead = container.querySelector("thead");
        const visibleColumns = state.columns.filter((c) => !state.hiddenColumns.has(c));

        const headerCells = visibleColumns.map((col) => {
            const label = displayName(state, col);
            const sortIndex = state.sortColumns.findIndex((s) => s.column === col);
            const sortEntry = sortIndex >= 0 ? state.sortColumns[sortIndex] : null;
            const indicator = sortEntry
                ? (sortEntry.direction === "asc" ? " \u25B2" : " \u25BC") +
                  (state.sortColumns.length > 1 ? `<sup>${sortIndex + 1}</sup>` : "")
                : "";
            return `<th data-col="${escapeHtml(col)}" class="sortable grid-sortable">${escapeHtml(label)}${indicator}</th>`;
        }).join("");

        const actionsHeader = state.rowActionsFn ? "<th>Actions</th>" : "";

        const filterCells = state.showColumnFilters
            ? visibleColumns.map((col) =>
                `<th><input type="text" class="grid-col-filter form-control form-control-sm" data-col="${escapeHtml(col)}" value="${escapeHtml(state.columnFilters[col] || "")}" placeholder="Filter..." /></th>`
              ).join("") + (state.rowActionsFn ? "<th></th>" : "")
            : "";

        thead.innerHTML = `<tr>${headerCells}${actionsHeader}</tr>` +
            (state.showColumnFilters ? `<tr class="grid-filter-row">${filterCells}</tr>` : "");

        thead.querySelectorAll("th.grid-sortable").forEach((th) => {
            th.addEventListener("click", (e) => {
                const col = th.getAttribute("data-col");
                const existingIndex = state.sortColumns.findIndex((s) => s.column === col);
                if (e.shiftKey) {
                    if (existingIndex >= 0) {
                        state.sortColumns[existingIndex].direction =
                            state.sortColumns[existingIndex].direction === "asc" ? "desc" : "asc";
                    } else {
                        state.sortColumns.push({ column: col, direction: "asc" });
                    }
                } else {
                    if (existingIndex === 0 && state.sortColumns.length === 1) {
                        state.sortColumns[0].direction = state.sortColumns[0].direction === "asc" ? "desc" : "asc";
                    } else {
                        state.sortColumns = [{ column: col, direction: "asc" }];
                    }
                }
                renderGrid(state.gridId);
            });
        });

        thead.querySelectorAll(".grid-col-filter").forEach((input) => {
            input.addEventListener("click", (e) => e.stopPropagation());
            input.addEventListener("input", (e) => {
                const col = e.target.getAttribute("data-col");
                state.columnFilters[col] = e.target.value;
                state.currentPage = 0;
                renderGrid(state.gridId);
            });
        });
    }

    function renderRows(state) {
        const container = document.getElementById(state.gridId);
        const tbody = container.querySelector("tbody");
        const visibleColumns = state.columns.filter((c) => !state.hiddenColumns.has(c));

        const start = state.currentPage * state.pageSize;
        const pageRows = state.filteredData.slice(start, start + state.pageSize);

        if (pageRows.length === 0) {
            const colspan = visibleColumns.length + (state.rowActionsFn ? 1 : 0);
            tbody.innerHTML = `<tr><td colspan="${colspan}" class="grid-empty">No records found.</td></tr>`;
            return;
        }

        tbody.innerHTML = pageRows.map((row) => {
            const cells = visibleColumns.map((col) => {
                const renderer = state.cellRenderers[col];
                const content = typeof renderer === "function" ? renderer(row[col], row) : escapeHtml(row[col]);
                return `<td>${content}</td>`;
            }).join("");
            const actionsCell = state.rowActionsFn
                ? `<td class="grid-actions-cell">${typeof globalThis[state.rowActionsFn] === "function" ? globalThis[state.rowActionsFn](row) : ""}</td>`
                : "";
            return `<tr>${cells}${actionsCell}</tr>`;
        }).join("");
    }

    function renderPagination(state) {
        const container = document.getElementById(state.gridId);
        const totalRows = state.filteredData.length;
        const totalPages = Math.max(1, Math.ceil(totalRows / state.pageSize));
        const pageInfo = container.querySelector(".grid-page-info");
        const prevBtn = container.querySelector(".grid-prev");
        const nextBtn = container.querySelector(".grid-next");

        if (pageInfo) {
            pageInfo.textContent = totalRows === 0
                ? "0 of 0"
                : `Page ${state.currentPage + 1} of ${totalPages} (${totalRows} rows)`;
        }
        if (prevBtn) {
            prevBtn.disabled = state.currentPage === 0;
            prevBtn.onclick = () => {
                if (state.currentPage > 0) {
                    state.currentPage--;
                    renderGrid(state.gridId);
                }
            };
        }
        if (nextBtn) {
            nextBtn.disabled = state.currentPage >= totalPages - 1;
            nextBtn.onclick = () => {
                if (state.currentPage < totalPages - 1) {
                    state.currentPage++;
                    renderGrid(state.gridId);
                }
            };
        }
    }

    function renderGrid(gridId) {
        const state = gridStates[gridId];
        if (!state) return;
        applyFiltersAndSearch(state);
        renderToolbar(state);
        renderHeaders(state);
        renderRows(state);
        renderPagination(state);
    }

    /**
     * Initializes a LegacyDataGrid instance.
     * @param {string} gridId - unique DOM id of the grid container.
     * @param {object[]} data - row data; each item's own enumerable keys become columns.
     * @param {string} rowActionsFnName - name of a global function(row) => htmlString rendering the Actions cell. Empty to omit.
     * @param {object} columnDisplayNames - map of column key (any case) -> display label.
     * @param {object} [options] - { showSearch, showColumnFilters, hideableColumns }
     */
    globalThis.initLegacyDataGrid = function (gridId, data, rowActionsFnName, columnDisplayNames, options) {
        options = options || {};
        const rows = data || [];
        const columns = rows.length > 0 ? Object.keys(rows[0]) : [];

        const state = {
            gridId,
            data: rows,
            filteredData: rows,
            columns,
            displayNames: columnDisplayNames || {},
            rowActionsFn: rowActionsFnName || "",
            searchTerm: "",
            columnFilters: {},
            sortColumns: [],
            hiddenColumns: new Set(),
            currentPage: 0,
            pageSize: 10,
            showColumnFilters: options.showColumnFilters !== false,
            docClickBound: false,
            cellRenderers: {},
        };

        (options.defaultHiddenColumns || []).forEach((col) => state.hiddenColumns.add(col));

        // cellRenderers: map of column name -> global function name, e.g. { Severity: "renderSeverityBadge" }.
        // The named global function(value, row) should return an HTML string for that cell.
        Object.entries(options.cellRenderers || {}).forEach(([col, fnName]) => {
            if (typeof globalThis[fnName] === "function") {
                state.cellRenderers[col] = globalThis[fnName];
            }
        });

        gridStates[gridId] = state;

        const container = document.getElementById(gridId);
        if (!container) return;

        const pageSizeSelect = container.querySelector(".grid-page-size");
        if (pageSizeSelect) {
            pageSizeSelect.value = String(state.pageSize);
            pageSizeSelect.addEventListener("change", () => {
                state.pageSize = parseInt(pageSizeSelect.value, 10) || 10;
                state.currentPage = 0;
                renderGrid(gridId);
            });
        }

        renderGrid(gridId);
    };
})();