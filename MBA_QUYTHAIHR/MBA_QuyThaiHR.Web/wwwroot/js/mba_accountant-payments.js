// @ts-nocheck

document.addEventListener("DOMContentLoaded", async function () {
            const employeeSelect = document.getElementById("paymentEmployee");
            const payrollSelect = document.getElementById("paymentPayrollRef");
            const amountInput = document.getElementById("paymentAmount");
            const periodInput = document.getElementById("paymentPayrollPeriod");
            const candidates = [];
            
            const paymentTableBody = document.getElementById("paymentTableBody");

            // Chuyển dữ liệu thành chuỗi an toàn trước khi render HTML
            function escapeHtml(value) {
                return String(value ?? "").replace(/[&<>"']/g, char => ({
                    "&": "&amp;",
                    "<": "&lt;",
                    ">": "&gt;",
                    '"': "&quot;",
                    "'": "&#39;"
                })[char]);
            }
        // Lọc lịch sử giao dịch theo ngày, trạng thái và từ khóa
            function applyPaymentFilters() {
                const fromDate = document.getElementById("paymentFrom").value;
                const toDate = document.getElementById("paymentTo").value;
                const status = document.getElementById("paymentStatus").value;
                const keyword = document.getElementById("paymentSearch")
                    .value.trim().toLowerCase();

                const rows = paymentTableBody.querySelectorAll("tr");

                rows.forEach(row => {
                    const cells = row.querySelectorAll("td");

                    if (cells.length < 8) return;

                    const rowText = row.textContent.toLowerCase();
                    const dateText = cells[5].textContent.trim();
                    const statusText = cells[6].textContent.trim();

                    // Chuyển ngày dd/MM/yyyy thành yyyy-MM-dd
                    let paymentDate = "";

                    if (dateText.includes("/")) {
                        const parts = dateText.split("/");
                        paymentDate = `${parts[2]}-${parts[1].padStart(2, "0")}-${parts[0].padStart(2, "0")}`;
                    }

                    const matchKeyword = !keyword || rowText.includes(keyword);
                    const matchStatus = !status || statusText === status;

                    const matchFrom = !fromDate || paymentDate >= fromDate;
                    const matchTo = !toDate || paymentDate <= toDate;

                    row.style.display =
                        matchKeyword && matchStatus && matchFrom && matchTo
                            ? ""
                            : "none";
                });
            }                
            // Tạo nút thao tác theo trạng thái giao <dịch></dịch>
            function getPaymentActions(item) {
                const id = Number(item.payrollPaymentId);

                switch (item.status) {
                    case "Pending":
                        return `
                            <button type="button"
                                    class="btn btn-sm btn-primary"
                                    data-payment-id="${id}"
                                    data-next-status="Processing">
                                Bắt đầu xử lý
                            </button>`;

                    case "Processing":
                        return `
                            <button type="button"
                                    class="btn btn-sm btn-success"
                                    data-payment-id="${id}"
                                    data-next-status="Paid">
                                Đã thanh toán
                            </button>
                            <button type="button"
                                    class="btn btn-sm btn-danger"
                                    data-payment-id="${id}"
                                    data-next-status="Failed">
                                Báo thất bại
                            </button>`;

                    case "Failed":
                        return `
                            <button type="button"
                                    class="btn btn-sm btn-warning"
                                    data-payment-id="${id}"
                                    data-next-status="Pending">
                                Thử lại
                            </button>`;

                    case "Paid":
                        return `<span class="text-success">Hoàn tất</span>`;

                    default:
                        return "—";
                }
            }
            // Lưu toàn bộ lịch sử giao dịch để phục vụ lọc và tìm kiếm
            let allPaymentHistory = [];
            // Tải lịch sử giao dịch
            async function loadPaymentHistory() {
                try {
                    const response = await fetch("/MBA_Accountant/PaymentData");

                    if (!response.ok) {
                        throw new Error("Không thể tải lịch sử thanh toán.");
                    }

                    const result = await response.json();

                    if (!result.success) {
                        throw new Error(result.message || "Lỗi tải dữ liệu.");
                    }
                    // Cập nhật 4 thẻ thống kê
                    const stats = result.statistics;

                    if (stats) {
                        const formatCurrency = value =>
                            Number(value || 0).toLocaleString("vi-VN") + " VNĐ";

                        document.getElementById("statTotalAmount").textContent =
                            formatCurrency(stats.totalAmount);

                        document.getElementById("statPaidAmount").textContent =
                            formatCurrency(stats.paidAmount);

                        document.getElementById("statPendingAmount").textContent =
                            formatCurrency(stats.pendingAmount);

                        document.getElementById("statFailedCount").textContent =
                            Number(stats.failedCount || 0).toLocaleString("vi-VN");
                    }

                    const payments = result.data || [];

                        allPaymentHistory = payments;

                    if (payments.length === 0) {
                        paymentTableBody.innerHTML = `
                            <tr>
                                <td colspan="8">
                                    <div class="acp-empty">
                                        <i class="bi bi-receipt"></i>
                                        <strong>Chưa có giao dịch thanh toán</strong>
                                        <span>Lịch sử giao dịch sẽ được hiển thị tại đây.</span>
                                    </div>
                                </td>
                            </tr>`;
                        return;
                    }

                    const statusLabels = {
                        Pending: "Chờ thanh toán",
                        Processing: "Đang xử lý",
                        Paid: "Đã thanh toán",
                        Failed: "Thất bại"
                    };

                    paymentTableBody.innerHTML = payments.map(item => {
                        const paymentDate = item.paymentDate
                            ? new Date(item.paymentDate).toLocaleDateString("vi-VN")
                            : "—";

                        return `
                            <tr>
                                <td>PAY-${String(item.payrollPaymentId).padStart(6, "0")}</td>
                                <td>
                                    ${escapeHtml(item.employeeCode)}
                                    - ${escapeHtml(item.employeeName)}
                                </td>
                                <td>${String(item.payrollMonth).padStart(2, "0")}/${item.payrollYear}</td>
                                <td>${Number(item.amount).toLocaleString("vi-VN")} VNĐ</td>
                                <td>${escapeHtml(item.paymentMethod)}</td>
                                <td>${paymentDate}</td>
                                <td>${statusLabels[item.status] || escapeHtml(item.status)}</td>
                                <td>${getPaymentActions(item)}</td>
                            </tr>`;
                    }).join("");

                } catch (error) {
                    console.error("Payment history error:", error);

                    paymentTableBody.innerHTML = `
                        <tr>
                            <td colspan="8">
                                <div class="acp-empty">
                                    <strong>Không thể tải lịch sử thanh toán</strong>
                                    <span>${escapeHtml(error.message)}</span>
                                </div>
                            </td>
                        </tr>`;
                }
            }
                // Xử lý thao tác cập nhật trạng thái giao dịch
                paymentTableBody.addEventListener("click", async function (event) {
                    const button = event.target.closest("[data-payment-id]");

                    if (!button) return;

                    const payrollPaymentId = Number(button.dataset.paymentId);
                    const status = button.dataset.nextStatus;

                    const statusNames = {
                        Processing: "Đang xử lý",
                        Paid: "Đã thanh toán",
                        Failed: "Thất bại",
                        Pending: "Chờ thanh toán"
                    };

                    if (!confirm(`Xác nhận chuyển giao dịch sang "${statusNames[status]}"?`)) {
                        return;
                    }

                    try {
                        button.disabled = true;

                        const response = await fetch("/MBA_Accountant/UpdatePaymentStatus", {
                            method: "POST",
                            headers: {
                                "Content-Type": "application/json"
                            },
                            body: JSON.stringify({
                                payrollPaymentId: payrollPaymentId,
                                status: status
                            })
                        });

                        const result = await response.json();

                        if (!response.ok || !result.success) {
                            throw new Error(result.message || "Không thể cập nhật giao dịch.");
                        }

                        alert(result.message);
                        await loadPaymentHistory();

                    } catch (error) {
                        alert(error.message);
                        button.disabled = false;
                    }
                });
            loadPaymentHistory();
            // Nút lọc dữ liệu
            document.getElementById("btnFilterPayments")
                .addEventListener("click", applyPaymentFilters);

            // Tìm kiếm trực tiếp khi nhập từ khóa
            document.getElementById("paymentSearch")
                .addEventListener("input", applyPaymentFilters);

            // Tự động lọc khi thay đổi trạng thái hoặc ngày
            document.getElementById("paymentFrom")
                .addEventListener("change", applyPaymentFilters);

            document.getElementById("paymentTo")
                .addEventListener("change", applyPaymentFilters);

            document.getElementById("paymentStatus")
                .addEventListener("change", applyPaymentFilters);
                // Xuất Excel theo bộ lọc hiện tại
            document.getElementById("btnExportPayments")
                .addEventListener("click", function () {

                    const params = new URLSearchParams({
                        fromDate: document.getElementById("paymentFrom").value,
                        toDate: document.getElementById("paymentTo").value,
                        status: document.getElementById("paymentStatus").value,
                        keyword: document.getElementById("paymentSearch").value.trim()
                    });

                    window.location.href =
                        `/MBA_Accountant/ExportPayments?${params.toString()}`;
                });
            // Bảng lương liên quan được xác định tự động theo nhân viên
            payrollSelect.disabled = true;
            periodInput.readOnly = true;

            try {
                const response = await fetch("/MBA_Accountant/PaymentCandidatesData");

                if (!response.ok) {
                    throw new Error("Không thể tải danh sách thanh toán.");
                }

                const result = await response.json();

                if (!result.success) {
                    throw new Error(result.message || "Không thể tải dữ liệu.");
                }

                candidates.push(...(result.data || []));

                employeeSelect.innerHTML =
                    '<option value="">Chọn nhân viên</option>';

                payrollSelect.innerHTML =
                    '<option value="">Chọn bảng lương</option>';

                if (candidates.length === 0) {
                    employeeSelect.innerHTML =
                        '<option value="">Chưa có nhân viên đủ điều kiện</option>';

                    payrollSelect.innerHTML =
                        '<option value="">Chưa có bảng lương đủ điều kiện</option>';

                    return;
                }

                // Danh sách nhân viên
                candidates.forEach(item => {
                    const option = document.createElement("option");
                    option.value = item.payrollDetailId;
                    option.textContent =
                        `${item.employeeCode} - ${item.employeeName} (${item.payrollMonth}/${item.payrollYear})`;

                    employeeSelect.appendChild(option);
                });

                // Danh sách bảng lương: loại bỏ kỳ bị trùng
                const uniquePayrolls = new Map();

                candidates.forEach(item => {
                    const key =
                        `${item.payrollTitle}|${item.payrollMonth}|${item.payrollYear}`;

                    if (!uniquePayrolls.has(key)) {
                        uniquePayrolls.set(key, item);
                    }
                });

                uniquePayrolls.forEach(item => {
                    const option = document.createElement("option");

                    option.value =
                        `${item.payrollTitle}|${item.payrollMonth}|${item.payrollYear}`;

                    option.textContent =
                        `${item.payrollMonth}/${item.payrollYear}`;

                    payrollSelect.appendChild(option);
                });

                // Đồng bộ dữ liệu khi chọn nhân viên
                function syncPaymentSelection(detailId) {
                    const selected = candidates.find(
                        item => String(item.payrollDetailId) === String(detailId)
                    );

                    if (!selected) {
                        payrollSelect.value = "";
                        amountInput.value = "";
                        periodInput.value = "";
                        return;
                    }

                    const payrollKey =
                        `${selected.payrollTitle}|${selected.payrollMonth}|${selected.payrollYear}`;

                    payrollSelect.value = payrollKey;
                    amountInput.value = selected.netSalary;

                    const month = String(selected.payrollMonth).padStart(2, "0");
                    periodInput.value =
                        `${selected.payrollYear}-${month}`;
                }

                employeeSelect.addEventListener("change", function () {
                    syncPaymentSelection(this.value);
                });

                // Tạo giao dịch
                document.getElementById("btnCreatePayment")
                    .addEventListener("click", async function () {

                        const detailId = employeeSelect.value;
                        const paymentDate =
                            document.getElementById("paymentDateCreate").value;
                        const paymentMethod =
                            document.getElementById("paymentMethodCreate").value;

                        if (!detailId) {
                            alert("Vui lòng chọn nhân viên.");
                            return;
                        }

                        if (!paymentDate || !paymentMethod) {
                            alert("Vui lòng nhập ngày và phương thức thanh toán.");
                            return;
                        }

                        const requestData = {
                            payrollDetailId: Number(detailId),
                            paymentDate: paymentDate,
                            paymentMethod: paymentMethod,
                            transactionReference:
                                document.getElementById("paymentReference").value.trim(),
                            notes:
                                document.getElementById("paymentNote").value.trim()
                        };

                        try {
                            const response = await fetch("/MBA_Accountant/CreatePayment", {
                                method: "POST",
                                headers: {
                                    "Content-Type": "application/json"
                                },
                                body: JSON.stringify(requestData)
                            });

                            const result = await response.json();

                            if (!response.ok || !result.success) {
                                alert(result.message || "Không thể tạo giao dịch.");
                                return;
                            }

                            alert(result.message || "Tạo giao dịch thành công.");
                            window.location.reload();

                        } catch (error) {
                            console.error("Create payment error:", error);
                            alert("Có lỗi xảy ra khi gửi yêu cầu tạo giao dịch.");
                        }
                    });

            } catch (error) {
                console.error("Payment candidates error:", error);
                alert(error.message);
            }
        });
