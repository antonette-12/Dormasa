document.addEventListener("DOMContentLoaded", function () {
    const toggleBtn = document.getElementById("togglePasswordBtn");
    const passwordInput = document.getElementById("passwordInput");
    const eyeOpenIcon = document.getElementById("eyeOpenIcon");
    const eyeClosedIcon = document.getElementById("eyeClosedIcon");

    if (toggleBtn && passwordInput) {
        toggleBtn.addEventListener("click", function () {
            const isHidden = passwordInput.getAttribute("type") === "password";
            passwordInput.setAttribute("type", isHidden ? "text" : "password");
            toggleBtn.setAttribute("aria-label", isHidden ? "Hide password" : "Show password");

            if (eyeOpenIcon && eyeClosedIcon) {
                eyeOpenIcon.classList.toggle("d-none", isHidden);
                eyeClosedIcon.classList.toggle("d-none", !isHidden);
            }
        });
    }

    const roleInputs = document.querySelectorAll(".role-radio-input");
    const roleCards = document.querySelectorAll(".role-option-card");

    function syncRoleCards() {
        roleCards.forEach(function (card) {
            const radio = card.querySelector(".role-radio-input");
            card.classList.toggle("is-selected", Boolean(radio && radio.checked));
        });
    }

    roleInputs.forEach(function (input) {
        input.addEventListener("change", syncRoleCards);
    });

    if (roleInputs.length > 0) {
        syncRoleCards();
    }
});