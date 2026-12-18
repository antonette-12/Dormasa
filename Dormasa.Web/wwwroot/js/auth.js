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

    // Email verification 6-digit code sender & countdown timer
    const sendCodeBtn = document.getElementById("sendVerificationCodeBtn");
    const codeInput = document.getElementById("verificationCodeInput");
    const codeSentFlag = document.getElementById("codeSentFlagInput");
    const codeSentBox = document.getElementById("codeSentFeedbackBox");
    const codeClientError = document.getElementById("codeClientErrorText");

    if (codeInput) {
        codeInput.addEventListener("input", function () {
            codeInput.value = codeInput.value.replace(/\D/g, "").slice(0, 6);
        });
    }

    if (sendCodeBtn) {
        const parentForm = sendCodeBtn.closest("form");
        const emailField = parentForm ? parentForm.querySelector("input[name='Email']") : null;
        const tokenField = parentForm ? parentForm.querySelector("input[name='__RequestVerificationToken']") : null;
        const purpose = sendCodeBtn.getAttribute("data-purpose") || "Login";
        const sendBtnClock = document.getElementById("sendCodeClockIcon");
        const sendBtnText = document.getElementById("sendCodeBtnLabel");

        let countdownTimer = null;
        let hasSentOnce = Boolean(codeSentFlag && codeSentFlag.value.toLowerCase() === "true");

        function formatSeconds(sec) {
            const m = Math.floor(sec / 60);
            const s = sec % 60;
            return m + ":" + (s < 10 ? "0" + s : s);
        }

        function setCodeError(msg) {
            if (!codeClientError) return;
            codeClientError.textContent = msg || "";
            codeClientError.classList.toggle("d-none", !msg);
        }

        function startCooldown(seconds) {
            if (countdownTimer) {
                clearInterval(countdownTimer);
            }

            let remaining = Math.max(1, seconds);
            sendCodeBtn.disabled = true;
            sendCodeBtn.classList.add("is-cooldown");
            if (sendBtnClock) sendBtnClock.classList.remove("d-none");
            if (sendBtnText) sendBtnText.textContent = "Resend in " + formatSeconds(remaining);

            countdownTimer = setInterval(function () {
                remaining -= 1;
                if (remaining <= 0) {
                    clearInterval(countdownTimer);
                    countdownTimer = null;
                    sendCodeBtn.disabled = false;
                    sendCodeBtn.classList.remove("is-cooldown");
                    if (sendBtnClock) sendBtnClock.classList.add("d-none");
                    if (sendBtnText) sendBtnText.textContent = hasSentOnce ? "Resend code" : "Send code";
                } else if (sendBtnText) {
                    sendBtnText.textContent = "Resend in " + formatSeconds(remaining);
                }
            }, 1000);
        }

        sendCodeBtn.addEventListener("click", async function () {
            const emailVal = emailField ? emailField.value.trim() : "";
            if (!emailVal || !emailVal.includes("@")) {
                setCodeError("Please enter your email address above first.");
                if (emailField) emailField.focus();
                return;
            }

            setCodeError("");
            sendCodeBtn.disabled = true;
            if (sendBtnText) sendBtnText.textContent = "Sending...";

            try {
                const body = new URLSearchParams();
                body.append("email", emailVal);
                body.append("purpose", purpose);

                const headers = {
                    "Content-Type": "application/x-www-form-urlencoded"
                };

                if (tokenField && tokenField.value) {
                    headers["RequestVerificationToken"] = tokenField.value;
                    body.append("__RequestVerificationToken", tokenField.value);
                }

                const response = await fetch("/Account/SendVerificationCode", {
                    method: "POST",
                    headers: headers,
                    body: body.toString()
                });

                const data = await response.json();

                if (data.success) {
                    hasSentOnce = true;
                    if (codeSentFlag) codeSentFlag.value = "true";
                    if (codeSentBox) codeSentBox.classList.remove("d-none");
                    startCooldown(data.cooldownSeconds || 60);
                    if (codeInput) codeInput.focus();
                } else {
                    setCodeError(data.message || "Unable to send verification code.");
                    if (data.cooldownSeconds && data.cooldownSeconds > 0) {
                        if (codeSentBox) codeSentBox.classList.remove("d-none");
                        startCooldown(data.cooldownSeconds);
                    } else {
                        sendCodeBtn.disabled = false;
                        if (sendBtnText) sendBtnText.textContent = hasSentOnce ? "Resend code" : "Send code";
                    }
                }
            } catch {
                setCodeError("Unable to send code right now. Please try again.");
                sendCodeBtn.disabled = false;
                if (sendBtnText) sendBtnText.textContent = hasSentOnce ? "Resend code" : "Send code";
            }
        });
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
