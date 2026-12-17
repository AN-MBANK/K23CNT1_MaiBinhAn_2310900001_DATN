// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {
            const yearSelect = document.getElementById("reportYear");
            const departmentSelect = document.getElementById("reportDepartment");
            const applyButton = document.getElementById("reportApplyFilter");
            const exportButton = document.getElementById("reportExportButton");
            const departmentRows = document.getElementById("reportDepartmentRows");

            const grossElement = document.getElementById("reportTotalGross");
            const netElement = document.getElementById("reportTotalNet");
            const deductionElement = document.getElementById("reportTotalDeduction");
            const allowanceElement = document.getElementById("reportTotalAllowance");
            const trendChart = document.getElementById("payrollTrendChart");
            const compositionChart =
                document.getElementById("payrollCompositionChart");

            const moneyFormat = new Intl.NumberFormat("vi-VN", {
                maximumFractionDigits: 0
            });

            function formatMoney(value) {
                return moneyFormat.format(Number(value || 0)) + " ₫";
            }

            function escapeHtml(value) {
                return String(value ?? "").replace(/[&<>"']/g, ch => ({
                    "&": "&amp;",
                    "<": "&lt;",
                    ">": "&gt;",
                    '"': "&quot;",
                    "'": "&#39;"
                })[ch]);
            }

            async function loadDepartments() {
                try {
                    const response = await fetch(
                        "/MBA_Accountant/ReportDepartmentsData"
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error("Không tải được danh sách phòng ban.");
                    }

                    departmentSelect.innerHTML =
                        '<option value="">Tất cả phòng ban</option>';

                    (result.data || []).forEach(department => {
                        const option = document.createElement("option");

                        option.value = department.departmentId;
                        option.textContent = department.departmentName;

                        departmentSelect.appendChild(option);
                    });
                } catch (error) {
                    console.error("Report departments:", error);
                    alert(error.message);
                }
            }

            async function loadReport() {
                try {
                    applyButton.disabled = true;
                    applyButton.innerHTML =
                        '<i class="bi bi-hourglass-split"></i> Đang tải...';

                    const params = new URLSearchParams();

                    if (yearSelect.value) {
                        params.set("year", yearSelect.value);
                    }

                    if (departmentSelect.value) {
                        params.set("departmentId", departmentSelect.value);
                    }

                    const response = await fetch(
                        `/MBA_Accountant/ReportsData?${params.toString()}`
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Không tải được báo cáo."
                        );
                    }

                    renderStatistics(result.statistics);
                    renderDepartmentTable(result.departmentData);

                    renderPayrollTrend(result.monthlyData);
                    renderPayrollComposition(result.statistics);

                } catch (error) {
                    console.error("Reports data:", error);

                    departmentRows.innerHTML = `
                        <tr>
                            <td colspan="6">
                                <div class="acp-empty">
                                    <strong>Không tải được báo cáo</strong>
                                    <span>${escapeHtml(error.message)}</span>
                                </div>
                            </td>
                        </tr>`;

                    alert(error.message);

                } finally {
                    applyButton.disabled = false;
                    applyButton.innerHTML =
                        '<i class="bi bi-search"></i> Áp dụng';
                }
            }

            function renderStatistics(data) {
                data = data || {};

                grossElement.textContent =
                    formatMoney(data.totalGrossSalary);

                netElement.textContent =
                    formatMoney(data.totalNetSalary);

                deductionElement.textContent =
                    formatMoney(data.totalDeduction);

                allowanceElement.textContent =
                    formatMoney(data.totalAllowance);
            }

            function renderDepartmentTable(data) {
                departmentRows.innerHTML = "";

                if (!data || data.length === 0) {
                    departmentRows.innerHTML = `
                        <tr>
                            <td colspan="6">
                                <div class="acp-empty">
                                    <i class="bi bi-clipboard-data"></i>
                                    <strong>Chưa có dữ liệu báo cáo</strong>
                                    <span>
                                        Chưa có bảng lương nào được duyệt và chốt
                                        phù hợp với bộ lọc.
                                    </span>
                                </div>
                            </td>
                        </tr>`;
                    return;
                }

                data.forEach(item => {
                    const row = document.createElement("tr");

                    row.innerHTML = `
                        <td>
                            <strong>
                                ${escapeHtml(item.departmentName)}
                            </strong>
                        </td>
                        <td>${item.employeeCount || 0}</td>
                        <td>${formatMoney(item.baseSalary)}</td>
                        <td>${formatMoney(item.allowanceAndBonus)}</td>
                        <td>${formatMoney(item.deduction)}</td>
                        <td>
                            <strong>
                                ${formatMoney(item.netSalary)}
                            </strong>
                        </td>`;

                    departmentRows.appendChild(row);
                });
            }
            function renderPayrollTrend(data) {
                if (!data || data.length === 0) {
                    trendChart.innerHTML = `
                        <div class="acp-chart-empty">
                            <i class="bi bi-bar-chart-line"></i>
                            <strong>Chưa có dữ liệu báo cáo</strong>
                            <span>Chưa có dữ liệu lương theo tháng.</span>
                        </div>`;
                    return;
                }

                const width = 560;
                const height = 230;

                const left = 65;
                const right = 25;
                const top = 20;
                const bottom = 45;

                const chartWidth = width - left - right;
                const chartHeight = height - top - bottom;

                const maxValue = Math.max(
                    ...data.map(x => Math.max(
                        Number(x.totalGrossSalary || 0),
                        Number(x.totalNetSalary || 0)
                    ))
                );

                const scaleMax = maxValue > 0 ? maxValue * 1.15 : 1;

                const getX = index => {
                    if (data.length === 1) return left + chartWidth / 2;

                    return left + index * chartWidth / (data.length - 1);
                };

                const getY = value =>
                    top + chartHeight -
                    (Number(value || 0) / scaleMax) * chartHeight;

                const grossPoints = data.map((item, index) =>
                    `${getX(index)},${getY(item.totalGrossSalary)}`
                ).join(" ");

                const netPoints = data.map((item, index) =>
                    `${getX(index)},${getY(item.totalNetSalary)}`
                ).join(" ");

                let grid = "";

                for (let i = 0; i <= 4; i++) {
                    const y = top + i * chartHeight / 4;
                    const value = scaleMax * (4 - i) / 4;

                    grid += `
                        <line x1="${left}" y1="${y}"
                              x2="${width - right}" y2="${y}"
                              stroke="#e2e8f0"
                              stroke-dasharray="4 4"/>

                        <text x="${left - 10}" y="${y + 4}"
                              text-anchor="end"
                              font-size="10"
                              fill="#94a3b8">
                            ${moneyFormat.format(value / 1000000)}tr
                        </text>`;
                }

                let points = "";

                data.forEach((item, index) => {
                    const x = getX(index);
                    const grossY = getY(item.totalGrossSalary);
                    const netY = getY(item.totalNetSalary);

                    const monthLabel =
                        `${String(item.month).padStart(2, "0")}/${item.year}`;

                    points += `
                        <circle cx="${x}" cy="${grossY}" r="5"
                                fill="#2563eb" stroke="white" stroke-width="2">
                            <title>${monthLabel}: Quỹ lương ${formatMoney(item.totalGrossSalary)}</title>
                        </circle>

                        <circle cx="${x}" cy="${netY}" r="5"
                                fill="#10b981" stroke="white" stroke-width="2">
                            <title>${monthLabel}: Thực nhận ${formatMoney(item.totalNetSalary)}</title>
                        </circle>

                        <text x="${x}" y="${height - 12}"
                              text-anchor="middle"
                              font-size="11"
                              fill="#64748b">
                            ${monthLabel}
                        </text>`;
                });

                trendChart.innerHTML = `
                    <svg viewBox="0 0 ${width} ${height}"
                         role="img"
                         aria-label="Biểu đồ biến động quỹ lương theo tháng">

                        ${grid}

                        <polyline points="${grossPoints}"
                            fill="none"
                            stroke="#2563eb"
                            stroke-width="3"
                            stroke-linecap="round"
                            stroke-linejoin="round"/>

                        <polyline points="${netPoints}"
                            fill="none"
                            stroke="#10b981"
                            stroke-width="3"
                            stroke-linecap="round"
                            stroke-linejoin="round"/>

                        ${points}
                    </svg>

                    <div class="acp-chart-legend">
                        <div class="acp-chart-legend-item">
                            <span class="acp-chart-legend-dot"
                                  style="background:#2563eb"></span>
                            Tổng quỹ lương
                        </div>

                        <div class="acp-chart-legend-item">
                            <span class="acp-chart-legend-dot"
                                  style="background:#10b981"></span>
                            Lương thực nhận
                        </div>
                    </div>`;
            }
            function renderPayrollComposition(data) {
                    const net = Number(data?.totalNetSalary || 0);
                    const deduction = Number(data?.totalDeduction || 0);
                    const total = net + deduction;

                    if (total <= 0) {
                        compositionChart.innerHTML = `
                            <div class="acp-chart-empty">
                                <i class="bi bi-pie-chart"></i>
                                <strong>Chưa có dữ liệu báo cáo</strong>
                                <span>Chưa có chi phí lương để phân tích.</span>
                            </div>`;
                        return;
                    }

                    const radius = 68;
                    const circumference = 2 * Math.PI * radius;

                    const netLength = circumference * net / total;
                    const deductionLength = circumference * deduction / total;

                    const netPercent = (net / total * 100).toFixed(1);
                    const deductionPercent =
                        (deduction / total * 100).toFixed(1);

                    compositionChart.innerHTML = `
                        <svg viewBox="0 0 320 220"
                             role="img"
                             aria-label="Biểu đồ cơ cấu chi phí lương">

                            <circle cx="160" cy="105" r="${radius}"
                                    fill="none"
                                    stroke="#e2e8f0"
                                    stroke-width="25"/>

                            <circle cx="160" cy="105" r="${radius}"
                                    fill="none"
                                    stroke="#2563eb"
                                    stroke-width="25"
                                    stroke-dasharray="${netLength} ${circumference}"
                                    transform="rotate(-90 160 105)"/>

                            <circle cx="160" cy="105" r="${radius}"
                                    fill="none"
                                    stroke="#f59e0b"
                                    stroke-width="25"
                                    stroke-dasharray="${deductionLength} ${circumference}"
                                    stroke-dashoffset="${-netLength}"
                                    transform="rotate(-90 160 105)"/>

                            <text x="160" y="100"
                                  text-anchor="middle"
                                  class="acp-chart-center">
                                ${formatMoney(total)}
                            </text>

                            <text x="160" y="120"
                                  text-anchor="middle"
                                  class="acp-chart-center-label">
                                Tổng quỹ lương
                            </text>
                        </svg>

                        <div class="acp-chart-legend">
                            <div class="acp-chart-legend-item">
                                <span class="acp-chart-legend-dot"
                                      style="background:#2563eb"></span>
                                Thực nhận: ${netPercent}%
                            </div>

                            <div class="acp-chart-legend-item">
                                <span class="acp-chart-legend-dot"
                                      style="background:#f59e0b"></span>
                                Khấu trừ: ${deductionPercent}%
                            </div>
                        </div>`;
                }
            applyButton.addEventListener("click", loadReport);

            yearSelect.addEventListener("change", loadReport);
            departmentSelect.addEventListener("change", loadReport);
            // Xuất báo cáo Excel
            exportButton.addEventListener("click", function () {
                const params = new URLSearchParams();

                if (yearSelect.value) {
                    params.set("year", yearSelect.value);
                }

                if (departmentSelect.value) {
                    params.set("departmentId", departmentSelect.value);
                }

                window.location.href =
                    `/MBA_Accountant/ExportReports?${params.toString()}`;
            });

            async function initialize() {
                await loadDepartments();
                await loadReport();
            }

            initialize();
        });
