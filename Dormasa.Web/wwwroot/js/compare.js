document.addEventListener("DOMContentLoaded", function () {
    const storageKey = "dormasa_compare_ids";
    const rootEl = document.getElementById("compareWorkspace");
    const navCompareLink = document.getElementById("navCompareLink");

    function readStoredIds() {
        try {
            const raw = localStorage.getItem(storageKey);
            const parsed = raw ? JSON.parse(raw) : [];
            return Array.isArray(parsed) ? parsed.slice(0, 3) : [];
        } catch {
            return [];
        }
    }

    function writeStoredIds(ids) {
        localStorage.setItem(storageKey, JSON.stringify(ids));
        if (navCompareLink) {
            navCompareLink.href = ids.length > 0
                ? "/Compare?ids=" + ids.join(",")
                : "/Compare";
        }
    }

    if (!rootEl) return;

    const currentIdsAttr = rootEl.getAttribute("data-current-ids") || "";
    const usedDefaults = rootEl.getAttribute("data-used-defaults") === "true";
    const currentIds = currentIdsAttr
        ? currentIdsAttr.split(",").map(function (x) { return parseInt(x, 10); }).filter(function (n) { return n > 0; })
        : [];

    if (usedDefaults) {
        const stored = readStoredIds();
        if (stored.length > 0 && stored.join(",") !== currentIds.join(",")) {
            window.location.replace("/Compare?ids=" + stored.join(","));
            return;
        }
    }

    writeStoredIds(currentIds);

    document.querySelectorAll(".btn-remove-compare").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const removeId = parseInt(btn.getAttribute("data-remove-id") || "0", 10);
            const remaining = currentIds.filter(function (id) { return id !== removeId; });
            writeStoredIds(remaining);

            const diffToggle = document.getElementById("showOnlyDiffToggle");
            const diffFlag = !diffToggle || diffToggle.checked ? "true" : "false";

            if (remaining.length === 0) {
                window.location.href = "/Compare?empty=true&diff=" + diffFlag;
            } else {
                window.location.href = "/Compare?ids=" + remaining.join(",") + "&diff=" + diffFlag;
            }
        });
    });

    const diffToggle = document.getElementById("showOnlyDiffToggle");
    const summaryNote = document.getElementById("amenitiesSummaryNote");

    function applyDifferenceFilter() {
        if (!diffToggle) return;
        const onlyDiff = diffToggle.checked;

        document.querySelectorAll(".compare-filterable-row").forEach(function (row) {
            const hasDiff = row.getAttribute("data-has-diff") === "true";
            row.style.display = (onlyDiff && !hasDiff && currentIds.length >= 2) ? "none" : "";
        });

        if (summaryNote) {
            const hiddenSummary = summaryNote.getAttribute("data-hidden-text") || "";
            const allSummary = "Showing all amenities across selected places.";
            summaryNote.textContent = (onlyDiff && hiddenSummary) ? hiddenSummary : allSummary;
        }
    }

    if (diffToggle) {
        diffToggle.addEventListener("change", applyDifferenceFilter);
        applyDifferenceFilter();
    }
});