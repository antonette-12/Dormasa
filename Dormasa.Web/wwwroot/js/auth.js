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

    const maxBytes = 5 * 1024 * 1024;
    const allowedExt = [".jpg", ".jpeg", ".png", ".pdf"];

    function formatFileSize(bytes) {
        if (bytes >= 1024 * 1024) {
            return (bytes / (1024 * 1024)).toFixed(1) + " MB";
        }
        return Math.max(1, Math.round(bytes / 1024)) + " KB";
    }

    const uploadWidgets = document.querySelectorAll(".upload-widget");

    uploadWidgets.forEach(function (widget) {
        const fileInput = widget.querySelector(".upload-file-input");
        const dropzone = widget.querySelector(".upload-dropzone");
        const chooseBtn = widget.querySelector(".btn-choose-file");
        const filledBox = widget.querySelector(".upload-filled");
        const removeBtn = widget.querySelector(".btn-remove-file");
        const fileNameEl = widget.querySelector(".uploaded-file-name");
        const fileMetaEl = widget.querySelector(".uploaded-file-meta");
        const clientErrorEl = widget.querySelector(".upload-client-error");

        if (!fileInput || !dropzone || !filledBox) {
            return;
        }

        function setError(message) {
            if (!clientErrorEl) return;
            clientErrorEl.textContent = message || "";
            clientErrorEl.classList.toggle("d-none", !message);
        }

        function renderSelectedFile(file) {
            if (!file) {
                filledBox.classList.add("d-none");
                dropzone.classList.remove("d-none");
                return;
            }

            const dotIdx = file.name.lastIndexOf(".");
            const ext = dotIdx >= 0 ? file.name.substring(dotIdx).toLowerCase() : "";

            if (!allowedExt.includes(ext)) {
                fileInput.value = "";
                setError("Please select a JPG, PNG, or PDF file.");
                return;
            }

            if (file.size > maxBytes) {
                fileInput.value = "";
                setError("File must be 5 MB or smaller.");
                return;
            }

            setError("");
            if (fileNameEl) fileNameEl.textContent = file.name;
            if (fileMetaEl) fileMetaEl.textContent = "Uploaded · " + formatFileSize(file.size);

            dropzone.classList.add("d-none");
            filledBox.classList.remove("d-none");
        }

        if (chooseBtn) {
            chooseBtn.addEventListener("click", function () {
                fileInput.click();
            });
        }

        fileInput.addEventListener("change", function () {
            const file = fileInput.files && fileInput.files[0] ? fileInput.files[0] : null;
            renderSelectedFile(file);
        });

        if (removeBtn) {
            removeBtn.addEventListener("click", function () {
                fileInput.value = "";
                setError("");
                renderSelectedFile(null);
            });
        }

        dropzone.addEventListener("dragover", function (e) {
            e.preventDefault();
            dropzone.classList.add("is-dragover");
        });

        dropzone.addEventListener("dragleave", function () {
            dropzone.classList.remove("is-dragover");
        });

        dropzone.addEventListener("drop", function (e) {
            e.preventDefault();
            dropzone.classList.remove("is-dragover");
            if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files.length > 0) {
                fileInput.files = e.dataTransfer.files;
                renderSelectedFile(e.dataTransfer.files[0]);
            }
        });
    });
});
