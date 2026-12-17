// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

(() => {
            "use strict";

            const $ = id => document.getElementById(id);

            const urls = {
                data: 'scriptElement?.getAttribute("data-endpoint-schedulesdata")',
                lookups: 'scriptElement?.getAttribute("data-endpoint-schedulelookups")',
                create: 'scriptElement?.getAttribute("data-endpoint-createschedule")',
                update: 'scriptElement?.getAttribute("data-endpoint-updateschedule")',
                delete: 'scriptElement?.getAttribute("data-endpoint-deleteschedule")'
            };

            const form = $("hscForm");
            const modal = $("hscModal");

            const token = form.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value;

            let employees = [];
            let shifts = [];
            let schedules = [];

            function escapeHtml(value) {
                return String(value ?? "").replace(/[&<>"']/g, char => ({
                    "&": "&amp;",
                    "<": "&lt;",
                    ">": "&gt;",
                    '"': "&quot;",
                    "'": "&#39;"
                })[char]);
            }

            function formatDate(value) {
                if (!value) return "—";

                const parts = value.split("-");
                return `${parts[2]}/${parts[1]}/${parts[0]}`;
            }

            function selectedShift() {
                const id = Number($("hscShift").value);
                return shifts.find(x => x.id === id);
            }

            function updateShiftPreview() {
                const shift = selectedShift();

                if (!shift) {
                    $("hscShiftPreview").innerHTML = `
                        <i class="bi bi-clock"></i>
                        <span>Chọn ca làm việc để xem thời gian.</span>`;
                    return;
                }

                $("hscShiftPreview").innerHTML = `
                    <i class="bi bi-clock"></i>
                    <span>
                        <strong>${escapeHtml(shift.name)}</strong>
                        &nbsp; ${escapeHtml(shift.start)} – ${escapeHtml(shift.end)}
                        ${shift.isOvernight ? " · Ca qua đêm" : ""}
                    </span>`;
            }

            function fillLookups() {
                $("hscEmployee").innerHTML =
                    '<option value="">Chọn nhân viên</option>' +
                    employees.map(e => `
                        <option value="${e.id}">
                            ${escapeHtml(e.code)} - ${escapeHtml(e.name)}
                        </option>
                    `).join("");

                $("hscEmployeeFilter").innerHTML =
                    '<option value="">Tất cả nhân viên</option>' +
                    employees.map(e => `
                        <option value="${e.id}">
                            ${escapeHtml(e.code)} - ${escapeHtml(e.name)}
                        </option>
                    `).join("");

                $("hscShift").innerHTML =
                    '<option value="">Chọn ca làm việc</option>' +
                    shifts.map(s => `
                        <option value="${s.id}">
                            ${escapeHtml(s.name)} (${escapeHtml(s.start)} - ${escapeHtml(s.end)})
                        </option>
                    `).join("");
            }

            function renderStatistics(statistics) {
                $("hscTotal").textContent = statistics.total ?? 0;
                $("hscEmployees").textContent = statistics.employees ?? 0;

                const from = $("hscDateFrom").value;
                const to = $("hscDateTo").value;

                $("hscDateLabel").textContent =
                    from && to ? "Khoảng ngày" :
                    from ? "Từ ngày" :
                    to ? "Đến ngày" : "Tất cả";
            }

            function renderRows() {
                $("hscCount").textContent =
                    `${schedules.length} lịch phân công`;

                if (!schedules.length) {
                    $("hscRows").innerHTML = `
                        <tr>
                            <td colspan="7">
                                <div class="hsc-empty">
                                    <i class="bi bi-calendar-x"></i>
                                    <strong>Chưa có lịch phân công</strong>
                                    <span>Hãy chọn bộ lọc khác hoặc tạo lịch mới.</span>
                                </div>
                            </td>
                        </tr>`;
                    return;
                }

                $("hscRows").innerHTML = schedules.map(item => `
                    <tr>
                        <td>
                            <strong>${formatDate(item.workDate)}</strong>
                        </td>

                        <td>
                            <span class="hsc-code">
                                ${escapeHtml(item.employeeCode)}
                            </span>
                        </td>

                        <td>
                            <strong class="hsc-employee-name">
                                ${escapeHtml(item.employeeName)}
                            </strong>
                        </td>

                        <td>
                            <span class="hsc-shift-name">
                                ${escapeHtml(item.shiftName)}
                            </span>
                        </td>

                        <td>
                            <span class="hsc-time">
                                ${escapeHtml(item.startTime)} – ${escapeHtml(item.endTime)}
                            </span>
                            ${item.isOvernight
                                ? '<small class="hsc-overnight">Qua đêm</small>'
                                : ''}
                        </td>

                        <td>
                            <span class="hsc-notes">
                                ${escapeHtml(item.notes || "—")}
                            </span>
                        </td>

                        <td>
                            <div class="hsc-actions">
                                <button type="button"
                                        class="hsc-action edit"
                                        data-edit="${item.id}"
                                        title="Chỉnh sửa">
                                    <i class="bi bi-pencil-square"></i>
                                </button>

                                <button type="button"
                                        class="hsc-action delete"
                                        data-delete="${item.id}"
                                        title="Hủy lịch">
                                    <i class="bi bi-trash3"></i>
                                </button>
                            </div>
                        </td>
                    </tr>
                `).join("");
            }

            async function loadLookups() {
                const response = await fetch(urls.lookups);
                const result = await response.json();

                if (!response.ok || !result.success) {
                    throw new Error(result.message || "Không tải được danh sách nhân viên và ca.");
                }

                employees = result.employees || [];
                shifts = result.shifts || [];

                fillLookups();
            }

            async function loadSchedules() {
                $("hscRows").innerHTML = `
                    <tr><td colspan="7">
                        <div class="hsc-empty">
                            <i class="bi bi-arrow-repeat"></i>
                            <strong>Đang tải dữ liệu...</strong>
                        </div>
                    </td></tr>`;

                try {
                    const params = new URLSearchParams();

                    if ($("hscDateFrom").value)
                        params.set("dateFrom", $("hscDateFrom").value);

                    if ($("hscDateTo").value)
                        params.set("dateTo", $("hscDateTo").value);

                    if ($("hscEmployeeFilter").value)
                        params.set("employeeId", $("hscEmployeeFilter").value);

                    const response = await fetch(`${urls.data}?${params}`);
                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(result.message || "Không tải được lịch làm việc.");
                    }

                    schedules = result.data || [];

                    renderStatistics(result.statistics || {});
                    renderRows();

                } catch (error) {
                    console.error(error);

                    $("hscRows").innerHTML = `
                        <tr><td colspan="7">
                            <div class="hsc-empty hsc-error-state">
                                <i class="bi bi-exclamation-circle"></i>
                                <strong>Không thể tải dữ liệu</strong>
                                <span>${escapeHtml(error.message)}</span>
                            </div>
                        </td></tr>`;
                }
            }

            function openModal(item = null) {
                form.reset();

                $("hscScheduleId").value = item ? item.id : "";
                $("hscModalTitle").textContent =
                    item ? "Chỉnh sửa lịch phân ca" : "Phân ca làm việc";

                $("hscEmployee").value = item ? item.employeeId : "";
                $("hscShift").value = item ? item.shiftId : "";
                $("hscWorkDate").value = item ? item.workDate : new Date().toISOString().slice(0, 10);
                $("hscNotes").value = item ? (item.notes || "") : "";

                $("hscError").textContent = "";

                $("hscSave").innerHTML = item
                    ? '<i class="bi bi-check2"></i> Cập nhật lịch'
                    : '<i class="bi bi-check2"></i> Lưu lịch phân công';

                updateShiftPreview();

                modal.classList.add("show");
                modal.setAttribute("aria-hidden", "false");
                document.body.classList.add("hsc-modal-open");
            }

            function closeModal() {
                modal.classList.remove("show");
                modal.setAttribute("aria-hidden", "true");
                document.body.classList.remove("hsc-modal-open");
            }

            async function saveSchedule(event) {
                event.preventDefault();

                $("hscError").textContent = "";

                const scheduleId = $("hscScheduleId").value;

                const employeeId = $("hscEmployee").value;
                const shiftId = $("hscShift").value;
                const workDate = $("hscWorkDate").value;

                if (!employeeId || !shiftId || !workDate) {
                    $("hscError").textContent =
                        "Vui lòng chọn nhân viên, ca làm và ngày làm việc.";
                    return;
                }

                const payload = new FormData();

                payload.append("__RequestVerificationToken", token || "");
                payload.append("employeeId", employeeId);
                payload.append("shiftId", shiftId);
                payload.append("workDate", workDate);
                payload.append("notes", $("hscNotes").value);

                let url = urls.create;

                if (scheduleId) {
                    url = urls.update;
                    payload.append("scheduleId", scheduleId);
                }

                $("hscSave").disabled = true;

                try {
                    const response = await fetch(url, {
                        method: "POST",
                        body: payload
                    });

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(result.message || "Không thể lưu lịch phân công.");
                    }

                    closeModal();
                    await loadSchedules();

                } catch (error) {
                    $("hscError").textContent = error.message;
                } finally {
                    $("hscSave").disabled = false;
                }
            }

            async function deleteSchedule(id) {
                const item = schedules.find(x => x.id === id);

                if (!item) return;

                const confirmed = confirm(
                    `Bạn có chắc muốn hủy lịch của ${item.employeeName} ngày ${formatDate(item.workDate)}?`
                );

                if (!confirmed) return;

                const payload = new FormData();
                payload.append("__RequestVerificationToken", token || "");
                payload.append("scheduleId", id);

                try {
                    const response = await fetch(urls.delete, {
                        method: "POST",
                        body: payload
                    });

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(result.message || "Không thể hủy lịch.");
                    }

                    await loadSchedules();

                } catch (error) {
                    alert(error.message);
                }
            }

            $("hscAdd").addEventListener("click", () => openModal());
            $("hscClose").addEventListener("click", closeModal);
            $("hscCancel").addEventListener("click", closeModal);
            $("hscSearch").addEventListener("click", loadSchedules);
            $("hscReload").addEventListener("click", loadSchedules);
            $("hscShift").addEventListener("change", updateShiftPreview);
            form.addEventListener("submit", saveSchedule);

            $("hscReset").addEventListener("click", () => {
                $("hscDateFrom").value = "";
                $("hscDateTo").value = "";
                $("hscEmployeeFilter").value = "";
                loadSchedules();
            });

            $("hscRows").addEventListener("click", event => {
                const editButton = event.target.closest("[data-edit]");
                const deleteButton = event.target.closest("[data-delete]");

                if (editButton) {
                    const id = Number(editButton.dataset.edit);
                    const item = schedules.find(x => x.id === id);
                    if (item) openModal(item);
                }

                if (deleteButton) {
                    deleteSchedule(Number(deleteButton.dataset.delete));
                }
            });

            modal.addEventListener("click", event => {
                if (event.target === modal) closeModal();
            });

            document.addEventListener("keydown", event => {
                if (event.key === "Escape" && modal.classList.contains("show")) {
                    closeModal();
                }
            });

            async function init() {
                try {
                    await loadLookups();
                    await loadSchedules();
                } catch (error) {
                    console.error(error);

                    $("hscRows").innerHTML = `
                        <tr><td colspan="7">
                            <div class="hsc-empty hsc-error-state">
                                <i class="bi bi-exclamation-circle"></i>
                                <strong>Không thể khởi tạo trang</strong>
                                <span>${escapeHtml(error.message)}</span>
                            </div>
                        </td></tr>`;
                }
            }

            init();
        })();
