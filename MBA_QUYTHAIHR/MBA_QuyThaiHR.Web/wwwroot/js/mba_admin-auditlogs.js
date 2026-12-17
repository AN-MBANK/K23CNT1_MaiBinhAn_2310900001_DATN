const scriptElement = document.currentScript;

// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {

    const apiUrl = scriptElement?.getAttribute("data-endpoint-audit-logs-data");

    const tableBody = document.getElementById("maalTableBody");
    const mobileList = document.getElementById("maalMobileList");
    const keywordInput = document.getElementById("maalKeyword");
    const actionInput = document.getElementById("maalAction");
    const fromInput = document.getElementById("maalFromDate");
    const toInput = document.getElementById("maalToDate");

    const modal = document.getElementById("maalDetailModal");
    const detailContent = document.getElementById("maalDetailContent");

    let activities = [];

    function escapeHtml(value) {
        return String(value ?? "").replace(/[&<>"']/g, char => ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#39;"
        })[char]);
    }

    function formatDate(value) {
        if (!value) return "—";

        const date = new Date(value);

        if (Number.isNaN(date.getTime())) return "—";

        return date.toLocaleString("vi-VN");
    }

    function actionLabel(action) {
        const labels = {
            Create: "Tạo mới",
            Update: "Cập nhật",
            Lock: "Khóa tài khoản",
            Unlock: "Mở khóa",
            Login: "Đăng nhập",
            Logout: "Đăng xuất"
        };

        return labels[action] || action || "Khác";
    }

    function actionClass(action) {
        const classes = {
            Create: "create",
            Update: "update",
            Lock: "lock",
            Unlock: "unlock",
            Login: "login",
            Logout: "logout"
        };

        return classes[action] || "other";
    }

    function renderStats(data) {
        document.getElementById("maalTotal").textContent = data.length;
        document.getElementById("maalCreate").textContent =
            data.filter(x => x.action === "Create").length;
        document.getElementById("maalUpdate").textContent =
            data.filter(x => x.action === "Update").length;
        document.getElementById("maalLock").textContent =
            data.filter(x => ["Lock", "Unlock"].includes(x.action)).length;
    }

    function renderRows(data) {
        if (!data.length) {
            tableBody.innerHTML = `
                <tr>
                    <td colspan="6" class="maal-empty">
                        Không tìm thấy nhật ký hoạt động.
                    </td>
                </tr>`;

            mobileList.innerHTML = `
                <div class="maal-empty">Không có dữ liệu.</div>`;

            return;
        }

        tableBody.innerHTML = data.map(item => `
            <tr>
                <td>
                    <strong>${escapeHtml(item.actor)}</strong>
                </td>
                <td>
                    <span class="maal-action ${actionClass(item.action)}">
                        ${escapeHtml(actionLabel(item.action))}
                    </span>
                </td>
                <td>${escapeHtml(item.entity)}</td>
                <td class="maal-details">
                    ${escapeHtml(item.details || "—")}
                </td>
                <td>${escapeHtml(formatDate(item.createdAt))}</td>
                <td>
                    <button class="maal-view-btn"
                            type="button"
                            data-view="${item.auditLogId}">
                        <i class="bi bi-eye"></i>
                    </button>
                </td>
            </tr>
        `).join("");

        mobileList.innerHTML = data.map(item => `
            <div class="maal-mobile-card">
                <div class="maal-mobile-top">
                    <strong>${escapeHtml(item.actor)}</strong>
                    <span class="maal-action ${actionClass(item.action)}">
                        ${escapeHtml(actionLabel(item.action))}
                    </span>
                </div>
                <p>${escapeHtml(item.entity)} · ${escapeHtml(item.details || "—")}</p>
                <small>${escapeHtml(formatDate(item.createdAt))}</small>
                <button type="button"
                        class="maal-view-btn"
                        data-view="${item.auditLogId}">
                    <i class="bi bi-eye"></i> Xem chi tiết
                </button>
            </div>
        `).join("");
    }

    function applyFilters() {
        const keyword = keywordInput.value.trim().toLowerCase();
        const action = actionInput.value;
        const from = fromInput.value;
        const to = toInput.value;

        const filtered = activities.filter(item => {
            const searchText = [
                item.actor,
                item.action,
                item.entity,
                item.entityId,
                item.details,
                item.ipAddress
            ].join(" ").toLowerCase();

            if (keyword && !searchText.includes(keyword)) return false;
            if (action && item.action !== action) return false;

            if (item.createdAt) {
                const date = new Date(item.createdAt);

                if (from && date < new Date(from + "T00:00:00")) {
                    return false;
                }

                if (to && date > new Date(to + "T23:59:59.999")) {
                    return false;
                }
            }

            return true;
        });

        renderStats(filtered);
        renderRows(filtered);

        document.getElementById("maalResultCount").textContent =
            `${filtered.length} bản ghi`;
    }

    async function loadActivities() {
        tableBody.innerHTML = `
            <tr>
                <td colspan="6" class="maal-empty">
                    Đang tải dữ liệu...
                </td>
            </tr>`;

        try {
            const response = await fetch(apiUrl);

            if (!response.ok) {
                throw new Error("Không thể tải nhật ký hoạt động.");
            }

            const result = await response.json();

            if (!result.success) {
                throw new Error(result.message || "Có lỗi xảy ra.");
            }

            activities = result.activities || [];
            applyFilters();

        } catch (error) {
            console.error(error);

            tableBody.innerHTML = `
                <tr>
                    <td colspan="6" class="maal-empty">
                        ${escapeHtml(error.message)}
                    </td>
                </tr>`;
        }
    }

    function openDetail(id) {
        const item = activities.find(x => x.auditLogId == id);
        if (!item) return;

        detailContent.innerHTML = `
            <div class="maal-detail-grid">
                <div>
                    <label>Mã nhật ký</label>
                    <strong>#${escapeHtml(item.auditLogId)}</strong>
                </div>
                <div>
                    <label>Người thực hiện</label>
                    <strong>${escapeHtml(item.actor)}</strong>
                </div>
                <div>
                    <label>Hành động</label>
                    <strong>${escapeHtml(actionLabel(item.action))}</strong>
                </div>
                <div>
                    <label>Đối tượng</label>
                    <strong>${escapeHtml(item.entity)}</strong>
                </div>
                <div>
                    <label>ID đối tượng</label>
                    <strong>${escapeHtml(item.entityId || "—")}</strong>
                </div>
                <div>
                    <label>Địa chỉ IP</label>
                    <strong>${escapeHtml(item.ipAddress || "—")}</strong>
                </div>
                <div>
                    <label>Thời gian</label>
                    <strong>${escapeHtml(formatDate(item.createdAt))}</strong>
                </div>
                <div class="maal-detail-full">
                    <label>Nội dung chi tiết</label>
                    <p>${escapeHtml(item.details || "Không có nội dung.")}</p>
                </div>
            </div>`;

        modal.classList.add("show");
    }

    document.addEventListener("click", function (event) {
        const button = event.target.closest("[data-view]");

        if (button) {
            openDetail(button.dataset.view);
        }
    });

    keywordInput.addEventListener("input", applyFilters);
    actionInput.addEventListener("change", applyFilters);
    fromInput.addEventListener("change", applyFilters);
    toInput.addEventListener("change", applyFilters);

    document.getElementById("maalRefresh")
        .addEventListener("click", loadActivities);

    document.getElementById("maalClose")
        .addEventListener("click", () => modal.classList.remove("show"));

    modal.addEventListener("click", event => {
        if (event.target === modal) {
            modal.classList.remove("show");
        }
    });

    loadActivities();
});
