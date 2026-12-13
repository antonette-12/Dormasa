document.addEventListener("DOMContentLoaded", function () {
    const form = document.getElementById("postListingForm");
    if (!form) return;

    const titleInput = document.getElementById("titleInput");
    const bedsInput = document.getElementById("bedsInput");
    const distanceInput = document.getElementById("distanceInput");
    const addressInput = document.getElementById("addressInput");
    const mapPinText = document.getElementById("mapPinPreviewText");
    const rentInput = document.getElementById("monthlyRentInput");
    const totalSlotsInput = document.getElementById("totalSlotsInput");
    const availSlotsInput = document.getElementById("availableSlotsInput");
    const descInput = document.getElementById("descriptionInput");
    const descCounter = document.getElementById("descCharCounter");

    const photoInput = document.getElementById("uploadedPhotosInput");
    const addPhotoBtn = document.getElementById("addPhotoTileBtn");
    const dynamicTilesHost = document.getElementById("newPhotoTilesHost");
    const placeholderCountInput = document.getElementById("existingPlaceholderCountInput");
    const photoWarningBanner = document.getElementById("photoWarningBanner");
    const photoWarningText = document.getElementById("photoWarningText");

    const publishBtn = document.getElementById("publishListingBtn");
    const publishLockIcon = document.getElementById("publishLockIcon");
    const finishStepsHint = document.getElementById("finishStepsHint");
    const saveDraftBtn = document.getElementById("saveDraftBtn");
    const submitActionInput = document.getElementById("submitActionInput");

    let accumulatedFiles = [];

    function syncFileInput() {
        if (!photoInput) return;
        const dt = new DataTransfer();
        accumulatedFiles.forEach(function (f) { dt.items.add(f); });
        photoInput.files = dt.files;
    }

    function getExistingUrlTiles() {
        return document.querySelectorAll(".existing-url-tile");
    }

    function getPlaceholderTiles() {
        return document.querySelectorAll(".placeholder-photo-tile");
    }

    function refreshCoverBadges() {
        const allTiles = document.querySelectorAll("#photosTilesContainer .photo-tile");
        allTiles.forEach(function (tile, idx) {
            const existingTag = tile.querySelector(".photo-cover-tag");
            if (idx === 0) {
                if (!existingTag) {
                    const span = document.createElement("span");
                    span.className = "photo-cover-tag";
                    span.textContent = "Cover";
                    tile.appendChild(span);
                }
            } else if (existingTag) {
                existingTag.remove();
            }
        });
    }

    function renderNewPhotoTiles() {
        if (!dynamicTilesHost) return;
        dynamicTilesHost.innerHTML = "";

        accumulatedFiles.forEach(function (file, index) {
            const tile = document.createElement("div");
            tile.className = "photo-tile";

            const img = document.createElement("img");
            img.src = URL.createObjectURL(file);
            img.alt = file.name;
            tile.appendChild(img);

            const removeBtn = document.createElement("button");
            removeBtn.type = "button";
            removeBtn.className = "btn-remove-photo-tile";
            removeBtn.setAttribute("aria-label", "Remove photo");
            removeBtn.innerHTML = "&times;";
            removeBtn.addEventListener("click", function () {
                accumulatedFiles.splice(index, 1);
                syncFileInput();
                renderNewPhotoTiles();
                refreshCoverBadges();
                evaluateReadiness();
            });

            tile.appendChild(removeBtn);
            dynamicTilesHost.appendChild(tile);
        });

        refreshCoverBadges();
    }

    document.querySelectorAll(".btn-remove-existing-url").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const tile = btn.closest(".existing-url-tile");
            if (tile) {
                tile.remove();
                refreshCoverBadges();
                evaluateReadiness();
            }
        });
    });

    document.querySelectorAll(".btn-remove-placeholder").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const tile = btn.closest(".placeholder-photo-tile");
            if (tile) {
                tile.remove();
                if (placeholderCountInput) {
                    placeholderCountInput.value = String(getPlaceholderTiles().length);
                }
                refreshCoverBadges();
                evaluateReadiness();
            }
        });
    });

    if (addPhotoBtn && photoInput) {
        addPhotoBtn.addEventListener("click", function () {
            photoInput.click();
        });

        photoInput.addEventListener("change", function () {
            const files = photoInput.files ? Array.from(photoInput.files) : [];
            files.forEach(function (file) {
                if (file.size <= 5 * 1024 * 1024) {
                    accumulatedFiles.push(file);
                }
            });
            syncFileInput();
            renderNewPhotoTiles();
            evaluateReadiness();
        });
    }

    function setChecklistItem(stepKey, isReady, pendingHint) {
        const row = document.getElementById("check-" + stepKey);
        if (!row) return;
        const doneIcon = row.querySelector(".check-icon-done");
        const pendingIcon = row.querySelector(".check-icon-pending");
        const subText = row.querySelector(".checklist-item-sub");

        if (doneIcon) doneIcon.classList.toggle("d-none", !isReady);
        if (pendingIcon) pendingIcon.classList.toggle("d-none", isReady);
        if (subText) {
            subText.textContent = isReady ? "" : (pendingHint || "");
            subText.classList.toggle("d-none", isReady || !pendingHint);
        }
    }

    function evaluateReadiness() {
        const titleOk = Boolean(titleInput && titleInput.value.trim().length > 0);
        const bedsVal = parseInt(bedsInput ? bedsInput.value : "1", 10);
        const basicsReady = titleOk && !isNaN(bedsVal) && bedsVal >= 1;

        const addrText = addressInput ? addressInput.value.trim() : "";
        const distVal = parseInt(distanceInput ? distanceInput.value : "0", 10);
        const locationReady = addrText.length > 0 && !isNaN(distVal) && distVal >= 0;

        if (mapPinText) {
            mapPinText.textContent = addrText.length > 0 ? addrText : "Map pin appears here";
        }

        const rentVal = parseFloat(rentInput ? rentInput.value : "0");
        const totalSlots = parseInt(totalSlotsInput ? totalSlotsInput.value : "0", 10);
        const availSlots = parseInt(availSlotsInput ? availSlotsInput.value : "0", 10);
        const priceReady = !isNaN(rentVal) && rentVal > 0 &&
            !isNaN(totalSlots) && totalSlots >= 1 &&
            !isNaN(availSlots) && availSlots >= 0 && availSlots <= totalSlots;

        const totalPhotoCount = getExistingUrlTiles().length + getPlaceholderTiles().length + accumulatedFiles.length;
        const photosReady = totalPhotoCount >= 3;

        if (photoWarningBanner && photoWarningText) {
            const needed = Math.max(0, 3 - totalPhotoCount);
            photoWarningBanner.classList.toggle("d-none", photosReady);
            if (!photosReady) {
                photoWarningText.textContent = "Add " + needed + " more " + (needed === 1 ? "photo" : "photos") + " to publish. At least 3 photos are needed.";
            }
        }

        const checkedAmenities = document.querySelectorAll(".amenity-checkbox:checked").length;
        const amenitiesReady = checkedAmenities > 0;

        const descLen = descInput ? descInput.value.length : 0;
        const descTrimLen = descInput ? descInput.value.trim().length : 0;
        if (descCounter) {
            descCounter.textContent = descLen + "/1000";
        }
        const descReady = descTrimLen > 0;

        setChecklistItem("basics", basicsReady, "Add a listing title");
        setChecklistItem("location", locationReady, "Add your street address");
        setChecklistItem("price", priceReady, "Set rent and valid slots");
        setChecklistItem("photos", photosReady, totalPhotoCount + " of 3 added");
        setChecklistItem("amenities", amenitiesReady, "Pick at least 1 amenity");
        setChecklistItem("description", descReady, "Write a description");

        const allReady = basicsReady && locationReady && priceReady && photosReady && amenitiesReady && descReady;

        if (publishBtn) {
            publishBtn.disabled = !allReady;
        }
        if (publishLockIcon) {
            publishLockIcon.classList.toggle("d-none", allReady);
        }
        if (finishStepsHint) {
            finishStepsHint.classList.toggle("d-none", allReady);
        }
    }

    form.querySelectorAll("input, select, textarea").forEach(function (el) {
        el.addEventListener("input", evaluateReadiness);
        el.addEventListener("change", evaluateReadiness);
    });

    if (publishBtn && submitActionInput) {
        publishBtn.addEventListener("click", function () {
            submitActionInput.value = "publish";
        });
    }

    if (saveDraftBtn && submitActionInput) {
        saveDraftBtn.addEventListener("click", function () {
            submitActionInput.value = "draft";
        });
    }

    refreshCoverBadges();
    evaluateReadiness();
});