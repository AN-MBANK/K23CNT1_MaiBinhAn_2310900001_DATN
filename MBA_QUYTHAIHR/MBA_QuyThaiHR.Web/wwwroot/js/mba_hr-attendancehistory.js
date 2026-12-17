// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

const attendanceDataUrl =
        'scriptElement?.getAttribute("data-endpoint-attendancehistorydata")';

    const attendanceExportUrl =
        'scriptElement?.getAttribute("data-endpoint-exportattendancehistory")';

    let currentPage = 1;
    let totalPages = 0;

    const monthInput = document.getElementById("hrahMonth");
    const employeeSelect = document.getElementById("hrahEmployee");
    const departmentSelect = document.getElementById("hrahDepartment");
    const statusSelect = document.getElementById("hrahStatus");

    const tableBody =
        document.getElementById("attendanceTableBody");

    function escapeHtml(value) {
        return String(value ?? "").replace(/[&<>"']/g, char => ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#039;"
        })[char]);
    }

    function getFilters() {
        return {
            month: monthInput.value,
            employeeId: employeeSelect.value,
            departmentId: departmentSelect.value,
            status: statusSelect.value
        };
    }

    function buildQuery(page = 1) {
        const params = new URLSearchParams();

        const filters = getFilters();

        Object.entries(filters).forEach(([key, value]) => {
            if (value !== "") {
                params.append(key, value);
            }
        });

        params.append("page", page);

        return params.toString();
    }

    function renderOptions(select, items, defaultText) {
        const selectedValue = select.value;

        select.innerHTML =
            `<option value="">${defaultText}</option>`;

        items.forEach(item => {
            const option = document.createElement("option");

            option.value = item.id;

            option.textContent =
                item.code
                    ? `${item.code} - ${item.name}`
                    : item.name;

            select.appendChild(option);
        });

        if ([...select.options].some(
            option => option.value === selectedValue)) {
            select.value = selectedValue;
        }
    }

    function getStatusBadge(status, statusText) {
        const classes = {
            ontime: "bg-success",
            late: "bg-warning text-dark",
            absent: "bg-danger",
            pending: "bg-secondary",
            leave: "bg-info text-dark",
            holiday: "bg-primary"
        };

        const badgeClass =
            classes[status] || "bg-secondary";

        return `<span class="badge ${badgeClass}">
                    ${escapeHtml(statusText)}
                </span>`;
    }

    function renderTable(items) {
        if (!items || items.length === 0) {
            tableBody.innerHTML = `
                <tr>
                    <td colspan="9">
                        <div class="hrah-empty">
                            <i class="bi bi-calendar2-x"></i>
                            <strong>Không có lịch sử chấm công</strong>
                            <span>Không tìm thấy dữ liệu phù hợp với điều kiện tra cứu.</span>
                        </div>
                    </td>
                </tr>`;

            return;
        }

        tableBody.innerHTML = items.map(item => `
            <tr>
                <td>${escapeHtml(item.workDate)}</td>
                <td>${escapeHtml(item.employeeName)}</td>
                <td>${escapeHtml(item.employeeCode)}</td>
                <td>${escapeHtml(item.departmentName)}</td>
                <td>${escapeHtml(item.shiftName)}</td>
                <td>${escapeHtml(item.checkIn)}</td>
                <td>${escapeHtml(item.checkOut)}</td>
                <td>${escapeHtml(item.totalHours)}</td>
                <td>
                    ${getStatusBadge(item.status, item.statusText)}
                </td>
            </tr>
        `).join("");
    }

    function renderStatistics(statistics) {
        document.getElementById("statTotal").textContent =
            statistics.total ?? 0;

        document.getElementById("statOntime").textContent =
            statistics.ontime ?? 0;

        document.getElementById("statLate").textContent =
            statistics.late ?? 0;

        document.getElementById("statAbsent").textContent =
            statistics.absent ?? 0;
    }

    function renderPagination(pagination) {
        currentPage = pagination.page;
        totalPages = pagination.totalPages;

        document.getElementById("paginationInfo").textContent =
            `Hiển thị ${pagination.totalRecords} lượt ca`;

        document.getElementById("paginationPage").textContent =
            `${currentPage} / ${totalPages}`;

        document.getElementById("btnPrev").disabled =
            currentPage <= 1;

        document.getElementById("btnNext").disabled =
            currentPage >= totalPages || totalPages === 0;
    }

    async function loadAttendanceHistory(page = 1) {
        tableBody.innerHTML = `
            <tr>
                <td colspan="9">
                    <div class="hrah-empty">
                        <i class="bi bi-arrow-repeat"></i>
                        <strong>Đang tải dữ liệu...</strong>
                        <span>Vui lòng chờ trong giây lát.</span>
                    </div>
                </td>
            </tr>`;

        try {
            const response = await fetch(
                `${attendanceDataUrl}?${buildQuery(page)}`,
                {
                    method: "GET",
                    headers: {
                        "X-Requested-With": "XMLHttpRequest"
                    }
                }
            );

            if (!response.ok) {
                throw new Error("Không thể tải dữ liệu lịch sử chấm công.");
            }

            const result = await response.json();

            if (!result.success) {
                throw new Error("API trả về dữ liệu không hợp lệ.");
            }

            renderTable(result.data);
            renderStatistics(result.statistics);
            renderPagination(result.pagination);

            if (result.filters) {
                renderOptions(
                    employeeSelect,
                    result.filters.employees,
                    "Tất cả nhân viên"
                );

                renderOptions(
                    departmentSelect,
                    result.filters.departments,
                    "Tất cả phòng ban"
                );
            }
        }
        catch (error) {
            console.error(error);

            tableBody.innerHTML = `
                <tr>
                    <td colspan="9">
                        <div class="hrah-empty">
                            <i class="bi bi-exclamation-circle"></i>
                            <strong>Không thể tải dữ liệu</strong>
                            <span>${escapeHtml(error.message)}</span>
                        </div>
                    </td>
                </tr>`;
        }
    }

    document.getElementById("btnSearch")
        .addEventListener("click", () => {
            loadAttendanceHistory(1);
        });

    document.getElementById("btnPrev")
        .addEventListener("click", () => {
            if (currentPage > 1) {
                loadAttendanceHistory(currentPage - 1);
            }
        });

    document.getElementById("btnNext")
        .addEventListener("click", () => {
            if (currentPage < totalPages) {
                loadAttendanceHistory(currentPage + 1);
            }
        });

    document.getElementById("btnExport")
        .addEventListener("click", () => {
            const filters = new URLSearchParams();

            Object.entries(getFilters()).forEach(([key, value]) => {
                if (value !== "") {
                    filters.append(key, value);
                }
            });

            window.location.href =
                `${attendanceExportUrl}?${filters.toString()}`;
        });

    // Tải dữ liệu khi mở trang
    loadAttendanceHistory(1);
