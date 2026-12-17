const scriptElement = document.currentScript;

// @ts-nocheck

        document.addEventListener("DOMContentLoaded", function () {

            const accountBody = document.getElementById("maaAccountBody");
            const mobileList = document.getElementById("maaMobileList");

            const searchInput = document.getElementById("maaSearch");
            const roleFilter = document.getElementById("maaRoleFilter");
            const statusFilter = document.getElementById("maaStatusFilter");

            const detailModal = document.getElementById("maaDetailModal");
            const detailContent = document.getElementById("maaDetailContent");
            const createModal = document.getElementById("maaCreateModal");
            const createForm = document.getElementById("maaCreateForm");
            const createError = document.getElementById("maaCreateError");
            const createSubmit = document.getElementById("maaCreateSubmit");
            const editModal = document.getElementById("maaEditModal");
            const editForm = document.getElementById("maaEditForm");
            const editError = document.getElementById("maaEditError");
            const editSubmit = document.getElementById("maaEditSubmit");
            const token = document.querySelector(
                'input[name="__RequestVerificationToken"]'
            ).value;

            const numberFormat = new Intl.NumberFormat("vi-VN");

            let accounts = [];

            const escapeHtml = value => String(value ?? "")
                .replaceAll("&", "&amp;")
                .replaceAll("<", "&lt;")
                .replaceAll(">", "&gt;")
                .replaceAll('"', "&quot;")
                .replaceAll("'", "&#039;");

            function getStatus(account) {
                return account.isLocked ? "locked" : "active";
            }

            function renderStatistics() {

                const total = accounts.length;
                const locked = accounts.filter(x => x.isLocked).length;
                const active = total - locked;

                document.getElementById("maaTotal").textContent =
                    numberFormat.format(total);

                document.getElementById("maaActive").textContent =
                    numberFormat.format(active);

                document.getElementById("maaLocked").textContent =
                    numberFormat.format(locked);
            }

            function getFilteredAccounts() {

                const keyword = searchInput.value.trim().toLowerCase();
                const role = roleFilter.value;
                const status = statusFilter.value;

                return accounts.filter(account => {

                    const matchesKeyword =
                        !keyword ||
                        (account.userName ?? "").toLowerCase().includes(keyword) ||
                        (account.email ?? "").toLowerCase().includes(keyword);

                    const matchesRole =
                        !role || (account.roles ?? []).includes(role);

                    const matchesStatus =
                        !status || getStatus(account) === status;

                    return matchesKeyword && matchesRole && matchesStatus;
                });
            }

            function renderAccounts() {

                const filtered = getFilteredAccounts();

                document.getElementById("maaVisibleCount").textContent =
                    numberFormat.format(filtered.length);

                if (filtered.length === 0) {

                    const empty = `
                        <div class="maa-empty">
                            <i class="bi bi-search"></i>
                            Không tìm thấy tài khoản phù hợp.
                        </div>`;

                    accountBody.innerHTML = `
                        <tr>
                            <td colspan="6">${empty}</td>
                        </tr>`;

                    mobileList.innerHTML = empty;
                    return;
                }

                accountBody.innerHTML = filtered.map(account => {

                    const roles = (account.roles ?? [])
                        .map(role => `
                            <span class="maa-role-badge">
                                ${escapeHtml(role)}
                            </span>
                        `).join("");

                    const status = account.isLocked
                        ? `<span class="maa-status locked">
                               <i class="bi bi-lock-fill"></i> Đang bị khóa
                           </span>`
                        : `<span class="maa-status active">
                               <i class="bi bi-check-circle-fill"></i> Hoạt động
                           </span>`;

                    const actionLabel = account.isLocked
                        ? "Mở khóa"
                        : "Khóa tài khoản";

                    const actionIcon = account.isLocked
                        ? "bi-unlock"
                        : "bi-lock";

                    const actionClass = account.isLocked
                        ? "maa-unlock-btn"
                        : "maa-lock-btn";

                    return `
                        <tr>
                            <td>
                                <div class="maa-user-cell">
                                    <span class="maa-avatar">
                                        <i class="bi bi-person"></i>
                                    </span>
                                    <strong>${escapeHtml(account.userName || "—")}</strong>
                                </div>
                            </td>

                            <td>${escapeHtml(account.email || "—")}</td>

                            <td>${escapeHtml(account.phoneNumber || "—")}</td>

                            <td>
                                <div class="maa-role-list">
                                    ${roles || '<span>Chưa có vai trò</span>'}
                                </div>
                            </td>

                            <td>${status}</td>

                            <td>
                                <div class="maa-actions">
                                           <button type="button"
                                                class="maa-detail-btn"
                                                data-detail="${escapeHtml(account.id)}"
                                                title="Xem chi tiết">
                                            <i class="bi bi-eye"></i>
                                        </button>

                                        ${!(account.roles ?? []).includes("Admin") ? `
                                            <button type="button"
                                                    class="maa-edit-btn"
                                                    data-edit="${escapeHtml(account.id)}"
                                                    title="Chỉnh sửa tài khoản">
                                                <i class="bi bi-pencil-square"></i>
                                            </button>
                                        ` : ""}

                                    <button type="button"
                                            class="${actionClass}"
                                            data-lock="${escapeHtml(account.id)}"
                                            data-locked="${account.isLocked}"
                                            title="${actionLabel}">
                                        <i class="bi ${actionIcon}"></i>
                                    </button>
                                </div>
                            </td>
                        </tr>
                    `;
                }).join("");

                mobileList.innerHTML = filtered.map(account => {

                    const roles = (account.roles ?? [])
                        .map(role => `<span class="maa-role-badge">${escapeHtml(role)}</span>`)
                        .join("");

                    return `
                        <article class="maa-mobile-card">

                            <div class="maa-mobile-card-top">
                                <strong>${escapeHtml(account.userName || "—")}</strong>

                                ${account.isLocked
                                    ? '<span class="maa-status locked">Đang bị khóa</span>'
                                    : '<span class="maa-status active">Hoạt động</span>'}
                            </div>

                            <p>${escapeHtml(account.email || "—")}</p>

                            <div class="maa-role-list">${roles}</div>

                            <div class="maa-mobile-actions">

                                <button type="button"
                                        class="maa-detail-btn"
                                        data-detail="${escapeHtml(account.id)}">
                                    <i class="bi bi-eye"></i>
                                    Chi tiết
                                </button>
                                ${!(account.roles ?? []).includes("Admin") ? `
                                <button type="button"
                                        class="maa-edit-btn"
                                        data-edit="${escapeHtml(account.id)}">
                                    <i class="bi bi-pencil-square"></i>
                                    Chỉnh sửa
                                </button>
                            ` : ""}
                                <button type="button"
                                        class="${account.isLocked ? "maa-unlock-btn" : "maa-lock-btn"}"
                                        data-lock="${escapeHtml(account.id)}"
                                        data-locked="${account.isLocked}">
                                    <i class="bi ${account.isLocked ? "bi-unlock" : "bi-lock"}"></i>
                                    ${account.isLocked ? "Mở khóa" : "Khóa"}
                                </button>

                            </div>

                        </article>
                    `;
                }).join("");
            }

            async function loadAccounts() {

                accountBody.innerHTML = `
                    <tr>
                        <td colspan="6">
                            <div class="maa-empty">
                                <i class="bi bi-arrow-repeat"></i>
                                Đang tải dữ liệu...
                            </div>
                        </td>
                    </tr>`;

                try {

                    const response = await fetch(
                        scriptElement?.getAttribute("data-endpoint-accounts-data")
                    );

                    if (!response.ok) {
                        throw new Error("HTTP " + response.status);
                    }

                    const data = await response.json();

                    if (!data.success) {
                        throw new Error(data.message || "Không tải được tài khoản.");
                    }

                    accounts = data.accounts ?? [];

                    renderStatistics();
                    renderAccounts();

                } catch (error) {

                    console.error("Accounts Error:", error);

                    accountBody.innerHTML = `
                        <tr>
                            <td colspan="6">
                                <div class="maa-empty maa-error">
                                    Không thể tải danh sách tài khoản.
                                    ${escapeHtml(error.message)}
                                </div>
                            </td>
                        </tr>`;

                    mobileList.innerHTML = "";
                }
            }

            function showDetails(userId) {

                const account = accounts.find(x => x.id === userId);

                if (!account) return;

                const roles = (account.roles ?? [])
                    .map(role => `<span class="maa-role-badge">${escapeHtml(role)}</span>`)
                    .join("");

                detailContent.innerHTML = `

                    <div class="maa-detail-avatar">
                        <i class="bi bi-person-circle"></i>
                    </div>

                    <div class="maa-detail-row">
                        <span>Tên đăng nhập</span>
                        <strong>${escapeHtml(account.userName || "—")}</strong>
                    </div>

                    <div class="maa-detail-row">
                        <span>Email</span>
                        <strong>${escapeHtml(account.email || "—")}</strong>
                    </div>

                    <div class="maa-detail-row">
                        <span>Số điện thoại</span>
                        <strong>${escapeHtml(account.phoneNumber || "—")}</strong>
                    </div>

                    <div class="maa-detail-row">
                        <span>Vai trò</span>
                        <div class="maa-role-list">${roles || "Chưa có vai trò"}</div>
                    </div>

                    <div class="maa-detail-row">
                        <span>Trạng thái</span>
                        <strong>
                            ${account.isLocked ? "Đang bị khóa" : "Đang hoạt động"}
                        </strong>
                    </div>

                `;

                detailModal.classList.add("show");
            }

            async function setAccountLock(userId, lockAccount) {

                const account = accounts.find(x => x.id === userId);

                if (!account) return;

                const message = lockAccount
                    ? `Bạn có chắc muốn khóa tài khoản "${account.userName}"?`
                    : `Bạn có chắc muốn mở khóa tài khoản "${account.userName}"?`;

                if (!confirm(message)) return;

                try {

                    const body = new URLSearchParams();

                    body.append("userId", userId);
                    body.append("lockAccount", lockAccount);

                    const response = await fetch(
                        scriptElement?.getAttribute("data-endpoint-set-account-lock"),
                        {
                            method: "POST",
                            headers: {
                                "Content-Type": "application/x-www-form-urlencoded",
                                "RequestVerificationToken": token
                            },
                            body: body.toString()
                        }
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Không thể cập nhật trạng thái tài khoản."
                        );
                    }

                    alert(result.message);

                    await loadAccounts();

                } catch (error) {

                    console.error("SetAccountLock Error:", error);
                    alert(error.message);
                }
            }
                 // ==========================================
                // TẠO TÀI KHOẢN
                // ==========================================

                function openCreateModal() {
                    createForm.reset();
                    createError.style.display = "none";
                    createError.textContent = "";

                    createModal.classList.add("show");
                }

                function closeCreateModal() {
                    createModal.classList.remove("show");
                }

                async function createAccount(event) {
                    event.preventDefault();

                    createError.style.display = "none";
                    createError.textContent = "";

                    const userName = document
                        .getElementById("maaCreateUsername").value.trim();

                    const email = document
                        .getElementById("maaCreateEmail").value.trim();

                    const phoneNumber = document
                        .getElementById("maaCreatePhone").value.trim();

                    const role = document
                        .getElementById("maaCreateRole").value;

                    if (!userName || !email || !role) {
                        createError.textContent =
                            "Vui lòng nhập tên đăng nhập, email và chọn vai trò.";

                        createError.style.display = "block";
                        return;
                    }

                    const body = new URLSearchParams();

                    body.append("userName", userName);
                    body.append("email", email);
                    body.append("phoneNumber", phoneNumber);
                    body.append("role", role);

                    createSubmit.disabled = true;
                    createSubmit.innerHTML =
                        '<i class="bi bi-arrow-repeat"></i> Đang tạo...';

                    try {
                        const response = await fetch(
                            scriptElement?.getAttribute("data-endpoint-create-account"),
                            {
                                method: "POST",
                                headers: {
                                    "Content-Type": "application/x-www-form-urlencoded",
                                    "RequestVerificationToken": token
                                },
                                body: body.toString()
                            }
                        );

                        const result = await response.json();

                        if (!response.ok || !result.success) {
                            throw new Error(
                                result.message || "Không thể tạo tài khoản."
                            );
                        }

                        alert(result.message);

                        closeCreateModal();

                        await loadAccounts();

                    } catch (error) {
                        console.error("CreateAccount Error:", error);

                        createError.textContent = error.message;
                        createError.style.display = "block";

                    } finally {
                        createSubmit.disabled = false;
                        createSubmit.innerHTML =
                            '<i class="bi bi-person-plus"></i> Tạo tài khoản';
                    }
                }
                // ==========================================
                // CHỈNH SỬA TÀI KHOẢN
                // ==========================================

                function openEditModal(userId) {

                    const account = accounts.find(x => x.id === userId);

                    if (!account) return;

                    // Không cho chỉnh sửa Admin
                    if ((account.roles ?? []).includes("Admin")) {
                        alert("Không được chỉnh sửa tài khoản Admin.");
                        return;
                    }

                    document.getElementById("maaEditUserId").value = account.id;
                    document.getElementById("maaEditUsername").value =
                        account.userName ?? "";

                    document.getElementById("maaEditEmail").value =
                        account.email ?? "";

                    document.getElementById("maaEditPhone").value =
                        account.phoneNumber ?? "";

                    document.getElementById("maaEditRole").value =
                        account.roles?.[0] ?? "";

                    editError.style.display = "none";
                    editError.textContent = "";

                    editModal.classList.add("show");
                }

                function closeEditModal() {
                    editModal.classList.remove("show");
                }

                async function editAccount(event) {

                    event.preventDefault();

                    editError.style.display = "none";
                    editError.textContent = "";

                    const userId =
                        document.getElementById("maaEditUserId").value;

                    const email =
                        document.getElementById("maaEditEmail").value.trim();

                    const phoneNumber =
                        document.getElementById("maaEditPhone").value.trim();

                    const role =
                        document.getElementById("maaEditRole").value;

                    if (!userId || !email || !role) {
                        editError.textContent =
                            "Vui lòng nhập email và chọn vai trò.";

                        editError.style.display = "block";
                        return;
                    }

                    const body = new URLSearchParams();

                    body.append("userId", userId);
                    body.append("email", email);
                    body.append("phoneNumber", phoneNumber);
                    body.append("role", role);

                    editSubmit.disabled = true;
                    editSubmit.innerHTML =
                        '<i class="bi bi-arrow-repeat"></i> Đang lưu...';

                    try {

                        const response = await fetch(
                            scriptElement?.getAttribute("data-endpoint-edit-account"),
                            {
                                method: "POST",
                                headers: {
                                    "Content-Type": "application/x-www-form-urlencoded",
                                    "RequestVerificationToken": token
                                },
                                body: body.toString()
                            }
                        );

                        const result = await response.json();

                        if (!response.ok || !result.success) {
                            throw new Error(
                                result.message || "Không thể cập nhật tài khoản."
                            );
                        }

                        alert(result.message);

                        closeEditModal();

                        await loadAccounts();

                    } catch (error) {

                        console.error("EditAccount Error:", error);

                        editError.textContent = error.message;
                        editError.style.display = "block";

                    } finally {

                        editSubmit.disabled = false;
                        editSubmit.innerHTML =
                            '<i class="bi bi-check-lg"></i> Lưu thay đổi';
                    }
                }
            // ==========================================
            // SỰ KIỆN
            // ==========================================

            searchInput.addEventListener("input", renderAccounts);
            roleFilter.addEventListener("change", renderAccounts);
            statusFilter.addEventListener("change", renderAccounts);
            document.getElementById("maaEditClose")
                .addEventListener("click", closeEditModal);

            document.getElementById("maaEditCancel")
                .addEventListener("click", closeEditModal);

            editForm.addEventListener("submit", editAccount);

            editModal.addEventListener("click", function (event) {
                if (event.target === editModal) {
                    closeEditModal();
                }
            });
            document.getElementById("maaCreateBtn")
                .addEventListener("click", openCreateModal);

            document.getElementById("maaCreateClose")
                .addEventListener("click", closeCreateModal);

            document.getElementById("maaCreateCancel")
               .addEventListener("click", closeCreateModal);

            createForm.addEventListener("submit", createAccount);

            createModal.addEventListener("click", function (event) {
                if (event.target === createModal) {
                    closeCreateModal();
                }
            });
            document.getElementById("maaResetBtn")
                .addEventListener("click", function () {

                    searchInput.value = "";
                    roleFilter.value = "";
                    statusFilter.value = "";

                    renderAccounts();
                });

            document.getElementById("maaRefreshBtn")
                .addEventListener("click", loadAccounts);

            document.addEventListener("click", function (event) {

                const editButton = event.target.closest("[data-edit]");

                if (editButton) {
                    openEditModal(editButton.dataset.edit);
                    return;
                }

                const detailButton = event.target.closest("[data-detail]");

                if (detailButton) {
                    showDetails(detailButton.dataset.detail);
                    return;
                }

                const lockButton = event.target.closest("[data-lock]");

                if (lockButton) {
                    const isLocked = lockButton.dataset.locked === "true";

                    setAccountLock(
                        lockButton.dataset.lock,
                        !isLocked
                    );
                }
            });

            document.querySelectorAll("[data-close-modal]")
                .forEach(button => {
                    button.addEventListener("click", function () {
                        detailModal.classList.remove("show");
                    });
                });

            detailModal.addEventListener("click", function (event) {
                if (event.target === detailModal) {
                    detailModal.classList.remove("show");
                }
            });

            loadAccounts();

        });
    