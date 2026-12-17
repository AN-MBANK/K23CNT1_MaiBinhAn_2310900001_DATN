document.addEventListener("DOMContentLoaded", async function () {
    const dashboard = document.querySelector('.accountant-dashboard');
    const url = dashboard ? dashboard.getAttribute('data-dashboard-url') : null;

    if (!url) {
        console.error('Không tìm thấy URL DashboardData.');
        return;
    }
    /**
     * @param {number | string | null | undefined} value
     */
    function money(value) {
        return new Intl.NumberFormat("vi-VN", {
            style: "currency",
            currency: "VND",
            maximumFractionDigits: 0
        }).format(Number(value || 0));
    }

    /**
     * @param {string} id
     * @param {string | number | null | undefined} value
     */
    function setText(id, value) {
        const element = document.getElementById(id);

        if (element) {
            element.textContent = String(value ?? "");
        }
    }

    /**
     * @param {string | number | null | undefined} value
     */
    function escapeHtml(value) {
        return String(value ?? "").replace(/[&<>"']/g, function (char) {
            return ({
                "&": "&amp;",
                "<": "&lt;",
                ">": "&gt;",
                '"': "&quot;",
                "'": "&#39;"
            })[char] || char;
        });
    }

    /**
     * @param {string | Date | null | undefined} value
     */
    function formatDate(value) {
        if (!value) return "—";
        return new Date(value).toLocaleDateString("vi-VN");
    }

    try {
        const response = await fetch(url);

        if (!response.ok) {
            throw new Error("Không thể tải dữ liệu Dashboard.");
        }

        const result = await response.json();

        if (!result.success) {
            throw new Error(result.message || "Dữ liệu không hợp lệ.");
        }

        const s = result.statistics;
        const ps = result.payrollStatistics;

        // Tổng quan tài chính
        setText("accTotalGrossSalary", money(s.totalGrossSalary));
        setText("accPaidAmount", money(s.paidAmount));
        setText("accPendingAmount", money(s.pendingAmount));
        setText("accPayrollCount", s.payrollCount);

        // Trạng thái bảng lương
        setText("accUnprocessedCount", ps.unprocessed);
        setText("accProcessingCount", ps.processing);
        setText("accCompletedCount", ps.completed);

        // Thông tin thanh toán
        setText("accPaidTransactionAmount", money(s.paidAmount));
        setText("accPendingTransactionAmount", money(s.pendingTransactionAmount));
        setText("accTransactionCount", s.totalTransactionCount);

        // Biểu đồ bảng lương
        const chartItems = [
            {
                value: ps.unprocessed,
                bar: "accChartUnprocessed",
                label: "accChartUnprocessedValue"
            },
            {
                value: ps.processing,
                bar: "accChartProcessing",
                label: "accChartProcessingValue"
            },
            {
                value: ps.completed,
                bar: "accChartCompleted",
                label: "accChartCompletedValue"
            }
        ];

        let maxCount = 1;

        for (const item of chartItems) {
            maxCount = Math.max(maxCount, Number(item.value || 0));
        }

        for (const item of chartItems) {
            const value = Number(item.value || 0);
            const bar = document.getElementById(item.bar);

            setText(item.label, value);

            if (bar instanceof HTMLElement) {
                bar.style.width = value === 0
                    ? "0%"
                    : `${value / maxCount * 100}%`;
            }
        }

        // Bảng lương gần đây
        const payrollBody = document.getElementById("accRecentPayrollBody");

        if (!(payrollBody instanceof HTMLTableSectionElement)) {
            throw new Error("Không tìm thấy bảng lương gần đây.");
        }

        if (result.recentPayrolls.length > 0) {
            let payrollHtml = "";

            for (const p of result.recentPayrolls) {
                payrollHtml += `
                    <tr>
                        <td>${String(p.payrollMonth).padStart(2, "0")}/${p.payrollYear}</td>
                        <td>${p.employeeCount}</td>
                        <td>${money(p.totalAmount)}</td>
                        <td>${escapeHtml(p.status)}</td>
                    </tr>
                `;
            }

            payrollBody.innerHTML = payrollHtml;
        } else {
            payrollBody.innerHTML = `
                <tr>
                    <td colspan="4">
                        <div class="acc-table-empty">
                            <strong>Chưa có bảng lương</strong>
                        </div>
                    </td>
                </tr>
            `;
        }

        // Hoạt động kế toán
        const activityBox = document.getElementById("accRecentActivities");

        if (!(activityBox instanceof HTMLElement)) {
            throw new Error("Không tìm thấy khu vực hoạt động kế toán.");
        }

        if (result.recentPayments.length > 0) {
            let paymentHtml = "";

            for (const p of result.recentPayments) {
                paymentHtml += `
                    <div class="acc-activity-item">
                        <div class="acc-activity-icon">💳</div>

                        <div class="acc-activity-info">
                            <strong>${escapeHtml(p.employeeName)}</strong>

                            <span>
                                Thanh toán kỳ
                                ${String(p.payrollMonth).padStart(2, "0")}/${p.payrollYear}
                                · ${escapeHtml(p.status)}
                            </span>

                            <small>${formatDate(p.paymentDate)}</small>
                        </div>

                        <strong>${money(p.amount)}</strong>
                    </div>
                `;
            }

            activityBox.innerHTML = paymentHtml;
        } else {
            activityBox.innerHTML = `
                <div class="acc-empty-state">
                    <strong>Chưa có giao dịch thanh toán</strong>
                </div>
            `;
        }



    } catch (error) {
        console.error("Accountant Dashboard:", error);

        document.querySelectorAll(".acc-stat-content strong").forEach((el) => {
            el.textContent = "Lỗi tải dữ liệu";
        });
    }
});
