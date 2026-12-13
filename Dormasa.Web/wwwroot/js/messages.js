document.addEventListener("DOMContentLoaded", function () {
    const chatBody = document.getElementById("chatScrollBody");
    if (chatBody) {
        chatBody.scrollTop = chatBody.scrollHeight;
    }

    const searchInput = document.getElementById("threadSearchInput");
    const threadRows = document.querySelectorAll(".thread-row");

    if (searchInput && threadRows.length > 0) {
        searchInput.addEventListener("input", function () {
            const query = searchInput.value.trim().toLowerCase();
            threadRows.forEach(function (row) {
                const haystack = (row.getAttribute("data-search") || "").toLowerCase();
                row.classList.toggle("d-none", query.length > 0 && !haystack.includes(query));
            });
        });
    }

    const attachBtn = document.getElementById("chatAttachBtn");
    const attachInput = document.getElementById("chatAttachmentInput");
    const attachChip = document.getElementById("attachmentChip");
    const attachName = document.getElementById("attachmentFileName");
    const clearAttachBtn = document.getElementById("clearAttachmentBtn");

    if (attachBtn && attachInput) {
        attachBtn.addEventListener("click", function () {
            attachInput.click();
        });

        attachInput.addEventListener("change", function () {
            const file = attachInput.files && attachInput.files[0] ? attachInput.files[0] : null;
            if (file && attachChip && attachName) {
                attachName.textContent = file.name;
                attachChip.classList.remove("d-none");
            } else if (attachChip) {
                attachChip.classList.add("d-none");
            }
        });
    }

    if (clearAttachBtn && attachInput && attachChip) {
        clearAttachBtn.addEventListener("click", function () {
            attachInput.value = "";
            attachChip.classList.add("d-none");
        });
    }

    const composerForm = document.getElementById("chatComposerForm");
    const messageInput = document.getElementById("chatMessageInput");

    if (composerForm && messageInput) {
        composerForm.addEventListener("submit", function (e) {
            const hasText = messageInput.value.trim().length > 0;
            const hasFile = Boolean(attachInput && attachInput.files && attachInput.files.length > 0);
            if (!hasText && !hasFile) {
                e.preventDefault();
                messageInput.focus();
            }
        });
    }
});