// @ts-check

/**
 * @typedef {Object} HRActivity
 * @property {string=} action
 * @property {string=} details
 * @property {string=} entity
 * @property {string=} createdAt
 */

/**
 * @typedef {Object} HRPendingItem
 * @property {string=} type
 * @property {string=} employee
 * @property {string=} content
 * @property {string=} date
 */

/**
 * @param {unknown} value
 * @returns {string}
 */
function formatNumber(value) {
    return Number(value ?? 0).toLocaleString("vi-VN");
}

/**
 * @param {string | Date | null | undefined} value
 * @returns {string}
 */
function formatDate(value) {
    if (!value) return "";

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return "";

    return date.toLocaleString("vi-VN", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit"
    });
}

/**
 * @param {string} tag
 * @param {string} className
 * @param {unknown} value
 * @returns {HTMLElement}
 */
function createTextElement(tag, className, value) {
    const element = document.createElement(tag);
    if (className) element.className = className;
    element.textContent = String(value ?? "");
    return element;
}

/**
 * @param {HTMLElement} container
 * @param {HRActivity[] | null | undefined} activities
 * @returns {void}
 */
function renderActivities(container, activities) {
    container.replaceChildren();

    if (!activities || activities.length === 0) {
        container.append(
            createTextElement("div", "hr-empty-icon", "📊"),
            createTextElement("strong", "", "Chưa có dữ liệu hoạt động"),
            createTextElement("p", "", "Thông tin hoạt động sẽ được hiển thị tại đây.")
        );
        return;
    }

    const list = document.createElement("div");
    list.className = "hr-dashboard-data-list";

    activities.forEach((item) => {
        const row = document.createElement("div");
        row.className = "hr-dashboard-data-item";

        const content = document.createElement("div");
        content.append(
            createTextElement("strong", "", item.action),
            createTextElement("p", "", item.details || item.entity || "")
        );

        row.append(
            content,
            createTextElement("small", "", formatDate(item.createdAt))
        );
        list.appendChild(row);
    });

    container.appendChild(list);
}

/**
 * @param {HTMLElement} container
 * @param {HRPendingItem[] | null | undefined} items
 * @returns {void}
 */
function renderNotifications(container, items) {
    container.replaceChildren();

    if (!items || items.length === 0) {
        container.append(
            createTextElement("div", "hr-empty-icon", "🔔"),
            createTextElement("strong", "", "Không có yêu cầu chờ xử lý"),
            createTextElement("p", "", "Tất cả yêu cầu hiện đã được xử lý.")
        );
        return;
    }

    const list = document.createElement("div");
    list.className = "hr-dashboard-data-list";

    items.forEach((item) => {
        const row = document.createElement("div");
        row.className = "hr-dashboard-data-item";

        const content = document.createElement("div");
        content.append(
            createTextElement("strong", "", item.type),
            createTextElement(
                "p",
                "",
                `${item.employee || "Nhân viên"} · ${item.content || "Không có ghi chú"}`
            )
        );

        row.append(
            content,
            createTextElement("small", "", formatDate(item.date))
        );
        list.appendChild(row);
    });

    container.appendChild(list);
}

document.addEventListener("DOMContentLoaded", async function () {
    const apiUrl = "/MBA_HR/DashboardData";

    try {
        const response = await fetch(apiUrl, {
            method: "GET",
            headers: { "Accept": "application/json" }
        });

        if (!response.ok) {
            throw new Error(`Không tải được Dashboard: HTTP ${response.status}`);
        }

        const result = await response.json();

        if (!result.success || !result.statistics) {
            throw new Error("Dữ liệu Dashboard không hợp lệ.");
        }

        const s = result.statistics;

        // 1. Bốn thẻ thống kê chính
        const statValues = document.querySelectorAll(
            ".hr-stat-card .hr-stat-content strong"
        );
        const statData = [
            s.totalEmployees,
            s.activeEmployees,
            s.pendingApprovals,
            s.todayAttendance
        ];

        statValues.forEach((element, index) => {
            if (statData[index] !== undefined) {
                element.textContent = formatNumber(statData[index]);
            }
        });

        // 2. Thống kê loại hợp đồng
        const infoItems = document.querySelectorAll(".hr-info-item");

        infoItems.forEach((item, index) => {
            const htmlItem = /** @type {HTMLElement} */ (item);
            const type = result.contractTypes?.[index];

            if (!type) {
                htmlItem.hidden = true;
                return;
            }

            htmlItem.hidden = false;

            const label = htmlItem.querySelector("span");
            const value = htmlItem.querySelector("strong");

            if (label) {
                label.textContent = type.contractType || "Chưa phân loại";
            }
            if (value) {
                value.textContent = formatNumber(type.count);
            }
        });

        // 3. Công việc nhân sự
        const taskValues = document.querySelectorAll(".hr-task-status");
        const taskData = [
            `${formatNumber(s.totalEmployees)} nhân viên`,
            `${formatNumber(s.todayAttendance)} nhân viên`,
            `${formatNumber(s.pendingLeaves)} yêu cầu`,
            `${formatNumber(s.activeContracts)} hợp đồng`
        ];

        taskValues.forEach((element, index) => {
            if (taskData[index] !== undefined) {
                element.textContent = taskData[index];
            }
        });

        // 4. Hoạt động nhân sự và thông báo
        const bottomPanels = document.querySelectorAll(".hr-bottom-grid .hr-panel");

        if (bottomPanels.length >= 2) {
            const activityContainer = bottomPanels[0].querySelector(".hr-empty-state");
            const notificationContainer = bottomPanels[1].querySelector(".hr-empty-state");

            if (activityContainer instanceof HTMLElement) {
                renderActivities(activityContainer, result.activities);
                if (result.activities?.length) {
                    activityContainer.classList.remove("hr-empty-state");
                }
            }

            if (notificationContainer instanceof HTMLElement) {
                renderNotifications(notificationContainer, result.pendingItems);
                if (result.pendingItems?.length) {
                    notificationContainer.classList.remove("hr-empty-state");
                }
            }
        }

        console.log("HR Dashboard loaded successfully.", result);
    } catch (error) {
        console.error("HR Dashboard error:", error);
    }
});
