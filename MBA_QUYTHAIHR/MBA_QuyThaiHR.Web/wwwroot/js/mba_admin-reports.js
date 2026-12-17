const scriptElement = document.currentScript;

// @ts-nocheck

    document.addEventListener("DOMContentLoaded", async function () {

        const numberFormat = new Intl.NumberFormat("vi-VN");

        const periodSelect = document.getElementById("adrPeriod");
        const entitySelect = document.getElementById("adrEntity");
        const actionSelect = document.getElementById("adrAction");
        const activityBody = document.getElementById("adrActivityBody");

        let dashboardData = null;
        let visibleActivities = [];

        // ==========================================
        // 1. HÀM HỖ TRỢ
        // ==========================================

        const escapeHtml = (value) => String(value ?? "")
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#039;");

        const formatDate = (value) => {
            if (!value) return "—";

            const date = new Date(value);

            return Number.isNaN(date.getTime())
                ? "—"
                : date.toLocaleString("vi-VN");
        };

        const getActivityDate = item => {
            const date = new Date(item.createdAt);

            return Number.isNaN(date.getTime())
                ? null
                : date;
        };

        // ==========================================
        // 2. RENDER NHẬT KÝ HOẠT ĐỘNG
        // ==========================================

        function renderActivities() {

            if (!dashboardData) return;

            const all = dashboardData.recentActivities ?? [];

            const now = new Date();

            const period = periodSelect.value;
            const selectedEntity = entitySelect.value;
            const selectedAction = actionSelect.value;

            visibleActivities = all.filter(item => {

                const date = getActivityDate(item);

                // Lọc theo thời gian
                if (period === "today") {

                    if (!date ||
                        date.toDateString() !== now.toDateString()) {
                        return false;
                    }

                } else if (period !== "all") {

                    const days = Number(period);

                    const from = new Date();
                    from.setDate(now.getDate() - days);

                    if (!date || date < from) {
                        return false;
                    }
                }

                // Lọc theo đối tượng tác động
                if (selectedEntity &&
                    item.entity !== selectedEntity) {
                    return false;
                }

                // Lọc theo loại thao tác
                if (selectedAction &&
                    item.action !== selectedAction) {
                    return false;
                }

                return true;
            });

            // Không có dữ liệu phù hợp
            if (visibleActivities.length === 0) {

                activityBody.innerHTML = `
                    <tr>
                        <td colspan="6">
                            <div class="adr-table-empty">
                                <i class="bi bi-search"></i>
                                <strong>Không tìm thấy hoạt động phù hợp</strong>
                                <span>Thử thay đổi điều kiện lọc.</span>
                            </div>
                        </td>
                    </tr>`;

            } else {

                activityBody.innerHTML = visibleActivities.map(item => `
                    <tr>
                        <td>
                            ${escapeHtml(item.actor || "Tài khoản không xác định")}
                        </td>

                        <td>
                            ${escapeHtml(item.action || "—")}
                        </td>

                        <td>
                            ${escapeHtml(item.entity || "—")}
                        </td>

                        <td>
                            ${escapeHtml(item.entityId || "—")}
                        </td>

                        <td>
                            ${escapeHtml(item.details || "—")}
                        </td>

                        <td>
                            ${escapeHtml(formatDate(item.createdAt))}
                        </td>
                    </tr>
                `).join("");
            }
        }

        // ==========================================
        // 3. TẢI DỮ LIỆU TỪ ADMIN CONTROLLER
        // ==========================================

        try {

            const response = await fetch(
                scriptElement?.getAttribute("data-endpoint-dashboard-data")
            );

            if (!response.ok) {
                throw new Error(
                    "Không thể tải dữ liệu báo cáo. HTTP " + response.status
                );
            }

            dashboardData = await response.json();

            if (!dashboardData.success) {
                throw new Error(
                    "API không trả về dữ liệu thành công."
                );
            }

            // ==========================================
            // 4. THỐNG KÊ TÀI KHOẢN
            // ==========================================

            const statistics = dashboardData.statistics ?? {};

            const total = Number(statistics.totalUsers ?? 0);
            const active = Number(statistics.activeUsers ?? 0);
            const locked = Number(statistics.lockedUsers ?? 0);
            const totalRoles = Number(statistics.totalRoles ?? 0);
            const totalActivities = Number(statistics.totalActivities ?? 0);

            document.getElementById("reportTotalUsers").textContent =
                numberFormat.format(total);

            document.getElementById("reportActiveUsers").textContent =
                numberFormat.format(active);

            document.getElementById("reportLockedUsers").textContent =
                numberFormat.format(locked);

            document.getElementById("reportTotalRoles").textContent =
                numberFormat.format(totalRoles);

            document.getElementById("adrActivityCount").textContent =
                numberFormat.format(totalActivities);

            document.getElementById("adrUpdated").innerHTML =
                '<i class="bi bi-check-circle"></i> Dữ liệu vừa được cập nhật';

            // ==========================================
            // 5. PHÂN TÍCH PHÂN QUYỀN
            // ==========================================

            const roles = dashboardData.roleStatistics ?? [];

            const roleReport =
                document.getElementById("adrRoleReport");

            if (roles.length === 0) {

                roleReport.innerHTML = `
                    <article class="adr-category-card">
                        <div class="adr-category-content">
                            <h3>Chưa có dữ liệu vai trò</h3>
                            <p>Không tìm thấy thống kê phân quyền.</p>
                        </div>
                    </article>`;

            } else {

                roleReport.innerHTML = roles.map((role, index) => `

                    <article class="adr-category-card">

                        <div class="adr-category-icon ${
                            ["blue", "green", "orange", "purple"][index % 4]
                        }">
                            <i class="bi bi-shield-lock"></i>
                        </div>

                        <div class="adr-category-content">

                            <h3>${escapeHtml(role.role)}</h3>

                            <p>
                                ${numberFormat.format(role.count ?? 0)}
                                tài khoản thuộc vai trò này.
                            </p>

                            <span>ROLE STATISTICS</span>

                        </div>

                    </article>

                `).join("");
            }

            // ==========================================
            // 6. TRẠNG THÁI TÀI KHOẢN
            // ==========================================

            const activePercent = total > 0
                ? Math.round(active / total * 100)
                : 0;

            const lockedPercent = total > 0
                ? Math.round(locked / total * 100)
                : 0;

            document.getElementById("adrStatusReport").innerHTML = `

                <div class="adr-status-line">

                    <div>
                        <span>Đang hoạt động</span>

                        <strong>
                            ${numberFormat.format(active)}
                            (${activePercent}%)
                        </strong>
                    </div>

                    <div class="adr-status-track">
                        <span class="active"
                              style="width:${activePercent}%">
                        </span>
                    </div>

                </div>

                <div class="adr-status-line">

                    <div>
                        <span>Đang bị khóa</span>

                        <strong>
                            ${numberFormat.format(locked)}
                            (${lockedPercent}%)
                        </strong>
                    </div>

                    <div class="adr-status-track">
                        <span class="locked"
                              style="width:${lockedPercent}%">
                        </span>
                    </div>

                </div>

                <div class="adr-status-total">

                    <span>Tổng tài khoản</span>

                    <strong>
                        ${numberFormat.format(total)}
                    </strong>

                </div>

            `;

            // ==========================================
            // 7. LỌC ĐỐI TƯỢNG TÁC ĐỘNG
            // ==========================================

            const activities =
                dashboardData.recentActivities ?? [];

            const entityValues = [...new Set(
                activities
                    .map(item => item.entity)
                    .filter(Boolean)
            )];

            entitySelect.innerHTML =
                '<option value="">Tất cả đối tượng</option>' +

                entityValues.map(entity => `
                    <option value="${escapeHtml(entity)}">
                        ${escapeHtml(entity)}
                    </option>
                `).join("");

            // ==========================================
            // 8. LỌC LOẠI THAO TÁC
            // ==========================================

            const actionValues = [...new Set(
                activities
                    .map(item => item.action)
                    .filter(Boolean)
            )];

            actionSelect.innerHTML =
                '<option value="">Tất cả thao tác</option>' +

                actionValues.map(action => `
                    <option value="${escapeHtml(action)}">
                        ${escapeHtml(action)}
                    </option>
                `).join("");

            // ==========================================
            // 9. HIỂN THỊ NHẬT KÝ BAN ĐẦU
            // ==========================================

            renderActivities();

        } catch (error) {

            console.error("Admin Reports Error:", error);

            document.getElementById("adrUpdated").textContent =
                "Không thể tải dữ liệu";

            document.getElementById("adrRoleReport").innerHTML = `
                <article class="adr-category-card">
                    <div class="adr-category-content">
                        <h3>Lỗi tải dữ liệu</h3>
                        <p>${escapeHtml(error.message)}</p>
                    </div>
                </article>`;

            document.getElementById("adrStatusReport").innerHTML = `
                <div class="adr-chart-empty">
                    <strong>Không thể tải trạng thái tài khoản.</strong>
                </div>`;

            document.getElementById("adrActivityCount").textContent = "—";

            activityBody.innerHTML = `
                <tr>
                    <td colspan="6">
                        <div class="adr-table-empty">
                            Không thể tải nhật ký hoạt động.
                        </div>
                    </td>
                </tr>`;
        }

        // ==========================================
        // 10. ÁP DỤNG BỘ LỌC
        // ==========================================

        document.getElementById("adrApplyFilter")
            .addEventListener("click", renderActivities);

        // ==========================================
        // 11. XUẤT NHẬT KÝ CSV
        // ==========================================

        document.getElementById("adrExportBtn")
            .addEventListener("click", function () {

                if (!visibleActivities.length) {
                    alert("Không có dữ liệu để xuất.");
                    return;
                }

                const headers = [
                    "Người thực hiện",
                    "Thao tác",
                    "Đối tượng",
                    "Mã đối tượng",
                    "Chi tiết",
                    "Thời gian"
                ];

                const rows = visibleActivities.map(item => [
                    item.actor,
                    item.action,
                    item.entity,
                    item.entityId,
                    item.details,
                    formatDate(item.createdAt)
                ]);

                const csv = [headers, ...rows]
                    .map(row => row.map(value =>
                        `"${String(value ?? "").replaceAll('"', '""')}"`
                    ).join(","))
                    .join("\r\n");

                const blob = new Blob(
                    ["\uFEFF" + csv],
                    { type: "text/csv;charset=utf-8;" }
                );

                const url = URL.createObjectURL(blob);

                const link = document.createElement("a");

                link.href = url;
                link.download = "MBA-QuyThaiHR-System-Activity.csv";

                document.body.appendChild(link);
                link.click();
                link.remove();

                URL.revokeObjectURL(url);
            });

    });
