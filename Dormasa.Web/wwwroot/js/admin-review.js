(function () {
    const checkInputs = Array.from(document.querySelectorAll(".review-check-input"));
    const approveBtn = document.getElementById("btnApproveDecision");
    const approveHelper = document.getElementById("approveHelperCaption");
    const approveLockSvg = document.getElementById("approveLockIcon");

    function syncApproveGate() {
        if (!approveBtn || checkInputs.length === 0) return;

        const allChecked = checkInputs.every(function (cb) {
            return cb.checked;
        });

        approveBtn.disabled = !allChecked;

        if (approveHelper) {
            approveHelper.textContent = allChecked
                ? "All four checks verified. Ready to approve."
                : "Complete all four checks to approve.";
        }

        if (approveLockSvg) {
            approveLockSvg.style.display = allChecked ? "none" : "inline-block";
        }
    }

    checkInputs.forEach(function (cb) {
        cb.addEventListener("change", syncApproveGate);
    });

    syncApproveGate();

    const transformState = {};

    function applyTransform(targetId) {
        const el = document.getElementById(targetId);
        if (!el) return;

        const state = transformState[targetId] || { rotate: 0, zoom: 1 };
        el.style.transform = "rotate(" + state.rotate + "deg) scale(" + state.zoom + ")";
    }

    document.querySelectorAll("[data-rotate-target]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const targetId = btn.getAttribute("data-rotate-target");
            if (!targetId) return;

            if (!transformState[targetId]) {
                transformState[targetId] = { rotate: 0, zoom: 1 };
            }

            transformState[targetId].rotate = (transformState[targetId].rotate + 90) % 360;
            applyTransform(targetId);
        });
    });

    document.querySelectorAll("[data-zoom-target]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const targetId = btn.getAttribute("data-zoom-target");
            if (!targetId) return;

            if (!transformState[targetId]) {
                transformState[targetId] = { rotate: 0, zoom: 1 };
            }

            const zoomed = transformState[targetId].zoom > 1;
            transformState[targetId].zoom = zoomed ? 1 : 1.65;
            btn.classList.toggle("is-zoomed", !zoomed);
            applyTransform(targetId);
        });
    });
})();