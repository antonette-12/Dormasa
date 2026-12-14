document.addEventListener("DOMContentLoaded", function () {
    const sortSelect = document.getElementById("sortBySelect");
    const hiddenSort = document.getElementById("hiddenSortBy");
    const filterForm = document.getElementById("browseFilterForm");

    if (sortSelect && hiddenSort && filterForm) {
        sortSelect.addEventListener("change", function () {
            hiddenSort.value = sortSelect.value;
            filterForm.submit();
        });
    }

    const minInput = document.getElementById("minBudgetInput");
    const maxInput = document.getElementById("maxBudgetInput");
    const minSlider = document.getElementById("minBudgetSlider");
    const maxSlider = document.getElementById("maxBudgetSlider");
    const rangeFill = document.getElementById("budgetRangeFill");

    function updateRangeBar() {
        if (!minSlider || !maxSlider || !rangeFill) return;
        const minLimit = parseFloat(minSlider.min);
        const maxLimit = parseFloat(maxSlider.max);
        let low = parseFloat(minSlider.value);
        let high = parseFloat(maxSlider.value);

        if (low > high) {
            const temp = low;
            low = high;
            high = temp;
        }

        const startPct = ((low - minLimit) / (maxLimit - minLimit)) * 100;
        const endPct = ((high - minLimit) / (maxLimit - minLimit)) * 100;

        rangeFill.style.left = startPct + "%";
        rangeFill.style.width = Math.max(0, endPct - startPct) + "%";
    }

    if (minSlider && maxSlider && minInput && maxInput) {
        minSlider.addEventListener("input", function () {
            if (parseInt(minSlider.value, 10) > parseInt(maxSlider.value, 10)) {
                minSlider.value = maxSlider.value;
            }
            minInput.value = minSlider.value;
            updateRangeBar();
        });

        maxSlider.addEventListener("input", function () {
            if (parseInt(maxSlider.value, 10) < parseInt(minSlider.value, 10)) {
                maxSlider.value = minSlider.value;
            }
            maxInput.value = maxSlider.value;
            updateRangeBar();
        });

        minInput.addEventListener("input", function () {
            const val = parseInt(minInput.value, 10);
            if (!isNaN(val)) {
                minSlider.value = Math.max(parseInt(minSlider.min, 10), Math.min(val, parseInt(maxSlider.value, 10)));
                updateRangeBar();
            }
        });

        maxInput.addEventListener("input", function () {
            const val = parseInt(maxInput.value, 10);
            if (!isNaN(val)) {
                maxSlider.value = Math.min(parseInt(maxSlider.max, 10), Math.max(val, parseInt(minSlider.value, 10)));
                updateRangeBar();
            }
        });

        updateRangeBar();
    }

    const storageKey = "dormasa_compare_ids";
    const maxCompareItems = 3;
    const compareBoxes = document.querySelectorAll(".compare-card-checkbox");
    const compareCountEl = document.getElementById("compareCountText");
    const compareBtnTop = document.getElementById("compareCountBtn");
    const navCompareLink = document.getElementById("navCompareLink");

    function getCompareIds() {
        try {
            const raw = localStorage.getItem(storageKey);
            const parsed = raw ? JSON.parse(raw) : [];
            return Array.isArray(parsed) ? parsed.slice(0, maxCompareItems) : [];
        } catch {
            return [];
        }
    }

    function syncNavCompareHref(ids) {
        if (!navCompareLink) return;
        navCompareLink.href = ids.length > 0
            ? "/Compare?ids=" + ids.join(",")
            : "/Compare";
    }

    function saveCompareIds(ids) {
        const capped = ids.slice(0, maxCompareItems);
        localStorage.setItem(storageKey, JSON.stringify(capped));
        if (compareCountEl) {
            compareCountEl.textContent = String(capped.length);
        }
        syncNavCompareHref(capped);
    }

    let selectedIds = getCompareIds();
    compareBoxes.forEach(function (box) {
        const id = parseInt(box.getAttribute("data-id") || "0", 10);
        box.checked = selectedIds.includes(id);

        box.addEventListener("change", function () {
            selectedIds = getCompareIds();
            if (box.checked) {
                if (!selectedIds.includes(id)) {
                    if (selectedIds.length >= maxCompareItems) {
                        box.checked = false;
                        alert("You can compare up to 3 places at a time.");
                        return;
                    }
                    selectedIds.push(id);
                }
            } else {
                selectedIds = selectedIds.filter(function (item) { return item !== id; });
            }
            saveCompareIds(selectedIds);
        });
    });

    saveCompareIds(selectedIds);

    if (compareBtnTop) {
        compareBtnTop.addEventListener("click", function () {
            const ids = getCompareIds();
            window.location.href = ids.length > 0
                ? "/Compare?ids=" + ids.join(",")
                : "/Compare";
        });
    }

    const heartButtons = document.querySelectorAll(".btn-save-heart");
    const antiForgeryInput = document.querySelector("#antiForgeryHolder input[name='__RequestVerificationToken']");

    heartButtons.forEach(function (btn) {
        btn.addEventListener("click", async function () {
            const isAuth = btn.getAttribute("data-authenticated") === "true";
            if (!isAuth) {
                window.location.href = "/Account/Login";
                return;
            }

            const accommodationId = btn.getAttribute("data-id");
            const token = antiForgeryInput ? antiForgeryInput.value : "";

            try {
                const body = new URLSearchParams();
                body.append("accommodationId", accommodationId || "");

                const response = await fetch("/Home/ToggleSave", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "RequestVerificationToken": token
                    },
                    body: body.toString()
                });

                if (response.ok) {
                    const data = await response.json();
                    btn.classList.toggle("is-saved", Boolean(data.saved));
                }
            } catch {
                // Ignore transient network errors
            }
        });
    });
});