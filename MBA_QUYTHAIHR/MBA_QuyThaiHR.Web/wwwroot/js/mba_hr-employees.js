// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {
            const modal = document.getElementById("hreModal");
            const form = document.getElementById("hreEmployeeForm");
            const rows = document.getElementById("hreEmployeeRows");
            const editForm = document.getElementById("hreEditEmployeeForm");

            const search = document.getElementById("hreSearch");
            const departmentFilter = document.getElementById("hreDepartment");
            const statusFilter = document.getElementById("hreStatus");

            const employees = [];
            let statistics = {
                total: 0,
                active: 0,
                inactive: 0,
                newEmployees: 0
            };

            let searchTimer = null;

            // =========================
            // MODAL
            // =========================

            const openModal = () => {
                modal.classList.add("is-open");
                modal.setAttribute("aria-hidden", "false");
                document.body.classList.add("hre-modal-open");
                setTimeout(() => document.getElementById("hreFullName").focus(), 50);
            };

            const closeModal = () => {
                modal.classList.remove("is-open");
                modal.setAttribute("aria-hidden", "true");
                document.body.classList.remove("hre-modal-open");
            };

            function showRecordModal(id) {
                const el = document.getElementById(id);
                el.classList.add("is-open");
                el.setAttribute("aria-hidden", "false");
                document.body.classList.add("hre-modal-open");
            }

            function closeRecordModal(id) {
                const el = document.getElementById(id);
                if (!el) return;

                el.classList.remove("is-open");
                el.setAttribute("aria-hidden", "true");

                if (!document.querySelector(".hre-modal-backdrop.is-open")) {
                    document.body.classList.remove("hre-modal-open");
                }
            }

            function displayValue(value) {
                return value && String(value).trim()
                    ? String(value)
                    : "Chưa cập nhật";
            }

            function statusLabel(status) {
                return status === "active" ? "Đang làm việc" : "Đã nghỉ việc";
            }

            function formatDate(value) {
                if (!value) return "Chưa cập nhật";

                const date = new Date(value);

                if (Number.isNaN(date.getTime())) return "Chưa cập nhật";

                return date.toLocaleDateString("vi-VN");
            }

            function escapeHtml(value) {
                return String(value ?? "").replace(/[&<>"']/g, char => ({
                    "&": "&amp;",
                    "<": "&lt;",
                    ">": "&gt;",
                    '"': "&quot;",
                    "'": "&#39;"
                })[char]);
            }

            // =========================
            // CHI TIẾT NHÂN VIÊN
            // =========================

            function openEmployeeDetails(emp) {
                document.getElementById("hreDetailsAvatar").textContent =
                    emp.name.trim().charAt(0).toUpperCase();

                document.getElementById("hreDetailsName").textContent = emp.name;
                document.getElementById("hreDetailsCode").textContent = emp.code;
                document.getElementById("hreDetailsEmail").textContent = displayValue(emp.email);
                document.getElementById("hreDetailsPhone").textContent = displayValue(emp.phone);
                document.getElementById("hreDetailsBirthDate").textContent = formatDate(emp.birthDate);
                document.getElementById("hreDetailsGender").textContent = displayValue(emp.gender);
                document.getElementById("hreDetailsAddress").textContent = displayValue(emp.address);
                document.getElementById("hreDetailsDepartment").textContent = displayValue(emp.department);
                document.getElementById("hreDetailsPosition").textContent = displayValue(emp.position);
                document.getElementById("hreDetailsStartDate").textContent = formatDate(emp.startDate);

                const status = document.getElementById("hreDetailsStatus");
                status.textContent = statusLabel(emp.status);
                status.className = `hre-status ${emp.status}`;

                showRecordModal("hreDetailsModal");
            }

              function openEmployeeEdit(emp) {
            document.getElementById("hreEditEmployeeId").value = emp.id;

            const values = {
                hreEditFullName: emp.name,
                hreEditCode: emp.code,
                hreEditEmail: emp.email,
                hreEditPhone: emp.phone,
                hreEditBirthDate: emp.birthDate
                    ? emp.birthDate.substring(0, 10)
                    : "",
                hreEditGender: emp.gender,
                hreEditDepartment: emp.departmentId,
                hreEditPosition: emp.positionId,
                hreEditStartDate: emp.startDate
                    ? emp.startDate.substring(0, 10)
                    : "",
                hreEditStatus: emp.status
            };

            Object.entries(values).forEach(([id, value]) => {
                const element = document.getElementById(id);

                if (element) {
                    element.value = value ?? "";
                }
            });

            showRecordModal("hreEditModal");
        }

            document.querySelectorAll("[data-hre-close]").forEach(button => {
                button.addEventListener("click", () => closeRecordModal(button.dataset.hreClose));
            });

            ["hreDetailsModal", "hreEditModal"].forEach(id => {
                const el = document.getElementById(id);

                el.addEventListener("click", event => {
                    if (event.target === el) closeRecordModal(id);
                });
            });

            document.addEventListener("keydown", event => {
                if (event.key === "Escape") {
            ["hreDetailsModal", "hreEditModal", "hreQrModal"].forEach(closeRecordModal);                }
            });

            document.getElementById("hreOpenModal").addEventListener("click", openModal);
            document.getElementById("hreEmptyAdd").addEventListener("click", openModal);
            document.getElementById("hreCloseModal").addEventListener("click", closeModal);
            document.getElementById("hreCancelModal").addEventListener("click", closeModal);

            modal.addEventListener("click", event => {
                if (event.target === modal) closeModal();
            });

            document.addEventListener("keydown", event => {
                if (event.key === "Escape" && modal.classList.contains("is-open")) {
                    closeModal();
                }
            });
                    // =========================
        // THÊM NHÂN VIÊN VÀO DATABASE
        // =========================

        form.addEventListener("submit", async function (event) {
            event.preventDefault();

            if (!form.reportValidity()) {
                return;
            }

            const submitButton = form.querySelector(
                'button[type="submit"]'
            );

            const token = form.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value;

            if (!token) {
                alert("Không tìm thấy Anti-forgery Token. Vui lòng tải lại trang.");
                return;
            }

            const payload = {
                EmployeeCode: document.getElementById("hreCode").value.trim(),
                FullName: document.getElementById("hreFullName").value.trim(),

                DateOfBirth:
                    document.getElementById("hreBirthDate").value || null,

                Gender:
                    document.getElementById("hreGender").value || null,

                Phone:
                    document.getElementById("hrePhone").value.trim() || null,

                Email:
                    document.getElementById("hreEmail").value.trim() || null,

                Address:
                    document.getElementById("hreAddress").value.trim() || null,

                HireDate:
                    document.getElementById("hreStartDate").value,

                DepartmentId:
                    Number(document.getElementById("hreDepartmentInput").value),

                PositionId:
                    Number(document.getElementById("hrePosition").value),

                IsActive:
                    document.getElementById("hreWorkStatus").value === "active"
            };

            if (!payload.DepartmentId || !payload.PositionId) {
                alert("Vui lòng chọn phòng ban và chức vụ.");
                return;
            }

            submitButton.disabled = true;
            submitButton.innerHTML =
                '<i class="bi bi-hourglass-split"></i> Đang lưu...';

            try {
                const response = await fetch("/MBA_HR/CreateEmployee", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        "RequestVerificationToken": token
                    },
                    body: JSON.stringify(payload)
                });

                const result = await response.json();

                if (!response.ok || !result.success) {
                    const message = result.errors?.length
                        ? result.errors.join("\n")
                        : result.message || "Không thể thêm nhân viên.";

                    throw new Error(message);
                }

                alert(result.message || "Thêm nhân viên thành công!");

                form.reset();
                closeModal();

                await loadEmployees();

            } catch (error) {
                console.error("CreateEmployee:", error);
                alert(error.message || "Đã xảy ra lỗi khi thêm nhân viên.");
            } finally {
                submitButton.disabled = false;
                submitButton.innerHTML =
                    '<i class="bi bi-check2"></i> Thêm nhân viên';
            }
            });
                    // =========================
        // CẬP NHẬT NHÂN VIÊN
        // =========================

        editForm.addEventListener("submit", async function (event) {
            event.preventDefault();

            if (!editForm.reportValidity()) {
                return;
            }

            const employeeId =
                document.getElementById("hreEditEmployeeId").value;

            if (!employeeId) {
                alert("Không xác định được nhân viên cần cập nhật.");
                return;
            }

            const token = editForm.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value;

            if (!token) {
                alert("Không tìm thấy Anti-forgery Token. Vui lòng tải lại trang.");
                return;
            }

            const payload = {
                EmployeeCode: document.getElementById("hreEditCode").value.trim(),
                FullName: document.getElementById("hreEditFullName").value.trim(),

                Email:
                    document.getElementById("hreEditEmail").value.trim() || null,

                Phone:
                    document.getElementById("hreEditPhone").value.trim() || null,

                DateOfBirth:
                    document.getElementById("hreEditBirthDate").value || null,

                Gender:
                    document.getElementById("hreEditGender").value || null,

                Address: null,

                HireDate:
                    document.getElementById("hreEditStartDate").value,

                DepartmentId:
                    Number(document.getElementById("hreEditDepartment").value),

                PositionId:
                    Number(document.getElementById("hreEditPosition").value),

                IsActive:
                    document.getElementById("hreEditStatus").value === "active"
            };

            if (!payload.DepartmentId || !payload.PositionId) {
                alert("Vui lòng chọn phòng ban và chức vụ.");
                return;
            }

            const submitButton = editForm.querySelector(
                'button[type="submit"]'
            );

            submitButton.disabled = true;
            submitButton.innerHTML =
                '<i class="bi bi-hourglass-split"></i> Đang cập nhật...';

            try {
                const response = await fetch(
                    `/MBA_HR/UpdateEmployee?id=${encodeURIComponent(employeeId)}`,
                    {
                        method: "POST",
                        headers: {
                            "Content-Type": "application/json",
                            "RequestVerificationToken": token
                        },
                        body: JSON.stringify(payload)
                    }
                );

                const result = await response.json();

                if (!response.ok || !result.success) {
                    const message = result.errors?.length
                        ? result.errors.join("\n")
                        : result.message || "Không thể cập nhật nhân viên.";

                    throw new Error(message);
                }

                alert(result.message || "Cập nhật nhân viên thành công!");

                closeRecordModal("hreEditModal");

                await loadEmployees();

            } catch (error) {
                console.error("UpdateEmployee:", error);
                alert(error.message || "Đã xảy ra lỗi khi cập nhật.");
            } finally {
                submitButton.disabled = false;
                submitButton.innerHTML =
                    '<i class="bi bi-check2"></i> Lưu thay đổi';
            }
        });

            // =========================
            // LOAD PHÒNG BAN / CHỨC VỤ
            // =========================

        async function loadLookups() {
            try {
                const response = await fetch("/MBA_HR/EmployeeLookups");

                if (!response.ok) {
                    throw new Error("Không thể tải danh mục.");
                }

                const result = await response.json();

                if (!result.success) {
                    throw new Error("Dữ liệu danh mục không hợp lệ.");
                }

                const departments = result.departments || [];
                const positions = result.positions || [];

                // Danh sách phòng ban ở bộ lọc
                departmentFilter.innerHTML =
                    '<option value="">Tất cả phòng ban</option>' +
                    departments.map(item => `
                        <option value="${item.id}">
                            ${escapeHtml(item.name)}
                        </option>
                    `).join("");

                // Danh sách phòng ban trong form thêm nhân viên
                const departmentInput =
                    document.getElementById("hreDepartmentInput");

                if (departmentInput) {
                    departmentInput.innerHTML =
                        '<option value="">Chọn phòng ban</option>' +
                        departments.map(item => `
                            <option value="${item.id}">
                                ${escapeHtml(item.name)}
                            </option>
                        `).join("");
                }

                // Danh sách chức vụ trong form thêm nhân viên
                const positionInput =
                    document.getElementById("hrePosition");

                if (positionInput) {
                    positionInput.innerHTML =
                        '<option value="">Chọn chức vụ</option>' +
                        positions.map(item => `
                            <option value="${item.id}">
                                ${escapeHtml(item.name)}
                            </option>
                        `).join("");
                }
                        // Phòng ban trong form chỉnh sửa
        const editDepartment = document.getElementById("hreEditDepartment");

        if (editDepartment) {
            editDepartment.innerHTML =
                '<option value="">Chọn phòng ban</option>' +
                departments.map(item => `
                    <option value="${item.id}">
                        ${escapeHtml(item.name)}
                    </option>
                `).join("");
        }

        // Chức vụ trong form chỉnh sửa
        const editPosition = document.getElementById("hreEditPosition");

        if (editPosition) {
            editPosition.innerHTML =
                '<option value="">Chọn chức vụ</option>' +
                positions.map(item => `
                    <option value="${item.id}">
                        ${escapeHtml(item.name)}
                    </option>
                `).join("");
        }

            } catch (error) {
                console.error("EmployeeLookups:", error);
                alert("Không thể tải danh sách phòng ban và chức vụ.");
            }
        }
      
async function issueEmployeeQr(emp) {
    if (!confirm(
        `Cấp mã QR cá nhân cho ${emp.name} (${emp.code})?\n\nQR cũ (nếu có) sẽ mất hiệu lực.`
    )) {
        return;
    }

    const tokenInput = document.querySelector(
        'input[name="__RequestVerificationToken"]'
    );

    const antiForgeryToken = tokenInput?.value;

    if (!antiForgeryToken) {
        alert("Không tìm thấy Anti-forgery Token. Vui lòng tải lại trang.");
        return;
    }

    try {
        const response = await fetch(
            `/MBA_HR/IssueEmployeeQrToken?employeeId=${encodeURIComponent(emp.id)}`,
            {
                method: "POST",
                headers: {
                    "RequestVerificationToken": antiForgeryToken
                }
            }
        );

        const result = await response.json();

        if (!response.ok || !result.success) {
            throw new Error(
                result.message || "Không thể cấp mã QR."
            );
        }

        if (!result.qrImage) {
            throw new Error("API không trả về ảnh QR.");
        }

        // Hiển thị thông tin nhân viên
        document.getElementById("hreQrEmployeeName").textContent =
            result.employeeName || emp.name;

        document.getElementById("hreQrEmployeeCode").textContent =
            result.employeeCode || emp.code;

        // Hiển thị ảnh QR
        const qrImage = document.getElementById("hreQrImage");
        qrImage.src = result.qrImage;

        // Nút tải ảnh PNG
        const downloadButton = document.getElementById("hreQrDownload");

        downloadButton.onclick = function () {
            const link = document.createElement("a");

            link.href = result.qrImage;
            link.download = `QR_${result.employeeCode || emp.code}.png`;

            document.body.appendChild(link);
            link.click();
            link.remove();
        };

        // Mở modal QR
        showRecordModal("hreQrModal");

    } catch (error) {
        console.error("IssueEmployeeQrToken:", error);
        alert(error.message || "Có lỗi khi cấp QR.");
    }
}

            // =========================
            // LOAD NHÂN VIÊN TỪ DATABASE
            // =========================

            async function loadEmployees() {
                const params = new URLSearchParams();

                const keyword = search.value.trim();
                const departmentId = departmentFilter.value;
                const status = statusFilter.value;

                if (keyword) params.set("keyword", keyword);
                if (departmentId) params.set("departmentId", departmentId);
                if (status) params.set("status", status);

                rows.innerHTML =
                    '<tr><td colspan="7" style="text-align:center;padding:24px;">Đang tải dữ liệu...</td></tr>';

                try {
                    const response = await fetch(`/MBA_HR/EmployeesData?${params.toString()}`);

                    if (!response.ok) {
                        throw new Error(`HTTP ${response.status}`);
                    }

                    const result = await response.json();

                    if (!result.success) {
                        throw new Error("API trả về dữ liệu không hợp lệ.");
                    }

                    employees.length = 0;
                    employees.push(...(result.data || []));

                    statistics = result.statistics || statistics;

                    renderEmployees();

                } catch (error) {
                    console.error("EmployeesData:", error);

                    rows.innerHTML = `
                        <tr>
                            <td colspan="7">
                                <div class="hre-empty">
                                    <strong>Không thể tải dữ liệu nhân viên</strong>
                                    <span>Vui lòng kiểm tra kết nối và thử tải lại trang.</span>
                                </div>
                            </td>
                        </tr>
                    `;
                }
            }

            // =========================
            // RENDER DANH SÁCH
            // =========================

            function renderEmployees() {
                rows.innerHTML = "";

                if (employees.length === 0) {
                    rows.innerHTML = `
                        <tr>
                            <td colspan="7">
                                <div class="hre-empty">
                                    <div class="hre-empty-icon">
                                        <i class="bi bi-people"></i>
                                    </div>
                                    <strong>Không tìm thấy nhân viên phù hợp</strong>
                                    <span>Thử thay đổi từ khóa hoặc điều kiện lọc.</span>
                                </div>
                            </td>
                        </tr>
                    `;
                } else {
                    employees.forEach(emp => {
                        const tr = document.createElement("tr");

                        tr.innerHTML = `
                            <td>
                                <div class="hre-employee-cell">
                                    <span class="hre-avatar">
                                        ${escapeHtml(emp.name.trim().charAt(0).toUpperCase())}
                                    </span>
                                    <span>
                                        <strong>${escapeHtml(emp.name)}</strong>
                                        <small>${escapeHtml(emp.email || "Chưa cập nhật email")}</small>
                                    </span>
                                </div>
                            </td>

                            <td>
                                <span class="hre-code">${escapeHtml(emp.code)}</span>
                            </td>

                            <td>${escapeHtml(emp.department)}</td>

                            <td>${escapeHtml(emp.position)}</td>

                            <td>${formatDate(emp.startDate)}</td>

                            <td>
                                <span class="hre-status ${emp.status}">
                                    ${statusLabel(emp.status)}
                                </span>
                            </td>

                            <td>
                                <div class="hre-row-actions">
                                    <button type="button"
                                        class="hre-row-action hre-view-action"
                                        title="Xem chi tiết"
                                        aria-label="Xem chi tiết ${escapeHtml(emp.name)}">
                                        <i class="bi bi-eye"></i>
                                    </button>

                                   <button type="button"
                                    class="hre-row-action hre-edit-action"
                                    title="Chỉnh sửa"
                                    aria-label="Chỉnh sửa ${escapeHtml(emp.name)}">
                                    <i class="bi bi-pencil-square"></i>
                                </button>

                                ${emp.status === "active" ? `
                                    <button type="button"
                                        class="hre-row-action hre-qr-action"
                                        title="Cấp QR cá nhân"
                                        aria-label="Cấp QR cho ${escapeHtml(emp.name)}">
                                        <i class="bi bi-qr-code"></i>
                                    </button>
                                ` : ""}
                                    <button type="button"
                                        class="hre-row-action hre-toggle-action"
                                        title="${emp.status === "active" ? "Ngừng hoạt động" : "Khôi phục"}"
                                        aria-label="${emp.status === "active" ? "Ngừng hoạt động" : "Khôi phục"} ${escapeHtml(emp.name)}">
                                        <i class="bi ${emp.status === "active" ? "bi-person-x" : "bi-person-check"}"></i>
                                     </button>
                                </div>
                            </td>
                        `;

                        tr.querySelector(".hre-view-action").addEventListener("click", () => {
                            openEmployeeDetails(emp);
                        });

                        tr.querySelector(".hre-edit-action").addEventListener("click", () => {
                            openEmployeeEdit(emp);
                        });
                        const qrButton = tr.querySelector(".hre-qr-action");

                        if (qrButton) {
                            qrButton.addEventListener("click", () => {
                                issueEmployeeQr(emp);
                            });
                        }
                        tr.querySelector(".hre-toggle-action").addEventListener("click", async () => {
                        const action = emp.status === "active"
                            ? "ngừng hoạt động"
                            : "khôi phục";

                        const confirmed = confirm(
                            `Bạn có chắc muốn ${action} nhân viên ${emp.name} (${emp.code})?`
                        );

                        if (!confirmed) return;

                        const token = document.querySelector(
                            '#hreEmployeeForm input[name="__RequestVerificationToken"]'
                        )?.value;

                        if (!token) {
                            alert("Không tìm thấy Anti-forgery Token. Vui lòng tải lại trang.");
                            return;
                        }

                        try {
                            const response = await fetch(
                                `/MBA_HR/ToggleEmployeeStatus/${emp.id}`,
                                {
                                    method: "POST",
                                    headers: {
                                        "RequestVerificationToken": token
                                    }
                                }
                            );

                            const result = await response.json();

                            if (!response.ok || !result.success) {
                                throw new Error(result.message || "Không thể thay đổi trạng thái.");
                            }

                            alert(result.message);
                            await loadEmployees();

                        } catch (error) {
                            console.error("ToggleEmployeeStatus:", error);
                            alert(error.message || "Đã xảy ra lỗi.");
                        }
                    });

                        rows.appendChild(tr);
                    });
                }

                // Thống kê toàn bộ nhân viên từ API
                document.getElementById("hreTotal").textContent = statistics.total;
                document.getElementById("hreActive").textContent = statistics.active;
                document.getElementById("hreInactive").textContent = statistics.inactive;
                document.getElementById("hreNew").textContent = statistics.newEmployees;

                // Số lượng kết quả theo bộ lọc
                document.getElementById("hreResultCount").textContent =
                    `Hiển thị ${employees.length} kết quả`;

                document.getElementById("hrePageLabel").textContent =
                    employees.length ? "1 / 1" : "0 / 0";
            }

            // =========================
            // TÌM KIẾM VÀ LỌC
            // =========================

            search.addEventListener("input", () => {
                clearTimeout(searchTimer);
                searchTimer = setTimeout(loadEmployees, 350);
            });

            departmentFilter.addEventListener("change", loadEmployees);
            statusFilter.addEventListener("change", loadEmployees);

            // =========================
            // XUẤT CSV
            // =========================

            document.getElementById("hreExport").addEventListener("click", function () {
                if (!employees.length) {
                    alert("Không có dữ liệu nhân viên để xuất.");
                    return;
                }

                const header = [
                    "Mã nhân viên",
                    "Họ tên",
                    "Email",
                    "Số điện thoại",
                    "Phòng ban",
                    "Chức vụ",
                    "Ngày vào làm",
                    "Trạng thái"
                ];

                const csv = [
                    header,
                    ...employees.map(emp => [
                        emp.code,
                        emp.name,
                        emp.email,
                        emp.phone,
                        emp.department,
                        emp.position,
                        formatDate(emp.startDate),
                        statusLabel(emp.status)
                    ])
                ].map(row =>
                    row.map(value =>
                        `"${String(value ?? "").replace(/"/g, '""')}"`
                    ).join(",")
                ).join("\r\n");

                const blob = new Blob(["\uFEFF" + csv], {
                    type: "text/csv;charset=utf-8;"
                });

                const url = URL.createObjectURL(blob);
                const a = document.createElement("a");

                a.href = url;
                a.download = "danh-sach-nhan-vien.csv";
                a.click();

                URL.revokeObjectURL(url);
            });

            // =========================
            // KHỞI TẠO
            // =========================

            async function initialize() {
                await loadLookups();
                await loadEmployees();
            }

            initialize();
        });
