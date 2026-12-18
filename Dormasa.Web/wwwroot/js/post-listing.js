document.addEventListener("DOMContentLoaded", function () {
    const form = document.getElementById("postListingForm");
    if (!form) return;

    const maxPhotosLimit = 10;

    const titleInput = document.getElementById("titleInput");
    const bedsInput = document.getElementById("bedsInput");
    const bedsLockBadge = document.getElementById("bedsLockedHint");
    const universitySelect = document.getElementById("universitySelect");
    const distanceInput = document.getElementById("distanceInput");
    const distanceKmDisplay = document.getElementById("distanceKmDisplay");
    const latitudeInput = document.getElementById("latitudeInput");
    const longitudeInput = document.getElementById("longitudeInput");
    const addressInput = document.getElementById("addressInput");
    const locateBtn = document.getElementById("btnLocateAddress");
    const mapStatusText = document.getElementById("mapPinPreviewText");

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

    let lastSharedBeds = bedsInput && bedsInput.value ? bedsInput.value : "";

    function getSelectedRadioValue(groupName) {
        const checked = form.querySelector("input[type='radio'][name='" + groupName + "']:checked");
        return checked ? checked.value : "";
    }

    function syncRadioCardHighlights() {
        document.querySelectorAll(".accom-type-card").forEach(function (card) {
            const radio = card.querySelector("input[type='radio']");
            card.classList.toggle("is-selected", Boolean(radio && radio.checked));
        });

        document.querySelectorAll(".pill-radio-option").forEach(function (pill) {
            const radio = pill.querySelector("input[type='radio']");
            pill.classList.toggle("is-selected", Boolean(radio && radio.checked));
        });
    }

    function syncBedsRoomLock() {
        if (!bedsInput) return;
        const isPrivate = getSelectedRadioValue("RoomType") === "Private";

        if (isPrivate) {
            if (bedsInput.value && parseInt(bedsInput.value, 10) > 0) {
                lastSharedBeds = bedsInput.value;
            }
            bedsInput.value = "";
            bedsInput.placeholder = "Locked for Private room";
            bedsInput.disabled = true;
            bedsInput.readOnly = true;
            bedsInput.classList.add("is-locked");
            if (bedsLockBadge) {
                bedsLockBadge.classList.remove("d-none");
            }
        } else {
            bedsInput.disabled = false;
            bedsInput.readOnly = false;
            bedsInput.classList.remove("is-locked");
            bedsInput.placeholder = "Enter beds per room";
            if (!bedsInput.value && lastSharedBeds) {
                bedsInput.value = lastSharedBeds;
            }
            if (bedsLockBadge) {
                bedsLockBadge.classList.add("d-none");
            }
        }
    }

    function computeHaversineKm(lat1, lng1, lat2, lng2) {
        const R = 6371.0;
        const toRad = function (deg) { return deg * (Math.PI / 180.0); };
        const dLat = toRad(lat2 - lat1);
        const dLng = toRad(lng2 - lng1);
        const a = Math.sin(dLat / 2) * Math.sin(dLat / 2) +
                  Math.cos(toRad(lat1)) * Math.cos(toRad(lat2)) *
                  Math.sin(dLng / 2) * Math.sin(dLng / 2);
        const c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
        return Math.max(0, R * c);
    }

    function getSelectedCampusInfo() {
        if (!universitySelect || universitySelect.selectedIndex < 0) {
            return { lat: 14.5979, lng: 121.0108, name: "PUP Sta. Mesa" };
        }
        const opt = universitySelect.options[universitySelect.selectedIndex];
        const lat = parseFloat(opt.getAttribute("data-lat") || "14.5979");
        const lng = parseFloat(opt.getAttribute("data-lng") || "121.0108");
        const name = opt.getAttribute("data-name") || opt.textContent.trim() || "Campus";
        return {
            lat: isNaN(lat) ? 14.5979 : lat,
            lng: isNaN(lng) ? 121.0108 : lng,
            name: name
        };
    }

    let mapInstance = null;
    let campusMarker = null;
    let campusRadiusCircle = null;
    let propertyMarker = null;
    let connectorLine = null;

    function updateDistanceFromCoords(pinLat, pinLng) {
        const campus = getSelectedCampusInfo();
        const km = computeHaversineKm(campus.lat, campus.lng, pinLat, pinLng);
        const meters = Math.round(km * 1000);

        if (latitudeInput) latitudeInput.value = pinLat.toFixed(6);
        if (longitudeInput) longitudeInput.value = pinLng.toFixed(6);
        if (distanceInput) distanceInput.value = String(meters);

        const formattedKm = km < 1
            ? km.toFixed(2) + " km (" + meters + " m)"
            : km.toFixed(2) + " km";

        if (distanceKmDisplay) {
            distanceKmDisplay.value = formattedKm;
        }

        if (mapStatusText) {
            mapStatusText.textContent = "Radius distance from " + campus.name + ": " + formattedKm;
        }

        if (connectorLine && mapInstance) {
            connectorLine.setLatLngs([[campus.lat, campus.lng], [pinLat, pinLng]]);
        }

        evaluateReadiness();
    }

    function initLocationMap() {
        const mapContainer = document.getElementById("listingLeafletMap");
        const campus = getSelectedCampusInfo();

        let initLat = parseFloat(latitudeInput ? latitudeInput.value : "");
        let initLng = parseFloat(longitudeInput ? longitudeInput.value : "");

        if (isNaN(initLat) || isNaN(initLng)) {
            initLat = campus.lat + 0.0022;
            initLng = campus.lng + 0.0005;
        }

        updateDistanceFromCoords(initLat, initLng);

        if (!mapContainer || typeof L === "undefined") {
            return;
        }

        mapInstance = L.map(mapContainer).setView([campus.lat, campus.lng], 15);

        L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom: 19,
            attribution: "&copy; OpenStreetMap"
        }).addTo(mapInstance);

        const campusIcon = L.divIcon({
            className: "campus-marker-badge",
            html: "<span>&#127891;</span>",
            iconSize: [30, 30],
            iconAnchor: [15, 15]
        });

        const pinIcon = L.divIcon({
            className: "property-marker-pin",
            html: "<span>&#127968;</span>",
            iconSize: [32, 32],
            iconAnchor: [16, 16]
        });

        campusMarker = L.marker([campus.lat, campus.lng], { icon: campusIcon })
            .addTo(mapInstance)
            .bindTooltip(campus.name + " (School)", { direction: "top" });

        campusRadiusCircle = L.circle([campus.lat, campus.lng], {
            radius: 1000,
            color: "#121D33",
            weight: 1.4,
            dashArray: "5, 5",
            fillColor: "#F3A21E",
            fillOpacity: 0.08
        }).addTo(mapInstance);

        propertyMarker = L.marker([initLat, initLng], {
            icon: pinIcon,
            draggable: true
        }).addTo(mapInstance).bindTooltip("Listing location (drag to adjust)", { direction: "top" });

        connectorLine = L.polyline([[campus.lat, campus.lng], [initLat, initLng]], {
            color: "#121D33",
            weight: 2,
            dashArray: "6, 6"
        }).addTo(mapInstance);

        propertyMarker.on("drag", function (e) {
            const pos = e.target.getLatLng();
            updateDistanceFromCoords(pos.lat, pos.lng);
        });

        propertyMarker.on("dragend", function (e) {
            const pos = e.target.getLatLng();
            updateDistanceFromCoords(pos.lat, pos.lng);
        });

        mapInstance.on("click", function (e) {
            propertyMarker.setLatLng(e.latlng);
            updateDistanceFromCoords(e.latlng.lat, e.latlng.lng);
        });
    }

    if (universitySelect) {
        universitySelect.addEventListener("change", function () {
            const campus = getSelectedCampusInfo();
            let pinLat = parseFloat(latitudeInput ? latitudeInput.value : "");
            let pinLng = parseFloat(longitudeInput ? longitudeInput.value : "");

            if (isNaN(pinLat) || isNaN(pinLng) || computeHaversineKm(campus.lat, campus.lng, pinLat, pinLng) > 15) {
                pinLat = campus.lat + 0.0022;
                pinLng = campus.lng + 0.0005;
            }

            if (mapInstance && campusMarker && campusRadiusCircle && propertyMarker) {
                campusMarker.setLatLng([campus.lat, campus.lng]);
                campusMarker.setTooltipContent(campus.name + " (School)");
                campusRadiusCircle.setLatLng([campus.lat, campus.lng]);
                propertyMarker.setLatLng([pinLat, pinLng]);
                mapInstance.setView([campus.lat, campus.lng], 15);
            }

            updateDistanceFromCoords(pinLat, pinLng);
        });
    }

    async function geocodeAddressOnMap() {
        if (!addressInput) return;
        const query = addressInput.value.trim();
        if (!query) return;

        const campus = getSelectedCampusInfo();
        const fullQuery = query.toLowerCase().includes("manila") || query.toLowerCase().includes("quezon")
            ? query + ", Philippines"
            : query + ", Metro Manila, Philippines";

        if (locateBtn) {
            locateBtn.disabled = true;
            locateBtn.textContent = "Locating...";
        }

        try {
            const url = "https://nominatim.openstreetmap.org/search?format=json&limit=1&q=" + encodeURIComponent(fullQuery);
            const res = await fetch(url, { headers: { "Accept": "application/json" } });
            if (res.ok) {
                const results = await res.json();
                if (Array.isArray(results) && results.length > 0) {
                    const foundLat = parseFloat(results[0].lat);
                    const foundLng = parseFloat(results[0].lon);
                    if (!isNaN(foundLat) && !isNaN(foundLng)) {
                        if (propertyMarker && mapInstance) {
                            propertyMarker.setLatLng([foundLat, foundLng]);
                            mapInstance.fitBounds([[campus.lat, campus.lng], [foundLat, foundLng]], { padding: [36, 36], maxZoom: 16 });
                        }
                        updateDistanceFromCoords(foundLat, foundLng);
                    }
                } else if (mapStatusText) {
                    mapStatusText.textContent = "Address not found automatically — click directly on the map to drop your pin.";
                }
            }
        } catch {
            if (mapStatusText) {
                mapStatusText.textContent = "Click anywhere on the map or drag the pin to set the exact location.";
            }
        } finally {
            if (locateBtn) {
                locateBtn.disabled = false;
                locateBtn.textContent = "Find on map";
            }
        }
    }

    if (locateBtn) {
        locateBtn.addEventListener("click", geocodeAddressOnMap);
    }

    if (addressInput) {
        addressInput.addEventListener("keydown", function (e) {
            if (e.key === "Enter") {
                e.preventDefault();
                geocodeAddressOnMap();
            }
        });
    }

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

    function getTotalPhotoCount() {
        return getExistingUrlTiles().length + getPlaceholderTiles().length + accumulatedFiles.length;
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

        if (addPhotoBtn) {
            addPhotoBtn.classList.toggle("d-none", allTiles.length >= maxPhotosLimit);
        }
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
            if (getTotalPhotoCount() >= maxPhotosLimit) {
                alert("You can upload up to 10 photos per listing.");
                return;
            }
            photoInput.click();
        });

        photoInput.addEventListener("change", function () {
            const files = photoInput.files ? Array.from(photoInput.files) : [];
            let exceededMax = false;

            files.forEach(function (file) {
                if (getTotalPhotoCount() >= maxPhotosLimit) {
                    exceededMax = true;
                    return;
                }
                if (file.size <= 5 * 1024 * 1024) {
                    accumulatedFiles.push(file);
                }
            });

            if (exceededMax) {
                alert("You can upload up to 10 photos per listing.");
            }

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
        const isPrivateRoom = getSelectedRadioValue("RoomType") === "Private";
        const bedsVal = parseInt(bedsInput ? bedsInput.value : "", 10);
        const basicsReady = titleOk && (isPrivateRoom || (!isNaN(bedsVal) && bedsVal >= 1));

        const addrText = addressInput ? addressInput.value.trim() : "";
        const distVal = parseInt(distanceInput ? distanceInput.value : "0", 10);
        const locationReady = addrText.length > 0 && !isNaN(distVal) && distVal >= 0;

        const rentVal = parseFloat(rentInput ? rentInput.value : "");
        const totalSlots = parseInt(totalSlotsInput ? totalSlotsInput.value : "", 10);
        const availSlots = parseInt(availSlotsInput ? availSlotsInput.value : "", 10);
        const priceReady = !isNaN(rentVal) && rentVal > 0 &&
            !isNaN(totalSlots) && totalSlots >= 1 &&
            !isNaN(availSlots) && availSlots >= 0 && availSlots <= totalSlots;

        const totalPhotoCount = getTotalPhotoCount();
        const photosReady = totalPhotoCount >= 3 && totalPhotoCount <= maxPhotosLimit;

        if (photoWarningBanner && photoWarningText) {
            const needed = Math.max(0, 3 - totalPhotoCount);
            photoWarningBanner.classList.toggle("d-none", totalPhotoCount >= 3);
            if (totalPhotoCount < 3) {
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

        const basicsHint = !titleOk
            ? "Add a listing title"
            : "Set beds per room";

        setChecklistItem("basics", basicsReady, basicsHint);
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

    form.querySelectorAll("input[type='radio']").forEach(function (radio) {
        radio.addEventListener("change", function () {
            syncRadioCardHighlights();
            if (radio.name === "RoomType") {
                syncBedsRoomLock();
            }
            evaluateReadiness();
        });
    });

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

    syncRadioCardHighlights();
    syncBedsRoomLock();
    refreshCoverBadges();
    initLocationMap();
    evaluateReadiness();
});