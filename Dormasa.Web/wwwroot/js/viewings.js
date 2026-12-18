document.addEventListener("DOMContentLoaded", function () {
    const bookRoot = document.getElementById("bookViewingApp");

    if (bookRoot) {
        const monthNames = [
            "January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"
        ];
        const shortMonths = [
            "Jan", "Feb", "Mar", "Apr", "May", "Jun",
            "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
        ];
        const fullDays = [
            "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"
        ];

        const isSundayOpen = bookRoot.getAttribute("data-sunday-open") === "true";
        const allSlots = JSON.parse(bookRoot.getAttribute("data-all-slots") || "[]");
        const blockedDates = new Set(JSON.parse(bookRoot.getAttribute("data-blocked-dates") || "[]"));
        const takenByDate = JSON.parse(bookRoot.getAttribute("data-taken-slots") || "{}");

        const dateInput = document.getElementById("selectedDateInput");
        const timeInput = document.getElementById("selectedTimeInput");
        const visitorInput = document.getElementById("visitorCountInput");

        const calMonthLabel = document.getElementById("calMonthLabel");
        const calDaysGrid = document.getElementById("calDaysGrid");
        const prevMonthBtn = document.getElementById("calPrevMonthBtn");
        const nextMonthBtn = document.getElementById("calNextMonthBtn");

        const step2DateLabel = document.getElementById("step2DateLabel");
        const timeSlotsHost = document.getElementById("timeSlotsContainer");

        const minusBtn = document.getElementById("visitorMinusBtn");
        const plusBtn = document.getElementById("visitorPlusBtn");
        const visitorDisplay = document.getElementById("visitorCountDisplay");

        const summaryDateEl = document.getElementById("summaryDateText");
        const summaryTimeEl = document.getElementById("summaryTimeText");
        const summaryVisitorsEl = document.getElementById("summaryVisitorsText");

        const now = new Date();
        const todayMidnight = new Date(now.getFullYear(), now.getMonth(), now.getDate());

        function parseIsoDate(iso) {
            const parts = (iso || "").split("-");
            if (parts.length !== 3) return new Date(todayMidnight);
            return new Date(parseInt(parts[0], 10), parseInt(parts[1], 10) - 1, parseInt(parts[2], 10));
        }

        function toIsoDate(dt) {
            const y = dt.getFullYear();
            const m = String(dt.getMonth() + 1).padStart(2, "0");
            const d = String(dt.getDate()).padStart(2, "0");
            return y + "-" + m + "-" + d;
        }

        let selectedDateIso = dateInput ? dateInput.value : toIsoDate(todayMidnight);
        let selectedTimeSlot = timeInput ? timeInput.value : (allSlots[0] || "9:00 AM");
        let visitorCount = visitorInput ? (parseInt(visitorInput.value, 10) || 1) : 1;

        const initSelectedDt = parseIsoDate(selectedDateIso);
        let displayedYear = initSelectedDt.getFullYear();
        let displayedMonth = initSelectedDt.getMonth();

        function isDateAvailable(dt) {
            if (dt < todayMidnight) return false;
            if (!isSundayOpen && dt.getDay() === 0) return false;
            const iso = toIsoDate(dt);
            if (blockedDates.has(iso)) return false;
            const taken = takenByDate[iso] || [];
            if (allSlots.length > 0 && taken.length >= allSlots.length) return false;
            return true;
        }

        function updateSummaryText() {
            const dt = parseIsoDate(selectedDateIso);
            const dayName = fullDays[dt.getDay()];
            const monthShort = shortMonths[dt.getMonth()];
            const dayNum = dt.getDate();
            const yearNum = dt.getFullYear();

            if (step2DateLabel) {
                step2DateLabel.textContent = dayName + ", " + monthShort + " " + dayNum;
            }
            if (summaryDateEl) {
                summaryDateEl.textContent = dayName + ", " + monthShort + " " + dayNum + ", " + yearNum;
            }
            if (summaryTimeEl) {
                summaryTimeEl.textContent = selectedTimeSlot;
            }
            if (summaryVisitorsEl) {
                summaryVisitorsEl.textContent = visitorCount === 1 ? "1 visitor" : visitorCount + " visitors";
            }
            if (dateInput) dateInput.value = selectedDateIso;
            if (timeInput) timeInput.value = selectedTimeSlot;
            if (visitorInput) visitorInput.value = String(visitorCount);
            if (visitorDisplay) visitorDisplay.textContent = String(visitorCount);
            if (minusBtn) minusBtn.disabled = visitorCount <= 1;
            if (plusBtn) plusBtn.disabled = visitorCount >= 3;
        }

        function renderTimeSlots() {
            if (!timeSlotsHost) return;
            timeSlotsHost.innerHTML = "";

            const takenList = (takenByDate[selectedDateIso] || []).map(function (s) {
                return s.toLowerCase();
            });

            if (takenList.includes(selectedTimeSlot.toLowerCase())) {
                const fallback = allSlots.find(function (s) {
                    return !takenList.includes(s.toLowerCase());
                });
                if (fallback) {
                    selectedTimeSlot = fallback;
                }
            }

            allSlots.forEach(function (slot) {
                const btn = document.createElement("button");
                btn.type = "button";
                const isTaken = takenList.includes(slot.toLowerCase());
                const isSelected = !isTaken && slot.toLowerCase() === selectedTimeSlot.toLowerCase();

                if (isTaken) {
                    btn.className = "time-slot-pill is-taken";
                    btn.disabled = true;
                    btn.innerHTML = "<span class='slot-strike'>" + slot + "</span> <span class='slot-taken-tag'>Taken</span>";
                } else if (isSelected) {
                    btn.className = "time-slot-pill is-selected";
                    btn.innerHTML = "<span>&#10003;</span><span>" + slot + "</span>";
                } else {
                    btn.className = "time-slot-pill";
                    btn.textContent = slot;
                }

                if (!isTaken) {
                    btn.addEventListener("click", function () {
                        selectedTimeSlot = slot;
                        renderTimeSlots();
                        updateSummaryText();
                    });
                }

                timeSlotsHost.appendChild(btn);
            });
        }

        function renderCalendar() {
            if (!calDaysGrid || !calMonthLabel) return;

            calMonthLabel.textContent = monthNames[displayedMonth] + " " + displayedYear;

            const isCurrentOrPastMonth =
                displayedYear < todayMidnight.getFullYear() ||
                (displayedYear === todayMidnight.getFullYear() && displayedMonth <= todayMidnight.getMonth());

            if (prevMonthBtn) {
                prevMonthBtn.disabled = isCurrentOrPastMonth;
            }

            calDaysGrid.innerHTML = "";

            const firstOfMonth = new Date(displayedYear, displayedMonth, 1);
            const startDow = firstOfMonth.getDay();
            const daysInMonth = new Date(displayedYear, displayedMonth + 1, 0).getDate();

            for (let empty = 0; empty < startDow; empty++) {
                const spacer = document.createElement("div");
                spacer.className = "cal-day-empty";
                calDaysGrid.appendChild(spacer);
            }

            for (let day = 1; day <= daysInMonth; day++) {
                const cellDate = new Date(displayedYear, displayedMonth, day);
                const iso = toIsoDate(cellDate);
                const available = isDateAvailable(cellDate);
                const isSelected = iso === selectedDateIso;

                const btn = document.createElement("button");
                btn.type = "button";
                btn.textContent = String(day);

                if (isSelected) {
                    btn.className = "cal-day-btn is-selected";
                } else if (available) {
                    btn.className = "cal-day-btn is-available";
                } else {
                    btn.className = "cal-day-btn is-unavailable";
                    btn.disabled = true;
                }

                if (available) {
                    btn.addEventListener("click", function () {
                        selectedDateIso = iso;
                        renderCalendar();
                        renderTimeSlots();
                        updateSummaryText();
                    });
                }

                calDaysGrid.appendChild(btn);
            }
        }

        if (prevMonthBtn) {
            prevMonthBtn.addEventListener("click", function () {
                displayedMonth -= 1;
                if (displayedMonth < 0) {
                    displayedMonth = 11;
                    displayedYear -= 1;
                }
                renderCalendar();
            });
        }

        if (nextMonthBtn) {
            nextMonthBtn.addEventListener("click", function () {
                displayedMonth += 1;
                if (displayedMonth > 11) {
                    displayedMonth = 0;
                    displayedYear += 1;
                }
                renderCalendar();
            });
        }

        if (minusBtn) {
            minusBtn.addEventListener("click", function () {
                if (visitorCount > 1) {
                    visitorCount -= 1;
                    updateSummaryText();
                }
            });
        }

        if (plusBtn) {
            plusBtn.addEventListener("click", function () {
                if (visitorCount < 3) {
                    visitorCount += 1;
                    updateSummaryText();
                }
            });
        }

        renderCalendar();
        renderTimeSlots();
        updateSummaryText();
    }

    document.querySelectorAll(".js-open-landlord-reschedule").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const bookingId = btn.getAttribute("data-booking-id") || "";
            const dateIso = btn.getAttribute("data-date-iso") || "";
            const timeSlot = btn.getAttribute("data-time-slot") || "";
            const studentName = btn.getAttribute("data-student-name") || "student";

            const idInput = document.getElementById("rescheduleModalBookingId");
            const dateField = document.getElementById("rescheduleModalDateInput");
            const slotSelect = document.getElementById("rescheduleModalSlotSelect");
            const studentSpan = document.getElementById("rescheduleModalStudentName");

            if (idInput) idInput.value = bookingId;
            if (dateField) dateField.value = dateIso;
            if (slotSelect && timeSlot) slotSelect.value = timeSlot;
            if (studentSpan) studentSpan.textContent = studentName;
        });
    });

    const landlordCalRoot = document.getElementById("landlordBookingsCalendarApp");
    if (landlordCalRoot) {
        const monthNames = [
            "January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"
        ];
        const shortMonths = [
            "Jan", "Feb", "Mar", "Apr", "May", "Jun",
            "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
        ];
        const shortDays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

        const rawBookings = JSON.parse(landlordCalRoot.getAttribute("data-calendar-bookings") || "[]");
        const blockedSet = new Set(JSON.parse(landlordCalRoot.getAttribute("data-blocked-dates") || "[]"));
        const todayIsoAttr = landlordCalRoot.getAttribute("data-today-iso") || "";

        const monthLabelEl = document.getElementById("landlordCalMonthLabel");
        const gridEl = document.getElementById("landlordCalDaysGrid");
        const prevBtn = document.getElementById("landlordCalPrevBtn");
        const nextBtn = document.getElementById("landlordCalNextBtn");
        const todayBtn = document.getElementById("landlordCalTodayBtn");
        const selectedTitleEl = document.getElementById("landlordCalSelectedDateTitle");
        const selectedCountEl = document.getElementById("landlordCalSelectedCount");
        const agendaListEl = document.getElementById("landlordCalAgendaList");

        function toIso(dt) {
            const y = dt.getFullYear();
            const m = String(dt.getMonth() + 1).padStart(2, "0");
            const d = String(dt.getDate()).padStart(2, "0");
            return y + "-" + m + "-" + d;
        }

        function parseIso(iso) {
            const parts = (iso || "").split("-");
            if (parts.length !== 3) {
                const nowLocal = new Date();
                return new Date(nowLocal.getFullYear(), nowLocal.getMonth(), nowLocal.getDate());
            }
            return new Date(parseInt(parts[0], 10), parseInt(parts[1], 10) - 1, parseInt(parts[2], 10));
        }

        const todayDt = parseIso(todayIsoAttr);
        const todayIso = toIso(todayDt);

        const bookingsByDate = {};
        rawBookings.forEach(function (b) {
            if (!b || !b.dateIso) return;
            if (!bookingsByDate[b.dateIso]) {
                bookingsByDate[b.dateIso] = [];
            }
            bookingsByDate[b.dateIso].push(b);
        });

        const upcomingDates = Object.keys(bookingsByDate)
            .filter(function (iso) { return iso >= todayIso; })
            .sort();

        let selectedIso = upcomingDates.length > 0 ? upcomingDates[0] : todayIso;
        const initialDt = parseIso(selectedIso);
        let viewYear = initialDt.getFullYear();
        let viewMonth = initialDt.getMonth();

        function escapeHtml(str) {
            return String(str || "")
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;");
        }

        function renderAgenda() {
            if (!agendaListEl || !selectedTitleEl || !selectedCountEl) return;

            const dt = parseIso(selectedIso);
            selectedTitleEl.textContent = shortDays[dt.getDay()] + ", " + shortMonths[dt.getMonth()] + " " + dt.getDate() + ", " + dt.getFullYear();

            const items = bookingsByDate[selectedIso] || [];
            selectedCountEl.textContent = items.length === 1 ? "1 viewing" : items.length + " viewings";
            agendaListEl.innerHTML = "";

            if (items.length === 0) {
                const emptyDiv = document.createElement("div");
                emptyDiv.className = "landlord-cal-empty";
                emptyDiv.textContent = blockedSet.has(selectedIso)
                    ? "This date is blocked from student bookings."
                    : "No viewings scheduled on this day.";
                agendaListEl.appendChild(emptyDiv);
                return;
            }

            items.forEach(function (item) {
                const rowBtn = document.createElement("button");
                rowBtn.type = "button";
                rowBtn.className = "landlord-cal-agenda-item";

                const statusClass = item.status === "Pending"
                    ? "viewing-status-pending"
                    : (item.status === "Confirmed" ? "viewing-status-confirmed" : "viewing-status-completed");

                rowBtn.innerHTML =
                    "<div class='landlord-cal-agenda-top'>" +
                        "<span class='landlord-cal-agenda-time'>" + escapeHtml(item.timeSlot) + "</span>" +
                        "<span class='viewing-status-badge " + statusClass + "'>" + escapeHtml(item.status) + "</span>" +
                    "</div>" +
                    "<div class='landlord-cal-agenda-sub'><strong>" + escapeHtml(item.studentName) + "</strong> &middot; " +
                        escapeHtml(item.listingTitle) + " (" + escapeHtml(item.visitorLabel) + ")</div>";

                rowBtn.addEventListener("click", function () {
                    document.querySelectorAll(".landlord-booking-card.is-calendar-highlighted").forEach(function (c) {
                        c.classList.remove("is-calendar-highlighted");
                    });

                    const cardEl = document.getElementById("booking-card-" + item.bookingId);
                    if (cardEl) {
                        cardEl.classList.add("is-calendar-highlighted");
                        cardEl.scrollIntoView({ behavior: "smooth", block: "center" });
                    }
                });

                agendaListEl.appendChild(rowBtn);
            });
        }

        function renderLandlordCalendar() {
            if (!gridEl || !monthLabelEl) return;

            monthLabelEl.textContent = monthNames[viewMonth] + " " + viewYear;
            gridEl.innerHTML = "";

            const firstDay = new Date(viewYear, viewMonth, 1).getDay();
            const totalDays = new Date(viewYear, viewMonth + 1, 0).getDate();

            for (let e = 0; e < firstDay; e++) {
                const spacer = document.createElement("div");
                spacer.className = "cal-day-empty";
                gridEl.appendChild(spacer);
            }

            for (let day = 1; day <= totalDays; day++) {
                const cellDate = new Date(viewYear, viewMonth, day);
                const iso = toIso(cellDate);
                const dayBookings = bookingsByDate[iso] || [];
                const hasConfirmed = dayBookings.some(function (b) { return b.status === "Confirmed" || b.status === "Completed"; });
                const hasPending = dayBookings.some(function (b) { return b.status === "Pending"; });
                const isBlocked = blockedSet.has(iso);
                const isSelected = iso === selectedIso;
                const isToday = iso === todayIso;

                const btn = document.createElement("button");
                btn.type = "button";

                let cls = "landlord-cal-day";
                if (isBlocked) cls += " is-blocked";
                if (isToday) cls += " is-today";
                if (isSelected) cls += " is-selected";
                btn.className = cls;

                let dotsHtml = "";
                if (hasConfirmed) {
                    dotsHtml += "<span class='landlord-cal-dot is-confirmed'></span>";
                }
                if (hasPending) {
                    dotsHtml += "<span class='landlord-cal-dot is-pending'></span>";
                }
                if (!hasConfirmed && !hasPending && isBlocked) {
                    dotsHtml += "<span class='landlord-cal-dot is-blocked'></span>";
                }

                btn.innerHTML =
                    "<span>" + day + "</span>" +
                    "<span class='landlord-cal-dots-row'>" + dotsHtml + "</span>";

                btn.addEventListener("click", function () {
                    selectedIso = iso;
                    renderLandlordCalendar();
                    renderAgenda();
                });

                gridEl.appendChild(btn);
            }
        }

        if (prevBtn) {
            prevBtn.addEventListener("click", function () {
                viewMonth -= 1;
                if (viewMonth < 0) {
                    viewMonth = 11;
                    viewYear -= 1;
                }
                renderLandlordCalendar();
            });
        }

        if (nextBtn) {
            nextBtn.addEventListener("click", function () {
                viewMonth += 1;
                if (viewMonth > 11) {
                    viewMonth = 0;
                    viewYear += 1;
                }
                renderLandlordCalendar();
            });
        }

        if (todayBtn) {
            todayBtn.addEventListener("click", function () {
                viewYear = todayDt.getFullYear();
                viewMonth = todayDt.getMonth();
                selectedIso = todayIso;
                renderLandlordCalendar();
                renderAgenda();
            });
        }

        renderLandlordCalendar();
        renderAgenda();
    }
});