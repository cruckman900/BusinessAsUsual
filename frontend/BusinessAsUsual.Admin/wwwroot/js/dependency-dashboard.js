// Dependency & Vulnerability Dashboard client behavior.
// Wires up the "Rescan Now" button to call the rescan API and refresh the
// summary cards / vulnerability table without a full page reload. Search,
// filtering, and sorting for the inventory table are now handled by the
// enhanced LegacyDataGrid itself (see LegacyDataGrid.js); no row actions are
// needed since the dependency graph link is already shown on the repo cards
// above the grid.
(function () {
    const rescanBtn = document.getElementById('dependency-rescan-btn');
    if (rescanBtn) {
        rescanBtn.addEventListener('click', async function () {
            rescanBtn.disabled = true;
            const originalHtml = rescanBtn.innerHTML;
            rescanBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Scanning...';

            try {
                const response = await fetch('/api/dependency/rescan', { method: 'POST' });
                if (!response.ok) {
                    throw new Error(`Rescan failed: ${response.status} ${response.statusText}`);
                }

                // Simplest reliable approach: reload the page so server-rendered
                // summary cards and tables reflect the freshly cached scan result.
                window.location.reload();
            } catch (err) {
                console.error(err);
                alert('Rescan failed. See console for details.');
                rescanBtn.disabled = false;
                rescanBtn.innerHTML = originalHtml;
            }
        });
    }

    function escapeHtml(value) {
        if (value === null || value === undefined) return "";
        return String(value)
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#39;");
    }

    /**
     * Cell renderer for the Severity column of the dependency vulnerability grid: renders a
     * colored badge instead of plain text, matching the styling the original Bootstrap table
     * used (see .severity-badge / .severity-* in LegacyDataGrid.css).
     * @param {string} value - the severity string, e.g. "critical".
     * @returns {string} HTML for the cell.
     */
    globalThis.renderSeverityBadge = function (value) {
        const severity = (value || "low").toLowerCase();
        return `<span class="badge severity-badge severity-${escapeHtml(severity)}">${escapeHtml(severity)}</span>`;
    };

    /**
     * Renders the Actions cell for each row in the dependency vulnerability grid: a "Details"
     * button that opens the shared #vulnerability-detail-modal populated with that row's
     * advisories (looked up from globalThis.__vulnerabilityAdvisories by Repository+Package).
     * @param {{Severity:string, Repository:string, Package:string, Ecosystem:string, CurrentVersion:string, MinimumSafeVersion:string, Advisories:number}} row
     * @returns {string} HTML for the Actions cell.
     */
    globalThis.renderVulnerabilityActions = function (row) {
        return `<button type="button" class="btn btn-sm btn-outline-secondary vulnerability-detail-btn" data-repo="${escapeHtml(row.Repository)}" data-package="${escapeHtml(row.Package)}">Details</button>`;
    };

    document.addEventListener('click', function (e) {
        const btn = e.target.closest('.vulnerability-detail-btn');
        if (!btn) return;

        const repo = btn.getAttribute('data-repo');
        const pkg = btn.getAttribute('data-package');
        const entry = (globalThis.__vulnerabilityAdvisories || []).find(
            (x) => x.RepoName === repo && x.PackageName === pkg
        );

        const modalTitle = document.getElementById('vulnerability-detail-modal-title');
        const modalBody = document.getElementById('vulnerability-detail-modal-body');
        if (!modalTitle || !modalBody) return;

        modalTitle.textContent = `${repo} — ${pkg}`;

        if (!entry || !entry.Advisories || entry.Advisories.length === 0) {
            modalBody.innerHTML = '<p class="mb-0">No advisory details available.</p>';
        } else {
            const items = entry.Advisories.map((adv) => `
                <li class="mb-2">
                    <strong>${escapeHtml(adv.GhsaId)}</strong>${adv.CveId ? ` (${escapeHtml(adv.CveId)})` : ''}
                    — ${escapeHtml(adv.Summary)}
                    (<span class="severity-${escapeHtml(adv.Severity)}">${escapeHtml(adv.Severity)}</span>,
                    range: ${escapeHtml(adv.VulnerableVersionRange)},
                    patched: ${escapeHtml(adv.FirstPatchedVersion || 'none')})
                    &mdash; <a href="${adv.Url}" target="_blank" rel="noopener">view advisory</a>
                </li>
            `).join('');

            const manifestsHtml = entry.ManifestPaths && entry.ManifestPaths.length > 0
                ? `<div class="small text-muted-theme mt-2">Manifests: ${escapeHtml(entry.ManifestPaths.join(', '))}</div>`
                : '';

            modalBody.innerHTML = `<ul class="mb-0 ps-3">${items}</ul>${manifestsHtml}`;
        }

        const modalEl = document.getElementById('vulnerability-detail-modal');
        if (modalEl && globalThis.bootstrap) {
            const modal = globalThis.bootstrap.Modal.getOrCreateInstance(modalEl);
            modal.show();
        }
    });
})();

