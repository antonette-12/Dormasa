document.addEventListener("DOMContentLoaded", function () {
    const navLinks = Array.from(document.querySelectorAll(".settings-nav-item"));

    navLinks.forEach(function (link) {
        link.addEventListener("click", function () {
            navLinks.forEach(function (n) { n.classList.remove("is-active"); });
            link.classList.add("is-active");
        });
    });

    const sectionIds = [
        "section-profile",
        "section-verification",
        "section-security",
        "section-notifications",
        "section-privacy"
    ];

    if ("IntersectionObserver" in window) {
        const observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    const activeHash = "#" + entry.target.id;
                    navLinks.forEach(function (n) {
                        n.classList.toggle("is-active", n.getAttribute("href") === activeHash);
                    });
                }
            });
        }, { rootMargin: "-20% 0px -65% 0px", threshold: 0.05 });

        sectionIds.forEach(function (id) {
            const el = document.getElementById(id);
            if (el) observer.observe(el);
        });
    }

    const photoInput = document.getElementById("photoFileInput");
    const btnChangePhoto = document.getElementById("btnChangePhoto");
    const btnRemovePhoto = document.getElementById("btnRemovePhoto");
    const removePhotoFlag = document.getElementById("removePhotoFlag");
    const avatarImg = document.getElementById("settingsAvatarImg");
    const avatarInitials = document.getElementById("settingsAvatarInitials");

    if (btnChangePhoto && photoInput) {
        btnChangePhoto.addEventListener("click", function () {
            photoInput.click();
        });

        photoInput.addEventListener("change", function () {
            const file = photoInput.files && photoInput.files[0];
            if (!file) return;

            if (file.size > 5 * 1024 * 1024) {
                alert("Profile photo must be 5 MB or smaller.");
                photoInput.value = "";
                return;
            }

            if (removePhotoFlag) {
                removePhotoFlag.value = "false";
            }

            const reader = new FileReader();
            reader.onload = function (e) {
                if (avatarImg && e.target && typeof e.target.result === "string") {
                    avatarImg.src = e.target.result;
                    avatarImg.classList.remove("d-none");
                }
                if (avatarInitials) {
                    avatarInitials.classList.add("d-none");
                }
            };
            reader.readAsDataURL(file);
        });
    }

    if (btnRemovePhoto) {
        btnRemovePhoto.addEventListener("click", function () {
            if (photoInput) {
                photoInput.value = "";
            }
            if (removePhotoFlag) {
                removePhotoFlag.value = "true";
            }
            if (avatarImg) {
                avatarImg.src = "";
                avatarImg.classList.add("d-none");
            }
            if (avatarInitials) {
                avatarInitials.classList.remove("d-none");
            }
        });
    }

    const toggleNewMessages = document.getElementById("toggleNewMessages");
    const toggleRentalUpdates = document.getElementById("toggleRentalUpdates");
    const toggleTips = document.getElementById("toggleTips");
    const tokenInput = document.querySelector("#settingsAntiForgery input[name='__RequestVerificationToken']");
    const token = tokenInput ? tokenInput.value : "";

    async function persistNotifications() {
        const body = new URLSearchParams();
        body.append("notifyNewMessages", toggleNewMessages && toggleNewMessages.checked ? "true" : "false");
        body.append("notifyRentalUpdates", toggleRentalUpdates && toggleRentalUpdates.checked ? "true" : "false");
        body.append("notifyTips", toggleTips && toggleTips.checked ? "true" : "false");

        try {
            await fetch("/Settings/UpdateNotifications", {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded",
                    "RequestVerificationToken": token
                },
                body: body.toString()
            });
        } catch {
            // Ignore transient network errors
        }
    }

    [toggleNewMessages, toggleRentalUpdates, toggleTips].forEach(function (toggle) {
        if (!toggle) return;
        toggle.addEventListener("change", function () {
            const labelId = toggle.getAttribute("data-state-label");
            const labelEl = labelId ? document.getElementById(labelId) : null;
            if (labelEl) {
                labelEl.textContent = toggle.checked ? "On" : "Off";
            }
            persistNotifications();
        });
    });

    const pwdCodeInput = document.getElementById("pwdVerificationCodeInput");
    const sendPwdCodeBtn = document.getElementById("sendPasswordCodeBtn");
    const sendPwdCodeLabel = document.getElementById("sendPasswordCodeLabel");
    const pwdCodeClock = document.getElementById("pwdCodeClockIcon");
    const pwdCodeFeedback = document.getElementById("pwdCodeSentFeedbackBox");
    const pwdCodeError = document.getElementById("pwdCodeClientErrorText");

    if (pwdCodeInput) {
        pwdCodeInput.addEventListener("input", function () {
            pwdCodeInput.value = pwdCodeInput.value.replace(/\D/g, "").slice(0, 6);
        });
    }

    if (sendPwdCodeBtn) {
        let pwdCooldownTimer = null;
        let pwdSentOnce = false;

        function formatSeconds(sec) {
            const m = Math.floor(sec / 60);
            const s = sec % 60;
            return m + ":" + (s < 10 ? "0" + s : s);
        }

        function setPwdCodeError(msg) {
            if (!pwdCodeError) return;
            pwdCodeError.textContent = msg || "";
            pwdCodeError.classList.toggle("d-none", !msg);
        }

        function startPwdCooldown(seconds) {
            if (pwdCooldownTimer) {
                clearInterval(pwdCooldownTimer);
            }

            let remaining = Math.max(1, seconds);
            sendPwdCodeBtn.disabled = true;
            sendPwdCodeBtn.classList.add("is-cooldown");
            if (pwdCodeClock) pwdCodeClock.classList.remove("d-none");
            if (sendPwdCodeLabel) sendPwdCodeLabel.textContent = "Resend in " + formatSeconds(remaining);

            pwdCooldownTimer = setInterval(function () {
                remaining -= 1;
                if (remaining <= 0) {
                    clearInterval(pwdCooldownTimer);
                    pwdCooldownTimer = null;
                    sendPwdCodeBtn.disabled = false;
                    sendPwdCodeBtn.classList.remove("is-cooldown");
                    if (pwdCodeClock) pwdCodeClock.classList.add("d-none");
                    if (sendPwdCodeLabel) sendPwdCodeLabel.textContent = pwdSentOnce ? "Resend code" : "Send code";
                } else if (sendPwdCodeLabel) {
                    sendPwdCodeLabel.textContent = "Resend in " + formatSeconds(remaining);
                }
            }, 1000);
        }

        sendPwdCodeBtn.addEventListener("click", async function () {
            setPwdCodeError("");
            sendPwdCodeBtn.disabled = true;
            if (sendPwdCodeLabel) sendPwdCodeLabel.textContent = "Sending...";

            try {
                const body = new URLSearchParams();
                if (token) {
                    body.append("__RequestVerificationToken", token);
                }

                const response = await fetch("/Settings/SendPasswordCode", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "RequestVerificationToken": token
                    },
                    body: body.toString()
                });

                const data = await response.json();
                if (data.success) {
                    pwdSentOnce = true;
                    if (pwdCodeFeedback) pwdCodeFeedback.classList.remove("d-none");
                    startPwdCooldown(data.cooldownSeconds || 60);
                    if (pwdCodeInput) pwdCodeInput.focus();
                } else {
                    setPwdCodeError(data.message || "Unable to send verification code.");
                    if (data.cooldownSeconds && data.cooldownSeconds > 0) {
                        if (pwdCodeFeedback) pwdCodeFeedback.classList.remove("d-none");
                        startPwdCooldown(data.cooldownSeconds);
                    } else {
                        sendPwdCodeBtn.disabled = false;
                        if (sendPwdCodeLabel) sendPwdCodeLabel.textContent = pwdSentOnce ? "Resend code" : "Send code";
                    }
                }
            } catch {
                setPwdCodeError("Unable to send code right now. Please try again.");
                sendPwdCodeBtn.disabled = false;
                if (sendPwdCodeLabel) sendPwdCodeLabel.textContent = pwdSentOnce ? "Resend code" : "Send code";
            }
        });
    }
});