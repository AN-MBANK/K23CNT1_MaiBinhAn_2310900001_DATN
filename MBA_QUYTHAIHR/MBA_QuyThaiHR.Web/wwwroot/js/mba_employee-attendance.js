// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

document.addEventListener("DOMContentLoaded", function () {

            const monthInput = document.getElementById("emaMonth");
            const dateFromInput = document.getElementById("emaDateFrom");
            const dateToInput = document.getElementById("emaDateTo");
            const statusInput = document.getElementById("emaStatus");

            const searchButton = document.getElementById("emaSearch");
            const exportButton = document.getElementById("emaExport");

            const rowsContainer = document.getElementById("emaAttendanceRows");

            let currentPage = 1;
            let totalPages = 0;

            const attendanceUrl = scriptElement?.dataset.endpointAttendanceData;
            const exportUrl = scriptElement?.dataset.endpointExportAttendance;

            function escapeHtml(value) {
                return String(value ?? "").replace(/[&<>"']/g, function (char) {
                    return {
                        "&": "&amp;",
                        "<": "&lt;",
                        ">": "&gt;",
                        '"': "&quot;",
                        "'": "&#39;"
                    }[char];
                });
            }

            function showMessage(message) {
                rowsContainer.innerHTML = `
                    <tr>
                        <td colspan="7">
                            <div class="ema-empty">
                                <div class="ema-empty-icon">
                                    <i class="bi bi-calendar-x"></i>
                                </div>
                                <strong>${escapeHtml(message)}</strong>
                                <span>Please try again.</span>
                            </div>
                        </td>
                    </tr>`;
            }

            function getStatusClass(status) {
                const classes = {
                    ontime: "ontime",
                    late: "late",
                    absent: "absent",
                    leave: "leave",
                    holiday: "holiday",
                    pending: "pending"
                };

                return classes[status] || "pending";
            }

            function renderRows(items) {

                if (!items || items.length === 0) {
                    showMessage("No attendance records");
                    return;
                }

                rowsContainer.innerHTML = items.map(item => `
                    <tr>
                        <td>${escapeHtml(item.workDate)}</td>
                        <td>${escapeHtml(item.shiftName)}</td>
                        <td>${escapeHtml(item.checkIn)}</td>
                        <td>${escapeHtml(item.checkOut)}</td>
                        <td>${escapeHtml(item.totalHours)}</td>
                        <td>
                            <span class="ema-attendance-status ${getStatusClass(item.status)}">
                                ${escapeHtml(item.statusText)}
                            </span>
                        </td>
                        <td>${escapeHtml(item.note || "—")}</td>
                    </tr>
                `).join("");
            }

            function updateStatistics(statistics) {

                document.getElementById("emaPresentDays").textContent =
                    statistics.presentDays ?? 0;

                document.getElementById("emaLateArrivals").textContent =
                    statistics.lateArrivals ?? 0;

                document.getElementById("emaEarlyDepartures").textContent =
                    statistics.earlyDepartures ?? 0;

                document.getElementById("emaTotalWorkingHours").textContent =
                    `${statistics.totalWorkingHours ?? "0"} h`;
            }

            function updateToday(today) {

                const statusElement =
                    document.getElementById("emaTodayStatus");

                const statusTextElement =
                    document.getElementById("emaTodayStatusText");

                const dotElement =
                    document.getElementById("emaTodayDot");

                if (!today) {
                    statusElement.textContent = "No attendance schedule";
                    statusTextElement.textContent =
                        "There is no scheduled shift for today.";

                    dotElement.className = "ema-status-dot";

                    document.getElementById("emaTodayCheckIn").textContent = "—";
                    document.getElementById("emaTodayCheckOut").textContent = "—";
                    document.getElementById("emaTodayWorkingHours").textContent = "—";

                    return;
                }

                statusElement.textContent = today.statusText || "Attendance Information";

                statusTextElement.textContent =
                    "Your attendance status for today.";

                dotElement.className =
                    `ema-status-dot ${getStatusClass(today.status)}`;

                document.getElementById("emaTodayCheckIn").textContent =
                    today.checkIn || "—";

                document.getElementById("emaTodayCheckOut").textContent =
                    today.checkOut || "—";

                document.getElementById("emaTodayWorkingHours").textContent =
                    today.workingHours ? `${today.workingHours} h` : "—";
            }

            function updatePagination(pagination) {

                currentPage = pagination.page || 1;
                totalPages = pagination.totalPages || 0;

                const total = pagination.totalRecords || 0;
                const pageSize = pagination.pageSize || 10;

                const firstRecord = total === 0
                    ? 0
                    : ((currentPage - 1) * pageSize) + 1;

                const lastRecord = Math.min(currentPage * pageSize, total);

                document.getElementById("emaPaginationInfo").textContent =
                    total === 0
                        ? "No records to display"
                        : `Showing ${firstRecord}-${lastRecord} of ${total} records`;

                document.getElementById("emaPageInfo").textContent =
                    `${currentPage} / ${totalPages}`;

                document.getElementById("emaPrevPage").disabled =
                    currentPage <= 1;

                document.getElementById("emaNextPage").disabled =
                    currentPage >= totalPages || totalPages === 0;
            }

            async function loadAttendance() {

                rowsContainer.innerHTML = `
                    <tr>
                        <td colspan="7">
                            <div class="ema-empty">
                                <strong>Loading...</strong>
                            </div>
                        </td>
                    </tr>`;

                const params = new URLSearchParams();

                params.set("month", monthInput.value);
                params.set("page", currentPage);

                if (dateFromInput.value)
                    params.set("dateFrom", dateFromInput.value);

                if (dateToInput.value)
                    params.set("dateTo", dateToInput.value);

                if (statusInput.value)
                    params.set("status", statusInput.value);

                try {

                    const response = await fetch(
                        `${attendanceUrl}?${params.toString()}`,
                        {
                            method: "GET",
                            headers: {
                                "X-Requested-With": "XMLHttpRequest"
                            }
                        }
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Unable to load attendance data."
                        );
                    }

                    updateStatistics(result.statistics);
                    updateToday(result.todayAttendance);
                    renderRows(result.data);
                    updatePagination(result.pagination);

                } catch (error) {

                    console.error("Attendance API error:", error);

                    showMessage(error.message || "Unable to load attendance data.");
                }
            }

            searchButton.addEventListener("click", function () {
                currentPage = 1;
                loadAttendance();
            });

            monthInput.addEventListener("change", function () {
                currentPage = 1;
                loadAttendance();
            });

            document.getElementById("emaPrevPage")
                .addEventListener("click", function () {

                    if (currentPage > 1) {
                        currentPage--;
                        loadAttendance();
                    }
                });

            document.getElementById("emaNextPage")
                .addEventListener("click", function () {

                    if (currentPage < totalPages) {
                        currentPage++;
                        loadAttendance();
                    }
                });

            exportButton.addEventListener("click", function () {

                const params = new URLSearchParams();

                params.set("month", monthInput.value);

                if (dateFromInput.value)
                    params.set("dateFrom", dateFromInput.value);

                if (dateToInput.value)
                    params.set("dateTo", dateToInput.value);

                if (statusInput.value)
                    params.set("status", statusInput.value);

                if (!exportUrl) { showMessage("Thiếu endpoint ExportAttendance."); return; }
            window.location.href = `${exportUrl}?${params.toString()}`;
            });

            loadAttendance();
        });
