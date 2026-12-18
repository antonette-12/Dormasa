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
});