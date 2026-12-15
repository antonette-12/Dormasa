document.addEventListener("DOMContentLoaded", function () {
    const sortSelect = document.getElementById("savedSortSelect");
    const sortForm = document.getElementById("savedSortForm");

    if (sortSelect && sortForm) {
        sortSelect.addEventListener("change", function () {
            sortForm.submit();
        });
    }

    const removeButtons = document.querySelectorAll(".btn-saved-remove");
    const antiForgeryInput = document.querySelector("#savedAntiForgery input[name='__RequestVerificationToken']");
    const token = antiForgeryInput ? antiForgeryInput.value : "";

    removeButtons.forEach(function (btn) {
        btn.addEventListener("click", async function () {
            const accommodationId = btn.getAttribute("data-id") || "";
            if (!accommodationId) {
                return;
            }

            btn.disabled = true;

            try {
                const body = new URLSearchParams();
                body.append("accommodationId", accommodationId);

                const response = await fetch("/Saved/Remove", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "RequestVerificationToken": token
                    },
                    body: body.toString()
                });

                if (response.ok) {
                    window.location.reload();
                } else {
                    btn.disabled = false;
                }
            } catch {
                btn.disabled = false;
            }
        });
    });
});