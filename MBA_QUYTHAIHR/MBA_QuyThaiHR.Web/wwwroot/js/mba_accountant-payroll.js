// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {

            // Tải danh sách nhân viên từ API Accountant
            const employeeSelect =
                document.getElementById("payrollEmployee");
                let employeesData = [];
                let payrollData = [];
                let filteredPayrollData = [];
                let currentPayrollPage = 1;
                let payrollPageSize = 10;
               const departmentCreateSelect =
                 document.getElementById("payrollDepartmentCreate");

               const departmentFilterSelect =
                  document.getElementById("payrollDepartment");

        async function loadEmployees() {
            try {
                const response = await fetch("/MBA_Accountant/EmployeesData");

                if (!response.ok) {
                    throw new Error("Không thể tải danh sách nhân viên.");
                }

                const result = await response.json();
               
                if (!result.success || !Array.isArray(result.data)) {
                    throw new Error("Dữ liệu nhân viên không hợp lệ.");
                }

                employeesData = result.data;

                // Nạp danh sách phòng ban
                const departments = [...new Set(
                    employeesData
                        .map(employee => employee.departmentName)
                        .filter(name => name)
                )].sort();

                departmentCreateSelect.innerHTML =
                    '<option value="">Chọn phòng ban</option>';

                departmentFilterSelect.innerHTML =
                    '<option value="">Tất cả phòng ban</option>';

                departments.forEach(function (department) {
                    const createOption = document.createElement("option");
                    createOption.value = department;
                    createOption.textContent = department;
                    departmentCreateSelect.appendChild(createOption);

                    const filterOption = document.createElement("option");
                    filterOption.value = department;
                    filterOption.textContent = department;
                    departmentFilterSelect.appendChild(filterOption);
                });

                renderEmployeesByDepartment();

            } catch (error) {
                console.error("Lỗi tải nhân viên/phòng ban:", error);

                employeeSelect.innerHTML =
                    '<option value="">Lỗi tải danh sách nhân viên</option>';

                departmentCreateSelect.innerHTML =
                    '<option value="">Lỗi tải phòng ban</option>';

                departmentFilterSelect.innerHTML =
                    '<option value="">Lỗi tải phòng ban</option>';
            }
        }

        function renderEmployeesByDepartment() {
            const selectedDepartment = departmentCreateSelect.value;

            const filteredEmployees = selectedDepartment
                ? employeesData.filter(employee =>
                    employee.departmentName === selectedDepartment)
                : employeesData;

            employeeSelect.innerHTML =
                '<option value="">Chọn nhân viên</option>';

            if (filteredEmployees.length > 0) {
                filteredEmployees.forEach(function (employee) {
                    const option = document.createElement("option");

                    option.value = employee.id;
                    option.textContent =
                        employee.code + " - " + employee.name;

                    employeeSelect.appendChild(option);
                });
            } else {
                employeeSelect.innerHTML =
                    '<option value="">Không có nhân viên trong phòng ban</option>';
            }
        }

        departmentCreateSelect.addEventListener("change", function () {
            renderEmployeesByDepartment();
        });

        loadEmployees();

            const incomeIds = [
                "payrollBaseSalary",
                "payrollAllowance",
                "payrollBonus",
                "payrollOvertime",
                "payrollOtherIncome"
            ];

            const deductionIds = [
                "payrollSocialInsurance",
                "payrollHealthInsurance",
                "payrollUnemploymentInsurance",
                "payrollPersonalTax",
                "payrollOtherDeduction"
            ];

            const totalIncomeElement =
                document.getElementById("payrollTotalIncome");

            const totalDeductionElement =
                document.getElementById("payrollTotalDeduction");

            const netSalaryElement =
                document.getElementById("payrollNetSalary");

            function getTotal(ids) {
                return ids.reduce(function (total, id) {
                    const input = document.getElementById(id);
                    const value = Number(input.value) || 0;

                    return total + Math.max(0, value);
                }, 0);
            }

            function formatCurrency(value) {
                return value.toLocaleString("vi-VN") + " VNĐ";
            }

            function calculatePayroll() {
                const totalIncome = getTotal(incomeIds);
                const totalDeduction = getTotal(deductionIds);
                const netSalary = totalIncome - totalDeduction;

                totalIncomeElement.textContent =
                    formatCurrency(totalIncome);

                totalDeductionElement.textContent =
                    formatCurrency(totalDeduction);

                netSalaryElement.textContent =
                    formatCurrency(netSalary);
            }

            [...incomeIds, ...deductionIds].forEach(function (id) {
                const input = document.getElementById(id);

                if (input) {
                    input.addEventListener("input", calculatePayroll);
                }
            });


            calculatePayroll();

            // =========================
            // LƯU NHÁP BẢNG LƯƠNG
            // =========================

            const saveDraftButton =
                document.querySelector(".acp-draft-btn");

            saveDraftButton.addEventListener("click", async function () {

                const payrollTitle =
                    document.getElementById("payrollTitle").value.trim();

                const payrollPeriod =
                    document.getElementById("payrollPeriod").value;

                const employeeId =
                    document.getElementById("payrollEmployee").value;

                const baseSalaryInput =
                    document.getElementById("payrollBaseSalary").value;

                // Kiểm tra trường bắt buộc
                if (!payrollTitle || !payrollPeriod ||
                    !employeeId || baseSalaryInput === "") {
                    alert("Vui lòng nhập đầy đủ tên bảng lương, kỳ lương, nhân viên và lương cơ bản.");
                    return;
                }

                const [year, month] = payrollPeriod.split("-");

                const getValue = function (id) {
                    return Number(document.getElementById(id).value) || 0;
                };

                const requestData = {
                    payrollTitle: payrollTitle,
                    payrollMonth: Number(month),
                    payrollYear: Number(year),

                    paymentDate:
                        document.getElementById("payrollPaymentDate").value || null,

                    employeeId: Number(employeeId),

                    baseSalary: getValue("payrollBaseSalary"),
                    allowance: getValue("payrollAllowance"),
                    bonus: getValue("payrollBonus"),
                    overtimePay: getValue("payrollOvertime"),
                    otherIncome: getValue("payrollOtherIncome"),

                    socialInsurance: getValue("payrollSocialInsurance"),
                    healthInsurance: getValue("payrollHealthInsurance"),
                    unemploymentInsurance: getValue("payrollUnemploymentInsurance"),
                    personalIncomeTax: getValue("payrollPersonalTax"),
                    otherDeduction: getValue("payrollOtherDeduction"),

                    totalWorkDays: 0,
                    paidLeaveDays: 0,

                    payrollNotes:
                        document.getElementById("payrollNote").value,

                    detailNotes: null
                };

                try {
                    saveDraftButton.disabled = true;

                    const response = await fetch("/MBA_Accountant/SavePayroll", {
                        method: "POST",
                        headers: {
                            "Content-Type": "application/json"
                        },
                        body: JSON.stringify(requestData)
                    });

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        alert(result.message || "Không thể lưu bảng lương.");
                        return;
                    }

                    alert(result.message);
                    loadPayrollData();

                    const modalElement =
                        document.getElementById("createPayrollModal");

                    const modal =
                        bootstrap.Modal.getInstance(modalElement);

                    if (modal) {
                        modal.hide();
                    }

                } catch (error) {
                    console.error("Lỗi lưu bảng lương:", error);
                    alert("Không thể kết nối máy chủ.");
                } finally {
                    saveDraftButton.disabled = false;
                }
            });

            // =========================
            // TẢI DANH SÁCH BẢNG LƯƠNG
            // =========================

            async function loadPayrollData() {
                const tableBody =
                    document.getElementById("payrollTableBody");

                try {
                    const response =
                        await fetch("/MBA_Accountant/PayrollData");

                    if (!response.ok) {
                        throw new Error("Không thể tải dữ liệu bảng lương.");
                    }

                     const result = await response.json();

                        payrollData = result.data || [];

                        tableBody.innerHTML = "";

                    if (!result.success || !result.data || result.data.length === 0) {
                        tableBody.innerHTML = `
                            <tr>
                                <td colspan="8">
                                    <div class="acp-empty">
                                        <i class="bi bi-wallet"></i>
                                        <strong>Chưa có dữ liệu bảng lương</strong>
                                        <span>Dữ liệu sẽ hiển thị tại đây khi được cập nhật.</span>
                                    </div>
                                </td>
                            </tr>`;
                        return;
                    }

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

                    function formatCurrency(value) {
                        return Number(value || 0).toLocaleString("vi-VN") + " VNĐ";
                    }

                 filteredPayrollData = payrollData;
                 currentPayrollPage = 1;
                 renderPayrollTable(filteredPayrollData);

                } catch (error) {
                    console.error("Lỗi tải bảng lương:", error);

                    tableBody.innerHTML = `
                        <tr>
                            <td colspan="8">
                                <div class="acp-empty">
                                    <strong>Không thể tải dữ liệu bảng lương</strong>
                                    <span>Vui lòng thử tải lại trang.</span>
                                </div>
                            </td>
                        </tr>`;
                }
                  }

       
           function filterPayrollData() {
            const selectedMonth =
                document.getElementById("payrollMonth").value;

            const selectedDepartment =
                document.getElementById("payrollDepartment").value;

            const selectedStatus =
                document.getElementById("payrollStatus").value;

            const searchKeyword =
                document.getElementById("payrollSearchInput")
                    .value.trim().toLowerCase();
                // Thay đổi số dòng hiển thị mỗi trang
                document.getElementById("payrollPageSize")
                    .addEventListener("change", function () {
                payrollPageSize = Number(this.value);
                currentPayrollPage = 1;
                renderPayrollTable(filteredPayrollData);
            });

            filteredPayrollData = payrollData.filter(function (item) {
                const matchesMonth = !selectedMonth ||
                    `${item.payrollYear}-${String(item.payrollMonth).padStart(2, "0")}`
                        === selectedMonth;

                const matchesDepartment = !selectedDepartment ||
                    item.departmentName === selectedDepartment;

                const matchesStatus = !selectedStatus ||
                    item.status === selectedStatus;

                const matchesSearch =
                    !searchKeyword ||
                    (item.employeeCode || "").toLowerCase().includes(searchKeyword) ||
                    (item.employeeName || "").toLowerCase().includes(searchKeyword);

                return matchesMonth &&
                    matchesDepartment &&
                    matchesStatus &&
                    matchesSearch;
            });

            currentPayrollPage = 1;
            renderPayrollTable(filteredPayrollData);
        }
        function updatePayrollStats(data) {
            const totalPayroll = data.reduce(function (total, item) {
                return total + Number(item.netSalary || 0);
            }, 0);

            const employeeCount = new Set(
                data.map(item => item.employeeCode)
                    .filter(code => code)
            ).size;

            const pendingCount = data.filter(
                item => item.status === "Pending"
            ).length;

            const paidCount = data.filter(
                item => item.status === "Paid"
            ).length;

            document.getElementById("statTotalPayroll").textContent =
                totalPayroll.toLocaleString("vi-VN") + " VNĐ";

            document.getElementById("statEmployeeCount").textContent =
                employeeCount;

            document.getElementById("statPendingCount").textContent =
                pendingCount;

            document.getElementById("statPaidCount").textContent =
                paidCount;
        }
               
                    function renderPayrollTable(data) {
            const tableBody = document.getElementById("payrollTableBody");

            updatePayrollStats(data);

            const totalItems = data.length;
            const totalPages = Math.ceil(totalItems / payrollPageSize);

            if (totalPages === 0) {
                currentPayrollPage = 1;
            } else if (currentPayrollPage > totalPages) {
                currentPayrollPage = totalPages;
            }

            const startIndex = totalItems === 0
                ? 0
                : (currentPayrollPage - 1) * payrollPageSize;

            const endIndex = Math.min(
                startIndex + payrollPageSize,
                totalItems
            );

            document.getElementById("payrollPaginationInfo").textContent =
                `Hiển thị ${totalItems === 0 ? 0 : startIndex + 1}–${endIndex} trong ${totalItems} kết quả`;

            tableBody.innerHTML = "";

            if (totalItems === 0) {
                tableBody.innerHTML = `
                    <tr>
                        <td colspan="8">
                            <div class="acp-empty">
                                <i class="bi bi-wallet"></i>
                                <strong>Không tìm thấy dữ liệu bảng lương</strong>
                            </div>
                        </td>
                    </tr>`;

                renderPayrollPagination(totalPages);
                return;
            }

            const pageData = data.slice(startIndex, endIndex);
            const handledPayrollIds = new Set();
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

            function formatCurrency(value) {
                return Number(value || 0).toLocaleString("vi-VN") + " VNĐ";
            }


            pageData.forEach(function (item) {
                const payrollId = item.payrollId;
                const isFirstPayrollRow = !handledPayrollIds.has(payrollId);

                handledPayrollIds.add(payrollId);

                let approvalAction = "";

                if (isFirstPayrollRow && item.status === "Draft") {
                    approvalAction = `
                        <button type="button"
                                class="acp-submit-payroll-btn"
                                data-payroll-id="${payrollId}">
                            Gửi duyệt
                        </button>`;
                }
                else if (isFirstPayrollRow && item.status === "Pending") {
                    approvalAction = `
                        <button type="button"
                                class="acp-approve-payroll-btn"
                                data-payroll-id="${payrollId}">
                            Phê duyệt
                        </button>`;
                }
                const statusText =
                    item.status === "Draft" ? "Nháp" : item.status;

                const row = document.createElement("tr");

                row.innerHTML = `
                    <td>${escapeHtml(item.employeeCode)}</td>
                    <td>${escapeHtml(item.employeeName)}</td>
                    <td>${escapeHtml(item.departmentName)}</td>
                    <td>${String(item.payrollMonth).padStart(2, "0")}/${item.payrollYear}</td>
                    <td>${formatCurrency(item.baseSalary)}</td>
                    <td>${formatCurrency(item.netSalary)}</td>
                    <td>${escapeHtml(statusText)}</td>
                     <td>
                    <div class="acp-payroll-actions">
                    ${approvalAction}
                        <button type="button"
                                class="acp-view-payroll-btn"
                                data-id="${item.payrollDetailId}"
                                title="Xem chi tiết">
                            <i class="bi bi-eye"></i>
                            Xem
                        </button>

                        ${String(item.status).toLowerCase() === "draft" ? `
                            <button type="button"
                                    class="acp-edit-payroll-btn"
                                    data-id="${item.payrollDetailId}"
                                    title="Chỉnh sửa">
                                <i class="bi bi-pencil"></i>
                                Sửa
                            </button>
                        ` : ""}
                    </div>
                </td>
                `;

                tableBody.appendChild(row);
            });

            renderPayrollPagination(totalPages);
        }

        function renderPayrollPagination(totalPages) {
            const pagination = document.getElementById("payrollPagination");

            pagination.innerHTML = "";

            if (totalPages <= 1) {
                return;
            }

            const prevButton = document.createElement("button");
            prevButton.type = "button";
            prevButton.textContent = "‹";
            prevButton.disabled = currentPayrollPage === 1;

            prevButton.addEventListener("click", function () {
                currentPayrollPage--;
                renderPayrollTable(filteredPayrollData);
            });

            pagination.appendChild(prevButton);

            let startPage = Math.max(1, currentPayrollPage - 2);
            let endPage = Math.min(totalPages, startPage + 4);

            startPage = Math.max(1, endPage - 4);

            for (let page = startPage; page <= endPage; page++) {
                const pageButton = document.createElement("button");

                pageButton.type = "button";
                pageButton.textContent = page;

                if (page === currentPayrollPage) {
                    pageButton.classList.add("active");
                }

                pageButton.addEventListener("click", function () {
                    currentPayrollPage = page;
                    renderPayrollTable(filteredPayrollData);
                });

                pagination.appendChild(pageButton);
            }

            const nextButton = document.createElement("button");
            nextButton.type = "button";
            nextButton.textContent = "›";
            nextButton.disabled = currentPayrollPage === totalPages;

            nextButton.addEventListener("click", function () {
                currentPayrollPage++;
                renderPayrollTable(filteredPayrollData);
            });

            pagination.appendChild(nextButton);
        }
            // Tải dữ liệu khi mở trang
            loadPayrollData();
                    // Nút lọc dữ liệu
        document.getElementById("payrollFilterButton")
            .addEventListener("click", filterPayrollData);

        // Tìm kiếm theo tên hoặc mã nhân viên
        document.getElementById("payrollSearchInput")
            .addEventListener("input", filterPayrollData);
        // =========================
        // XEM CHI TIẾT BẢNG LƯƠNG
        // =========================

        const payrollTableBody =
            document.getElementById("payrollTableBody");

        const payrollDetailModalElement =
            document.getElementById("payrollDetailModal");

        const payrollDetailModal =
            new bootstrap.Modal(payrollDetailModalElement);

        const payrollDetailContent =
            document.getElementById("payrollDetailContent");

        
        // Bắt sự kiện các nút thao tác bằng Event Delegation
        payrollTableBody.addEventListener("click", function (event) {
            // Nút Gửi duyệt
            const submitButton = event.target.closest(".acp-submit-payroll-btn");

            if (submitButton) {
                const payrollId = submitButton.dataset.payrollId;

                if (!confirm("Bạn có chắc chắn muốn gửi bảng lương này để phê duyệt?")) {
                    return;
                }

                submitButton.disabled = true;

                fetch(`/MBA_Accountant/SubmitPayrollForApproval?payrollId=${payrollId}`, {
                    method: "POST"
                })
                    .then(async response => {
                        const result = await response.json();

                        if (!response.ok || !result.success) {
                            throw new Error(result.message || "Không thể gửi duyệt.");
                        }

                        alert(result.message);
                        await loadPayrollData();
                    })
                    .catch(error => {
                        alert(error.message);
                        submitButton.disabled = false;
                    });

                return;
            }

            // Nút Phê duyệt
            const approveButton = event.target.closest(".acp-approve-payroll-btn");

            if (approveButton) {
                const payrollId = approveButton.dataset.payrollId;

                if (!confirm("Bạn có chắc chắn muốn phê duyệt và chốt bảng lương này?")) {
                    return;
                }

                approveButton.disabled = true;

                fetch(`/MBA_Accountant/ApprovePayroll?payrollId=${payrollId}`, {
                    method: "POST"
                })
                    .then(async response => {
                        const result = await response.json();

                        if (!response.ok || !result.success) {
                            throw new Error(result.message || "Không thể phê duyệt.");
                        }

                        alert(result.message);
                        await loadPayrollData();
                    })
                    .catch(error => {
                        alert(error.message);
                        approveButton.disabled = false;
                    });

                return;
            }

            // Nút Sửa
            const editButton = event.target.closest(".acp-edit-payroll-btn");

            if (editButton) {
                const detailId = editButton.dataset.id;

                if (detailId) {
                    loadPayrollForEdit(detailId);
                }

                return;
            }

            // Nút Xem
            const viewButton = event.target.closest(".acp-view-payroll-btn");

            if (!viewButton) return;

            const detailId = viewButton.dataset.id;

            if (!detailId) return;

            loadPayrollDetail(detailId);
        });


        // Tải dữ liệu để chỉnh sửa
        async function loadPayrollForEdit(id) {
            try {
                const response = await fetch(
                    `/MBA_Accountant/PayrollDetailData?id=${encodeURIComponent(id)}`
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || "Không thể tải dữ liệu bảng lương."
                    );
                }

                const data = result.data;

                // Chỉ cho phép chỉnh sửa bảng lương nháp
                if (String(data.status).toLowerCase() !== "draft") {
                    alert("Chỉ được chỉnh sửa bảng lương ở trạng thái Nháp.");
                    return;
                }

                // Lưu ID chi tiết bảng lương
                document.getElementById("editPayrollDetailId").value =
                    data.payrollDetailId || id;

                // Thông tin nhân viên
                document.getElementById("editPayrollEmployeeInfo").textContent =
                    `${data.employeeCode} - ${data.employeeName} | ` +
                    `Kỳ lương: ${String(data.payrollMonth).padStart(2, "0")}/${data.payrollYear}`;

                // Điền dữ liệu vào các trường chỉnh sửa
                const fields = {
                    editPayrollBaseSalary: data.baseSalary,
                    editPayrollAllowance: data.allowance,
                    editPayrollBonus: data.bonus,
                    editPayrollOvertime: data.overtimePay,
                    editPayrollOtherIncome: data.otherIncome,

                    editPayrollSocialInsurance: data.socialInsurance,
                    editPayrollHealthInsurance: data.healthInsurance,
                    editPayrollUnemploymentInsurance: data.unemploymentInsurance,
                    editPayrollPersonalTax: data.personalIncomeTax,
                    editPayrollOtherDeduction: data.otherDeduction,

                    editPayrollTotalWorkDays: data.totalWorkDays,
                    editPayrollPaidLeaveDays: data.paidLeaveDays
                };

                Object.entries(fields).forEach(([fieldId, value]) => {
                    document.getElementById(fieldId).value = value ?? 0;
                });

                document.getElementById("editPayrollNote").value =
                    data.notes || "";

                // Mở modal chỉnh sửa
                const modalElement =
                    document.getElementById("editPayrollModal");

                bootstrap.Modal.getOrCreateInstance(modalElement).show();

            } catch (error) {
                console.error("Lỗi tải dữ liệu chỉnh sửa:", error);
                alert(error.message || "Không thể tải dữ liệu bảng lương.");
            }
        }

        // =========================
        // CẬP NHẬT BẢNG LƯƠNG
        // =========================

        const editPayrollSaveButton =
            document.getElementById("editPayrollSaveButton");

        editPayrollSaveButton.addEventListener("click", async function () {

            const payrollDetailId =
                Number(document.getElementById("editPayrollDetailId").value);

            if (!payrollDetailId) {
                alert("Không xác định được bảng lương cần chỉnh sửa.");
                return;
            }

            const getEditValue = function (id) {
                return Number(document.getElementById(id).value) || 0;
            };

            const requestData = {
                payrollDetailId: payrollDetailId,

                baseSalary: getEditValue("editPayrollBaseSalary"),
                allowance: getEditValue("editPayrollAllowance"),
                bonus: getEditValue("editPayrollBonus"),
                overtimePay: getEditValue("editPayrollOvertime"),
                otherIncome: getEditValue("editPayrollOtherIncome"),

                socialInsurance: getEditValue("editPayrollSocialInsurance"),
                healthInsurance: getEditValue("editPayrollHealthInsurance"),
                unemploymentInsurance: getEditValue("editPayrollUnemploymentInsurance"),
                personalIncomeTax: getEditValue("editPayrollPersonalTax"),
                otherDeduction: getEditValue("editPayrollOtherDeduction"),

                totalWorkDays: getEditValue("editPayrollTotalWorkDays"),
                paidLeaveDays: getEditValue("editPayrollPaidLeaveDays"),

                detailNotes:
                    document.getElementById("editPayrollNote").value.trim()
            };

            try {
                editPayrollSaveButton.disabled = true;

                const response = await fetch("/MBA_Accountant/UpdatePayroll", {
                    method: "PUT",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify(requestData)
                });

                const result = await response.json();

                if (!response.ok || !result.success) {
                    alert(result.message || "Không thể cập nhật bảng lương.");
                    return;
                }

                alert(result.message || "Cập nhật bảng lương thành công.");

                // Đóng modal chỉnh sửa
                const modalElement =
                    document.getElementById("editPayrollModal");

                const modal =
                    bootstrap.Modal.getInstance(modalElement);

                if (modal) {
                    modal.hide();
                }

                // Tải lại danh sách sau khi cập nhật
                await loadPayrollData();

            } catch (error) {
                console.error("Lỗi cập nhật bảng lương:", error);
                alert("Không thể kết nối máy chủ.");
            } finally {
                editPayrollSaveButton.disabled = false;
            }
        });


        async function loadPayrollDetail(id) {
            payrollDetailContent.innerHTML = `
                <div class="acp-empty">
                    <i class="bi bi-hourglass-split"></i>
                    <strong>Đang tải thông tin bảng lương...</strong>
                </div>
            `;

            payrollDetailModal.show();

            try {
                const response = await fetch(
                    `/MBA_Accountant/PayrollDetailData?id=${encodeURIComponent(id)}`
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || "Không thể tải chi tiết bảng lương."
                    );
                }

                renderPayrollDetail(result.data);

            } catch (error) {
                console.error("Lỗi xem chi tiết bảng lương:", error);

                payrollDetailContent.innerHTML = `
                    <div class="acp-empty">
                        <i class="bi bi-exclamation-circle"></i>
                        <strong>${escapePayrollHtml(error.message)}</strong>
                    </div>
                `;
            }
        }

        function escapePayrollHtml(value) {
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

        function renderPayrollDetail(data) {
            function formatMoney(value) {
                return Number(value || 0).toLocaleString("vi-VN") + " VNĐ";
            }

            function formatDays(value) {
                return Number(value || 0).toLocaleString("vi-VN");
            }

            const statusText =
                data.status === "Draft" ? "Nháp" : data.status;

            payrollDetailContent.innerHTML = `
                <section class="acp-form-section">
                    <div class="acp-form-section-heading">
                        <span class="acp-form-icon">
                            <i class="bi bi-person"></i>
                        </span>
                        <div>
                            <h3>Thông tin nhân viên</h3>
                            <p>Thông tin nhân viên và kỳ lương.</p>
                        </div>
                    </div>

                    <div class="acp-form-grid acp-form-grid-3">
                        <div class="acp-form-field">
                            <label>Mã nhân viên</label>
                            <input readonly value="${escapePayrollHtml(data.employeeCode)}">
                        </div>

                        <div class="acp-form-field">
                            <label>Họ và tên</label>
                            <input readonly value="${escapePayrollHtml(data.employeeName)}">
                        </div>

                        <div class="acp-form-field">
                            <label>Phòng ban</label>
                            <input readonly value="${escapePayrollHtml(data.departmentName)}">
                        </div>

                        <div class="acp-form-field">
                            <label>Kỳ lương</label>
                            <input readonly value="${String(data.payrollMonth).padStart(2, "0")}/${data.payrollYear}">
                        </div>

                        <div class="acp-form-field">
                            <label>Trạng thái</label>
                            <input readonly value="${escapePayrollHtml(statusText)}">
                        </div>
                    </div>
                </section>

                <section class="acp-form-section">
                    <div class="acp-form-section-heading">
                        <span class="acp-form-icon">
                            <i class="bi bi-cash-stack"></i>
                        </span>
                        <div>
                            <h3>Chi tiết thu nhập</h3>
                            <p>Các khoản thu nhập trong kỳ lương.</p>
                        </div>
                    </div>

                    <div class="acp-payroll-summary-grid">
                        <div class="acp-summary-item">
                            <span>Lương cơ bản</span>
                            <strong>${formatMoney(data.baseSalary)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Phụ cấp</span>
                            <strong>${formatMoney(data.allowance)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Thưởng</span>
                            <strong>${formatMoney(data.bonus)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Tiền tăng ca</span>
                            <strong>${formatMoney(data.overtimePay)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Thu nhập khác</span>
                            <strong>${formatMoney(data.otherIncome)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Tổng thu nhập</span>
                            <strong>${formatMoney(data.grossSalary)}</strong>
                        </div>
                    </div>
                </section>

                <section class="acp-form-section">
                    <div class="acp-form-section-heading">
                        <span class="acp-form-icon acp-form-icon-orange">
                            <i class="bi bi-dash-circle"></i>
                        </span>
                        <div>
                            <h3>Chi tiết khấu trừ</h3>
                            <p>Các khoản bảo hiểm, thuế và khấu trừ khác.</p>
                        </div>
                    </div>

                    <div class="acp-payroll-summary-grid">
                        <div class="acp-summary-item">
                            <span>BHXH</span>
                            <strong>${formatMoney(data.socialInsurance)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>BHYT</span>
                            <strong>${formatMoney(data.healthInsurance)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>BHTN</span>
                            <strong>${formatMoney(data.unemploymentInsurance)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Thuế TNCN</span>
                            <strong>${formatMoney(data.personalIncomeTax)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Khấu trừ khác</span>
                            <strong>${formatMoney(data.otherDeduction)}</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Tổng khấu trừ</span>
                            <strong>${formatMoney(data.deduction)}</strong>
                        </div>
                    </div>
                </section>

                <section class="acp-form-section">
                    <div class="acp-form-section-heading">
                        <span class="acp-form-icon">
                            <i class="bi bi-calculator"></i>
                        </span>
                        <div>
                            <h3>Tổng kết bảng lương</h3>
                            <p>Ngày công và số tiền thực nhận.</p>
                        </div>
                    </div>

                    <div class="acp-payroll-summary-grid">
                        <div class="acp-summary-item">
                            <span>Tổng ngày công</span>
                            <strong>${formatDays(data.totalWorkDays)} ngày</strong>
                        </div>
                        <div class="acp-summary-item">
                            <span>Ngày nghỉ hưởng lương</span>
                            <strong>${formatDays(data.paidLeaveDays)} ngày</strong>
                        </div>
                        <div class="acp-summary-item acp-summary-net">
                            <span>Thực lĩnh</span>
                            <strong>${formatMoney(data.netSalary)}</strong>
                        </div>
                    </div>
                </section>

                <div class="acp-form-field acp-payroll-note-field">
                    <label>Ghi chú</label>
                    <textarea rows="3" readonly>${escapePayrollHtml(data.notes || "Không có ghi chú.")}</textarea>
                </div>
            `;
        }
            });
