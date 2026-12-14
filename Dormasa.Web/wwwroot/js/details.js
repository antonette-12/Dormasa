document.addEventListener("DOMContentLoaded", function () {
    const antiForgeryInput = document.querySelector("#detailsAntiForgery input[name='__RequestVerificationToken']");
    const token = antiForgeryInput ? antiForgeryInput.value : "";

    const reviewSortSelect = document.getElementById("reviewSortSelect");
    const reviewSortForm = document.getElementById("reviewSortForm");
    if (reviewSortSelect && reviewSortForm) {
        reviewSortSelect.addEventListener("change", function () {
            reviewSortForm.submit();
        });
    }

    const saveBtn = document.getElementById("detailSaveBtn");
    const saveBtnLabel = document.getElementById("detailSaveLabel");
    if (saveBtn) {
        saveBtn.addEventListener("click", async function () {
            const isAuth = saveBtn.getAttribute("data-authenticated") === "true";
            if (!isAuth) {
                window.location.href = "/Account/Login";
                return;
            }

            const id = saveBtn.getAttribute("data-id") || "";
            const body = new URLSearchParams();
            body.append("accommodationId", id);

            try {
                const res = await fetch("/Home/ToggleSave", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "RequestVerificationToken": token
                    },
                    body: body.toString()
                });

                if (res.ok) {
                    const data = await res.json();
                    const saved = Boolean(data.saved);
                    saveBtn.classList.toggle("is-saved", saved);
                    if (saveBtnLabel) {
                        saveBtnLabel.textContent = saved ? "Saved" : "Save";
                    }
                }
            } catch {
                // Ignore transient errors
            }
        });
    }

    const storageKey = "dormasa_compare_ids";
    const maxCompareItems = 3;
    const compareBtn = document.getElementById("detailCompareBtn");
    const compareLabel = document.getElementById("detailCompareLabel");
    const navCompareLink = document.getElementById("navCompareLink");

    function readCompareIds() {
        try {
            const raw = localStorage.getItem(storageKey);
            const parsed = raw ? JSON.parse(raw) : [];
            return Array.isArray(parsed) ? parsed.slice(0, maxCompareItems) : [];
        } catch {
            return [];
        }
    }

    if (compareBtn) {
        const listingId = parseInt(compareBtn.getAttribute("data-id") || "0", 10);

        function syncCompareState() {
            const ids = readCompareIds();
            const added = ids.includes(listingId);
            compareBtn.classList.toggle("is-compared", added);
            if (compareLabel) {
                compareLabel.textContent = added ? "Added" : "Compare";
            }
            if (navCompareLink) {
                navCompareLink.href = ids.length > 0
                    ? "/Compare?ids=" + ids.join(",")
                    : "/Compare";
            }
        }

        compareBtn.addEventListener("click", function () {
            let ids = readCompareIds();
            if (ids.includes(listingId)) {
                ids = ids.filter(function (x) { return x !== listingId; });
            } else {
                if (ids.length >= maxCompareItems) {
                    alert("You can compare up to 3 places at a time.");
                    return;
                }
                ids.push(listingId);
            }
            localStorage.setItem(storageKey, JSON.stringify(ids));
            syncCompareState();
        });

        syncCompareState();
    }

    const helpfulBtns = document.querySelectorAll(".btn-helpful-vote");
    helpfulBtns.forEach(function (btn) {
        btn.addEventListener("click", async function () {
            if (btn.classList.contains("is-voted")) {
                return;
            }

            const reviewId = btn.getAttribute("data-review-id") || "";
            const countEl = btn.querySelector(".helpful-count");
            const body = new URLSearchParams();
            body.append("reviewId", reviewId);

            try {
                const res = await fetch("/Listings/MarkHelpful", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "RequestVerificationToken": token
                    },
                    body: body.toString()
                });

                if (res.ok) {
                    const data = await res.json();
                    btn.classList.add("is-voted");
                    if (countEl && typeof data.helpfulCount === "number") {
                        countEl.textContent = String(data.helpfulCount);
                    }
                }
            } catch {
                // Ignore transient errors
            }
        });
    });
});