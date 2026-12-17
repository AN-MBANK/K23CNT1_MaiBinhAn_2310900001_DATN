// @ts-nocheck
(() => {
    const scriptElement = document.currentScript;

    document.addEventListener("DOMContentLoaded", async () => {
        const numberFormat = new Intl.NumberFormat("vi-VN");

        const setText = (id, value) => {
            const element = document.getElementById(id);
            if (element) element.textContent = value ?? "0";
        };

        const escapeHtml = (value) => String(value ?? "").replace(/[&<>"']/g, (char) => ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#039;"
        }[char]));

        const formatDate = (value) => {
            if (!value) return "-";
            const date = new Date(value);
            if (Number.isNaN(date.getTime())) return "-";
            return date.toLocaleString("vi-VN");
        };

        const roleContainer = document.getElementById("adminRoleStatistics");
        const activityContainer = document.getElementById("adminRecentActivities");

        try {
            const endpoint = scriptElement?.dataset.endpointDashboardData;
            if (!endpoint) throw new Error("Thiếu endpoint DashboardData trong thẻ script.");

            const response = await fetch(endpoint, {
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) throw new Error(`Không thể tải dữ liệu quản trị (HTTP ${response.status}).`);

            const data = await response.json();
            if (data.success === false) throw new Error(data.message || "Dữ liệu Dashboard không hợp lệ.");

            const statistics = data.statistics ?? {};
            setText("adminTotalUsers", numberFormat.format(statistics.totalUsers ?? 0));
            setText("adminActiveUsers", numberFormat.format(statistics.activeUsers ?? 0));
            setText("adminLockedUsers", numberFormat.format(statistics.lockedUsers ?? 0));
            setText("adminTotalRoles", numberFormat.format(statistics.totalRoles ?? 0));
            setText("adminActiveSummary", numberFormat.format(statistics.activeUsers ?? 0));
            setText("adminLockedSummary", numberFormat.format(statistics.lockedUsers ?? 0));
            setText("adminTotalSummary", numberFormat.format(statistics.totalUsers ?? 0));

            const roles = data.roleStatistics ?? [];
            if (roleContainer) {
                if (roles.length === 0) {
                    roleContainer.innerHTML = '<div class="admin-data-empty">Chưa có dữ liệu phân bổ vai trò.</div>';
                } else {
                    const maxCount = Math.max(...roles.map(role => Number(role.count ?? 0)), 1);
                    roleContainer.innerHTML = roles.map(role => {
                        const count = Number(role.count ?? 0);
                        const percent = Math.round((count / maxCount) * 100);
                        return `
                            <div class="admin-role-item">
                                <div class="admin-role-info">
                                    <span>${escapeHtml(role.role)}</span>
                                    <strong>${numberFormat.format(count)}</strong>
                                </div>
                                <div class="admin-role-track">
                                    <span style="width:${percent}%"></span>
                                </div>
                            </div>`;
                    }).join("");
                }
            }

            const activities = data.recentActivities ?? [];
            if (activityContainer) {
                if (activities.length === 0) {
                    activityContainer.innerHTML = `
                        <tr><td colspan="5"><div class="admin-table-empty">Chưa có hoạt động nào được ghi nhận.</div></td></tr>`;
                } else {
                    activityContainer.innerHTML = activities.map(item => `
                        <tr>
                            <td>${escapeHtml(item.actor || "Tài khoản không xác định")}</td>
                            <td>${escapeHtml(item.action || "-")}</td>
                            <td>${escapeHtml(item.entity || "-")}</td>
                            <td>${escapeHtml(item.details || "-")}</td>
                            <td>${escapeHtml(formatDate(item.createdAt))}</td>
                        </tr>`).join("");
                }
            }
        } catch (error) {
            console.error("MBA Admin Dashboard:", error);
            ["adminTotalUsers", "adminActiveUsers", "adminLockedUsers", "adminTotalRoles",
             "adminActiveSummary", "adminLockedSummary", "adminTotalSummary"]
                .forEach(id => setText(id, "-"));

            if (roleContainer) {
                roleContainer.innerHTML = '<div class="admin-data-error">Không thể tải thống kê. Vui lòng thử tải lại trang.</div>';
            }
            if (activityContainer) {
                activityContainer.innerHTML = '<tr><td colspan="5"><div class="admin-table-empty">Không thể tải nhật ký hoạt động.</div></td></tr>';
            }
        }
    });
})();
