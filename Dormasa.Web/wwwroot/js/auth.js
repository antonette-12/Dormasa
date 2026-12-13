document.addEventListener("DOMContentLoaded", function () {
    const toggleBtn = document.getElementById("togglePasswordBtn");
    const passwordInput = document.getElementById("passwordInput");
    const eyeOpenIcon = document.getElementById("eyeOpenIcon");
    const eyeClosedIcon = document.getElementById("eyeClosedIcon");

    if (!toggleBtn || !passwordInput) {
        return;
    }

    toggleBtn.addEventListener("click", function () {
        const isHidden = passwordInput.getAttribute("type") === "password";
        passwordInput.setAttribute("type", isHidden ? "text" : "password");
        toggleBtn.setAttribute("aria-label", isHidden ? "Hide password" : "Show password");

        if (eyeOpenIcon && eyeClosedIcon) {
            eyeOpenIcon.classList.toggle("d-none", isHidden);
            eyeClosedIcon.classList.toggle("d-none", !isHidden);
        }
    });
});