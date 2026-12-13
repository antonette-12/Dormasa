document.addEventListener("DOMContentLoaded", function () {
    const ratingDescriptions = {
        1: "1 out of 5 · Poor",
        2: "2 out of 5 · Needs work",
        3: "3 out of 5 · Average",
        4: "4 out of 5 · Very good",
        5: "5 out of 5 · Excellent"
    };

    const ratingInput = document.getElementById("ratingValueInput");
    const starBtns = document.querySelectorAll(".star-pick-btn");
    const starCaption = document.getElementById("starLiveCaption");

    function renderStars(selectedRating) {
        starBtns.forEach(function (btn) {
            const val = parseInt(btn.getAttribute("data-star") || "0", 10);
            const filledSvg = btn.querySelector(".star-filled");
            const emptySvg = btn.querySelector(".star-empty");
            const active = val <= selectedRating;

            if (filledSvg && emptySvg) {
                filledSvg.classList.toggle("d-none", !active);
                emptySvg.classList.toggle("d-none", active);
            }
        });

        if (starCaption && ratingDescriptions[selectedRating]) {
            starCaption.textContent = ratingDescriptions[selectedRating];
        }
    }

    if (ratingInput && starBtns.length > 0) {
        let currentRating = parseInt(ratingInput.value || "4", 10);
        if (isNaN(currentRating) || currentRating < 1 || currentRating > 5) {
            currentRating = 4;
        }
        renderStars(currentRating);

        starBtns.forEach(function (btn) {
            const starVal = parseInt(btn.getAttribute("data-star") || "4", 10);

            btn.addEventListener("click", function () {
                currentRating = starVal;
                ratingInput.value = String(currentRating);
                renderStars(currentRating);
            });

            btn.addEventListener("mouseenter", function () {
                renderStars(starVal);
            });

            btn.addEventListener("mouseleave", function () {
                renderStars(currentRating);
            });
        });
    }

    const chipInputs = document.querySelectorAll(".standout-chip-input");
    chipInputs.forEach(function (input) {
        input.addEventListener("change", function () {
            const label = input.closest(".standout-chip");
            if (label) {
                label.classList.toggle("is-selected", input.checked);
            }
        });
    });

    const commentInput = document.getElementById("reviewCommentInput");
    const charCounter = document.getElementById("charCounterText");
    const minCharWarning = document.getElementById("minCharWarning");
    const reviewForm = document.getElementById("writeReviewForm");
    let attemptedSubmit = commentInput ? commentInput.getAttribute("data-has-server-error") === "true" : false;

    function syncCommentState() {
        if (!commentInput) return;
        const rawLen = commentInput.value.length;
        const trimmedLen = commentInput.value.trim().length;

        if (charCounter) {
            charCounter.textContent = rawLen + "/500";
        }

        const tooShort = (trimmedLen > 0 && trimmedLen < 20) || (attemptedSubmit && trimmedLen < 20);
        commentInput.classList.toggle("is-invalid-len", tooShort);
        if (minCharWarning) {
            minCharWarning.classList.toggle("d-none", !tooShort);
        }
    }

    if (commentInput) {
        commentInput.addEventListener("input", syncCommentState);
        syncCommentState();
    }

    if (reviewForm && commentInput) {
        reviewForm.addEventListener("submit", function (e) {
            attemptedSubmit = true;
            if (commentInput.value.trim().length < 20) {
                e.preventDefault();
                syncCommentState();
                commentInput.focus();
            }
        });
    }
});