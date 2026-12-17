// @ts-nocheck

(() => {
            const $ = id => document.getElementById(id);
            flatpickr.localize(flatpickr.l10ns.vn);

            const startPicker = flatpickr("#hrlEditStart", {
                dateFormat: "d/m/Y",
                allowInput: true
            });

            const endPicker = flatpickr("#hrlEditEnd", {
                dateFormat: "d/m/Y",
                allowInput: true
            });
                $("hrlStartCalendar").addEventListener("click", () => {
                    startPicker.open();
                });

                $("hrlEndCalendar").addEventListener("click", () => {
                    endPicker.open();
                });
            const elements = {
                total: $("hrlTotal"),
                pending: $("hrlPending"),
                approved: $("hrlApproved"),
                rejected: $("hrlRejected"),
                search: $("hrlSearch"),
                type: $("hrlType"),
                status: $("hrlStatus"),
                month: $("hrlMonth"),
                rows: $("hrlRows"),
                paginationInfo: $("hrlPaginationInfo"),
                pageInfo: $("hrlPageInfo"),
                prev: $("hrlPrev"),
                next: $("hrlNext")
            };

            let currentPage = 1;
            let totalPages = 0;
            let searchTimer = null;
            let leaveRequests = [];

            function escapeHtml(value) {
                return String(value ?? "").replace(/[&<>"']/g, char => ({
                    "&": "&amp;",
                    "<": "&lt;",
                    ">": "&gt;",
                    '"': "&quot;",
                    "'": "&#39;"
                })[char]);
            }

            function renderEmpty(message, description) {
                elements.rows.innerHTML = `
                    <tr>
                        <td colspan="8">
                            <div class="hrl-empty">
                                <i class="bi bi-calendar2-x"></i>
                                <strong>${escapeHtml(message)}</strong>
                                <span>${escapeHtml(description)}</span>
                            </div>
                        </td>
                    </tr>`;
            }

            function renderRows(data) {
                if (!data || data.length === 0) {
                    renderEmpty(
                        "Không tìm thấy đơn nghỉ phép",
                        "Thử thay đổi điều kiện tìm kiếm hoặc bộ lọc."
                    );
                    return;
                }

                elements.rows.innerHTML = data.map(item => {
                    let statusClass = "pending";

                    if (item.status === "approved") {
                        statusClass = "approved";
                    } else if (item.status === "rejected") {
                        statusClass = "rejected";
                    }

                 return `
                    <tr>
                        <td>${escapeHtml(item.employeeName)}</td>
                        <td>${escapeHtml(item.employeeCode)}</td>
                        <td>${escapeHtml(item.leaveType)}</td>
                        <td>${escapeHtml(item.startDate)}</td>
                        <td>${escapeHtml(item.endDate)}</td>
                        <td>${escapeHtml(item.totalDays)}</td>
                        <td>
                            <span class="hrl-status ${statusClass}">
                                ${escapeHtml(item.statusText)}
                            </span>
                        </td>
                        <td>
                           
                            <div class="hrl-actions">
                                <button type="button"
                                        class="hrl-action-btn detail"
                                        data-detail="${item.id}"
                                        title="Xem chi tiết">
                                    <i class="bi bi-eye"></i>
                                </button>

                                <button type="button"
                                        class="hrl-action-btn edit"
                                        data-edit="${item.id}"
                                        title="Chỉnh sửa">
                                    <i class="bi bi-pencil-square"></i>
                                </button>

                                ${item.status === "pending" ? `
                                    <button type="button"
                                            class="hrl-action-btn approve"
                                            data-approve="${item.id}"
                                            title="Phê duyệt đơn">
                                        <i class="bi bi-check-lg"></i>
                                    </button>

                                    <button type="button"
                                            class="hrl-action-btn reject"
                                            data-reject="${item.id}"
                                            title="Từ chối đơn">
                                        <i class="bi bi-x-lg"></i>
                                    </button>
                                ` : ""}

                                <button type="button"
                                        class="hrl-action-btn delete"
                                        data-delete="${item.id}"
                                        title="Xóa đơn">
                                    <i class="bi bi-trash"></i>
                                </button>
                            </div>

                        </td>
                    </tr>`;
                }).join("");
            }

            function updateStatistics(statistics) {
                elements.total.textContent = statistics.total ?? 0;
                elements.pending.textContent = statistics.pending ?? 0;
                elements.approved.textContent = statistics.approved ?? 0;
                elements.rejected.textContent = statistics.rejected ?? 0;
            }

            function updateLeaveTypes(types) {
                const selectedValue = elements.type.value;

                elements.type.innerHTML =
                    '<option value="">Tất cả loại nghỉ phép</option>';

                (types ?? []).forEach(type => {
                    const option = document.createElement("option");
                    option.value = type;
                    option.textContent = type;
                    elements.type.appendChild(option);
                });

                if ([...elements.type.options].some(
                    option => option.value === selectedValue
                )) {
                    elements.type.value = selectedValue;
                }
            }

            function updatePagination(pagination) {
                currentPage = pagination.page ?? 1;
                totalPages = pagination.totalPages ?? 0;

                const totalRecords = pagination.totalRecords ?? 0;
                const pageSize = pagination.pageSize ?? 10;

                const from = totalRecords === 0
                    ? 0
                    : (currentPage - 1) * pageSize + 1;

                const to = Math.min(
                    currentPage * pageSize,
                    totalRecords
                );

                elements.paginationInfo.textContent =
                    `Hiển thị ${from} - ${to} / ${totalRecords} đơn`;

                elements.pageInfo.textContent =
                    `${totalPages === 0 ? 0 : currentPage} / ${totalPages}`;

                elements.prev.disabled = currentPage <= 1;
                elements.next.disabled =
                    totalPages === 0 || currentPage >= totalPages;
            }

            async function loadLeaveRequests() {
                const params = new URLSearchParams({
                    keyword: elements.search.value.trim(),
                    leaveType: elements.type.value,
                    status: elements.status.value,
                    month: elements.month.value,
                    page: currentPage
                });

                try {
                    const response = await fetch(
                        `/MBA_HR/LeaveManagementData?${params.toString()}`
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Không thể tải dữ liệu nghỉ phép."
                        );
                    }
                    updateStatistics(result.statistics);
                    updateLeaveTypes(result.filters?.leaveTypes);

                    leaveRequests = result.data ?? [];

                    renderRows(leaveRequests);
                    updatePagination(result.pagination);

                } catch (error) {
                    console.error(error);

                    renderEmpty(
                        "Không thể tải dữ liệu",
                        error.message
                    );

                    elements.paginationInfo.textContent =
                        "Không thể tải dữ liệu";

                    elements.pageInfo.textContent = "0 / 0";
                    elements.prev.disabled = true;
                    elements.next.disabled = true;
                }
            }

            elements.search.addEventListener("input", () => {
                clearTimeout(searchTimer);

                searchTimer = setTimeout(() => {
                    currentPage = 1;
                    loadLeaveRequests();
                }, 350);
            });

            elements.type.addEventListener("change", () => {
                currentPage = 1;
                loadLeaveRequests();
            });

            elements.status.addEventListener("change", () => {
                currentPage = 1;
                loadLeaveRequests();
            });

            elements.month.addEventListener("change", () => {
                currentPage = 1;
                loadLeaveRequests();
            });

            elements.prev.addEventListener("click", () => {
                if (currentPage > 1) {
                    currentPage--;
                    loadLeaveRequests();
                }
            });

            elements.next.addEventListener("click", () => {
                if (currentPage < totalPages) {
                    currentPage++;
                    loadLeaveRequests();
                }
            });

            function openLeaveDetail(id) {
                const request = leaveRequests.find(
                    item => item.id === id
                );

                if (!request) return;

                $("hrlDetailName").textContent = request.employeeName;
                $("hrlDetailCode").textContent = request.employeeCode;
                $("hrlDetailType").textContent = request.leaveType;

                $("hrlDetailDate").textContent =
                    `${request.startDate} - ${request.endDate}`;

                $("hrlDetailDays").textContent =
                    `${request.totalDays} ngày`;

                $("hrlDetailStatus").textContent =
                    request.statusText;

                $("hrlDetailReason").textContent =
                    request.reason || "Không có lý do.";

                $("hrlDetailModal").classList.add("show");
            }

            function closeLeaveDetail() {
                $("hrlDetailModal").classList.remove("show");
            }

            elements.rows.addEventListener("click", event => {
                const button = event.target.closest("[data-detail]");

                if (!button) return;

                openLeaveDetail(Number(button.dataset.detail));
            });
            // =====================================
            // CHỈNH SỬA VÀ XÓA ĐƠN NGHỈ PHÉP
            // =====================================

            function toDateInput(dateText) {
                    return dateText;
                }

                function toServerDate(dateText) {
                    const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(
                        dateText.trim()
                    );

                    if (!match) return "";

                    const [, day, month, year] = match;
                    const date = new Date(Number(year), Number(month) - 1, Number(day));

                    if (
                        date.getFullYear() !== Number(year) ||
                        date.getMonth() !== Number(month) - 1 ||
                        date.getDate() !== Number(day)
                    ) {
                        return "";
                    }

                    return `${year}-${month}-${day}`;
                }

            function closeEditLeave() {
                $("hrlEditModal").classList.remove("show");
            }

            function openEditLeave(id) {
                const item = leaveRequests.find(x => x.id === id);

               if (!item) {
                    alert("Không tìm thấy đơn nghỉ phép.");
                    return;
                }

                $("hrlEditId").value = item.id;
                $("hrlEditEmployee").textContent = item.employeeName;
                $("hrlEditCode").textContent = item.employeeCode;
                $("hrlEditType").value = item.leaveType;
                startPicker.setDate(item.startDate, false, "d/m/Y");
                endPicker.setDate(item.endDate, false, "d/m/Y");
                $("hrlEditReason").value = item.reason || "";
                $("hrlEditError").textContent = "";
                $("hrlEditModal").classList.add("show");
            }

            // Xử lý nút Sửa và Xóa
            elements.rows.addEventListener("click", async event => {
                const editButton = event.target.closest("[data-edit]");
                const deleteButton = event.target.closest("[data-delete]");

                if (editButton) {
                    openEditLeave(Number(editButton.dataset.edit));
                    return;
                }

                if (deleteButton) {
                    const id = Number(deleteButton.dataset.delete);
                    const item = leaveRequests.find(x => x.id === id);

                  if (!item) {
                        alert("Không tìm thấy đơn nghỉ phép.");
                        return;
                    }

                    if (!confirm(
                        `Bạn có chắc muốn xóa đơn nghỉ phép của ${item.employeeName}?`
                    )) return;

                    try {
                        const body = new URLSearchParams({
                            leaveRequestId: id,
                            __RequestVerificationToken: document.querySelector(
                                'input[name="__RequestVerificationToken"]'
                            ).value
                        });

                        const response = await fetch("/MBA_HR/DeleteLeaveRequest", {
                            method: "POST",
                            headers: {
                                "Content-Type": "application/x-www-form-urlencoded"
                            },
                            body
                        });

                        const result = await response.json();

                        if (!response.ok || !result.success) {
                            throw new Error(result.message || "Không thể xóa đơn.");
                        }

                        alert(result.message);

                        currentPage = 1;
                        await loadLeaveRequests();

                    } catch (error) {
                        alert(error.message);
                    }
                }
            });

            // Lưu chỉnh sửa
            $("hrlEditForm").addEventListener("submit", async event => {
                event.preventDefault();

                const id = $("hrlEditId").value;
                const startDate = toServerDate($("hrlEditStart").value);
                const endDate = toServerDate($("hrlEditEnd").value);
                const leaveType = $("hrlEditType").value.trim();
                const reason = $("hrlEditReason").value.trim();

                const errorBox = $("hrlEditError");
                errorBox.textContent = "";

                if (!leaveType || !startDate || !endDate) {
                    errorBox.textContent = "Vui lòng nhập đầy đủ thông tin.";
                    return;
                }

                if (startDate > endDate) {
                    errorBox.textContent =
                        "Ngày bắt đầu không được sau ngày kết thúc.";
                    return;
                }
                if (!startDate || !endDate) {
                    errorBox.textContent =
                        "Ngày không hợp lệ. Vui lòng nhập theo định dạng dd/MM/yyyy.";
                    return;
                }

                try {
                    const body = new URLSearchParams({
                        leaveRequestId: id,
                        leaveType,
                        startDate,
                        endDate,
                        reason,
                        __RequestVerificationToken: document.querySelector(
                            'input[name="__RequestVerificationToken"]'
                        ).value
                    });

                    const response = await fetch("/MBA_HR/UpdateLeaveRequest", {
                        method: "POST",
                        headers: {
                            "Content-Type": "application/x-www-form-urlencoded"
                        },
                        body
                    });

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Không thể cập nhật đơn."
                        );
                    }

                    alert(result.message);

                    closeEditLeave();
                    await loadLeaveRequests();

                } catch (error) {
                    errorBox.textContent = error.message;
                }
            });
            
                /* =====================================
                   DUYỆT / TỪ CHỐI ĐƠN NGHỈ PHÉP
                ===================================== */

                elements.rows.addEventListener("click", async event => {
                    const approveButton = event.target.closest("[data-approve]");
                    const rejectButton = event.target.closest("[data-reject]");

                    if (!approveButton && !rejectButton) return;

                    const id = Number(
                        approveButton?.dataset.approve ??
                        rejectButton?.dataset.reject
                    );

                    const item = leaveRequests.find(x => x.id === id);

                    if (!item || item.status !== "pending") {
                        alert("Đơn này không còn ở trạng thái chờ phê duyệt.");
                        await loadLeaveRequests();
                        return;
                    }

                    const isApprove = Boolean(approveButton);
                    let note = "";

                    if (isApprove) {
                        if (!confirm(
                            `Xác nhận phê duyệt đơn nghỉ phép của ${item.employeeName}?`
                        )) return;
                    } else {
                        note = prompt(
                            `Nhập lý do từ chối đơn nghỉ phép của ${item.employeeName}:`
                        );

                        if (note === null) return;

                        note = note.trim();

                        if (!note) {
                            alert("Vui lòng nhập lý do từ chối.");
                            return;
                        }
                    }

                    const token = document.querySelector(
                        'input[name="__RequestVerificationToken"]'
                    )?.value;

                    try {
                        const endpoint = isApprove
                            ? "/MBA_HR/ApproveLeaveRequest"
                            : "/MBA_HR/RejectLeaveRequest";

                        const response = await fetch(
                            `${endpoint}?id=${encodeURIComponent(id)}`,
                            {
                                method: "POST",
                                headers: {
                                    "Content-Type": "application/json",
                                    "RequestVerificationToken": token
                                },
                                body: JSON.stringify({ note })
                            }
                        );

                        const result = await response.json();

                        if (!response.ok || !result.success) {
                            throw new Error(
                                result.message || "Không thể xử lý đơn nghỉ phép."
                            );
                        }

                        alert(result.message);
                        await loadLeaveRequests();

                    } catch (error) {
                        alert(error.message);
                    }
                });

            // Đóng hộp thoại
            $("hrlEditClose").addEventListener("click", closeEditLeave);
            $("hrlEditCancel").addEventListener("click", closeEditLeave);

            $("hrlEditModal").addEventListener("click", event => {
                if (event.target.id === "hrlEditModal") {
                    closeEditLeave();
                }
            });

            $("hrlDetailClose").addEventListener(
                "click", closeLeaveDetail
            );

            $("hrlDetailCancel").addEventListener(
                "click", closeLeaveDetail
            );

            $("hrlDetailModal").addEventListener("click", event => {
                if (event.target.id === "hrlDetailModal") {
                    closeLeaveDetail();
                }
            });
            $("hrlExport").addEventListener("click", () => {
                const params = new URLSearchParams({
                    keyword: elements.search.value.trim(),
                    leaveType: elements.type.value,
                    status: elements.status.value,
                    month: elements.month.value
                });

                window.location.href =
                    `/MBA_HR/ExportLeaveManagement?${params.toString()}`;
            });
            document.addEventListener("keydown", event => {
                if (event.key === "Escape") {
                    closeLeaveDetail();
                }
            });

            loadLeaveRequests();
        })();
