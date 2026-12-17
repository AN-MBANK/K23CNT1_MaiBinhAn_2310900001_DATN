// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

(() => {
            const $ = id => document.getElementById(id);

            const modal = $("hrsModal");
            const form = $("hrsForm");

            const dataUrl = 'scriptElement?.getAttribute("data-endpoint-shiftsdata")';
            const createUrl = 'scriptElement?.getAttribute("data-endpoint-createshift")';
            const updateUrl = 'scriptElement?.getAttribute("data-endpoint-updateshift")';
            const deleteUrl = 'scriptElement?.getAttribute("data-endpoint-deleteshift")';

            const token = form.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value;

            let shifts = [];

          function duration(start, end, breakMinutes) {
            if (!start || !end) return 0;

            const a = start.split(':').map(Number);
            const b = end.split(':').map(Number);

            const startMinutes = a[0] * 60 + a[1];
            const endMinutes = b[0] * 60 + b[1];

            // Ca thông thường phải kết thúc sau giờ bắt đầu.
            if (endMinutes <= startMinutes) return 0;

            return Math.max(
                0,
                endMinutes - startMinutes - (Number(breakMinutes) || 0)
            );
        }
            function formatDuration(minutes) {
                const hours = Math.floor(minutes / 60);
                const remainingMinutes = minutes % 60;

                return remainingMinutes > 0
                    ? `${hours} giờ ${remainingMinutes} phút`
                    : `${hours} giờ`;
            }

            function updatePreview() {
            const minutes = duration(
                $("hrsStart").value,
                $("hrsEnd").value,
                $("hrsBreak").value
            );

            $("hrsDurationPreview").textContent =
                formatDuration(minutes);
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

            function openModal(item = null) {
                form.reset();

                $("hrsEditId").value = item ? item.id : "";

                $("hrsModalTitle").textContent = item
                    ? "Chỉnh sửa ca làm việc"
                    : "Thêm ca làm việc";

                $("hrsCode").value = item ? item.code : "";
                $("hrsName").value = item ? item.name : "";
                $("hrsStart").value = item ? item.start : "08:00";
                $("hrsEnd").value = item ? item.end : "17:00";
                $("hrsBreak").value = item ? item.breakMinutes : 60;

                $("hrsLateGrace").value =
                    item ? item.lateGraceMinutes : 0;

                $("hrsEarlyGrace").value =
                    item ? item.earlyLeaveGraceMinutes : 0;

        

                $("hrsStatusValue").value =
                    item ? item.status : "active";

                $("hrsError").textContent = "";

                updatePreview();

                modal.classList.add("show");
                modal.setAttribute("aria-hidden", "false");
                document.body.classList.add("hrs-modal-open");

                $("hrsCode").focus();
            }

            function closeModal() {
                modal.classList.remove("show");
                modal.setAttribute("aria-hidden", "true");
                document.body.classList.remove("hrs-modal-open");
            }

            function render() {
                const keyword = $("hrsSearch").value.trim().toLowerCase();
                const status = $("hrsStatus").value;

                const filtered = shifts.filter(item => {
                    const matchesKeyword =
                        !keyword ||
                        `${item.code} ${item.name}`
                            .toLowerCase()
                            .includes(keyword);

                    const matchesStatus =
                        !status || item.status === status;

                    return matchesKeyword && matchesStatus;
                });

                $("hrsCountLabel").textContent =
                    `${filtered.length} / ${shifts.length} ca làm việc`;

                $("hrsPageLabel").textContent =
                    filtered.length ? "1 / 1" : "0 / 0";

                if (filtered.length === 0) {
                    $("hrsRows").innerHTML = `
                        <tr>
                            <td colspan="10">
                                <div class="hrs-empty">
                                    <i class="bi bi-calendar-x"></i>
                                    <strong>
                                        ${shifts.length
                                            ? "Không tìm thấy ca làm việc phù hợp"
                                            : "Chưa có dữ liệu ca làm việc"}
                                    </strong>
                                    <span>
                                        ${shifts.length
                                            ? "Thử thay đổi từ khóa hoặc bộ lọc."
                                            : "Thêm ca làm việc để hiển thị danh sách tại đây."}
                                    </span>
                                    ${shifts.length ? "" : `
                                        <button type="button"
                                            class="hrs-empty-add"
                                            id="hrsEmptyAdd">
                                            + Thêm ca làm việc
                                        </button>
                                    `}
                                </div>
                            </td>
                        </tr>`;

                    $("hrsEmptyAdd")?.addEventListener(
                        "click", () => openModal()
                    );

                    return;
                }

                $("hrsRows").innerHTML = filtered.map(item => {
                    const minutes = duration(
                        item.start,
                        item.end,
                        item.breakMinutes
                    );

                    return `
                        <tr>
                            <td>
                                <span class="hrs-code">
                                    ${escapeHtml(item.code)}
                                </span>
                            </td>

                            <td>
                                <strong class="hrs-shift-name">
                                    ${escapeHtml(item.name)}
                                </strong>
                            </td>

                            <td>${escapeHtml(item.start)}</td>

                           <td>${escapeHtml(item.end)}</td>

                                  <td>${item.breakMinutes} phút</td>

                                <td>${item.lateGraceMinutes} phút</td>

                                <td>${item.earlyLeaveGraceMinutes} phút</td>

                                <td>
                                    <strong>${formatDuration(minutes)}</strong>
                                </td>

                            <td>
                                <span class="hrs-status ${item.status}">
                                    ${item.status === "active"
                                        ? "Đang hoạt động"
                                        : "Ngừng hoạt động"}
                                </span>
                            </td>

                            <td>
                                <div class="hrs-actions">
                                    <button type="button"
                                        class="hrs-action edit"
                                        data-edit="${item.id}"
                                        title="Chỉnh sửa">
                                        <i class="bi bi-pencil-square"></i>
                                    </button>

                                    ${item.status === "active" ? `
                                        <button type="button"
                                            class="hrs-action delete"
                                            data-delete="${item.id}"
                                            title="Ngừng hoạt động">
                                            <i class="bi bi-pause-circle"></i>
                                        </button>
                                    ` : ""}
                                </div>
                            </td>
                        </tr>`;
                }).join("");
            }

            function renderStatistics(statistics) {
                $("hrsTotal").textContent = statistics.total ?? 0;
                $("hrsActiveCount").textContent = statistics.active ?? 0;

                $("hrsHours").textContent =
                    statistics.totalHoursText ?? "0 giờ";
            }

            async function loadShifts() {
                try {
                    const params = new URLSearchParams({
                        keyword: $("hrsSearch").value.trim(),
                        status: $("hrsStatus").value
                    });

                    const response = await fetch(`${dataUrl}?${params}`);

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Không thể tải danh sách ca làm việc."
                        );
                    }

                    shifts = result.data || [];

                    renderStatistics(result.statistics || {});
                    render();

                } catch (error) {
                    console.error(error);

                    $("hrsRows").innerHTML = `
                        <tr>
                            <td colspan="10">
                                <div class="hrs-empty">
                                    <i class="bi bi-exclamation-circle"></i>
                                    <strong>Không thể tải dữ liệu</strong>
                                    <span>${escapeHtml(error.message)}</span>
                                </div>
                            </td>
                        </tr>`;
                }
            }

            async function saveShift(event) {
                event.preventDefault();

                const id = $("hrsEditId").value;

                const payload = {
                    shiftId: id || 0,
                    shiftCode: $("hrsCode").value.trim().toUpperCase(),
                    shiftName: $("hrsName").value.trim(),
                    startTime: $("hrsStart").value,
                    endTime: $("hrsEnd").value,
                    breakMinutes: $("hrsBreak").value,
                    lateGraceMinutes: $("hrsLateGrace").value,
                    earlyLeaveGraceMinutes: $("hrsEarlyGrace").value,
                    isOvernight: false,
                    isActive: $("hrsStatusValue").value === "active"
                };

                const errorBox = $("hrsError");
                errorBox.textContent = "";

                const grossMinutes = duration(
                    payload.startTime,
                    payload.endTime,
                    0
                );
                 if (!payload.shiftCode || !payload.shiftName ||
                    !payload.startTime || !payload.endTime) {
                    errorBox.textContent =
                        "Vui lòng nhập đầy đủ các trường bắt buộc.";
                    return;
                }

                if (grossMinutes <= 0) {
                    errorBox.textContent =
                        "Thời gian ca làm việc không hợp lệ.";
                    return;
                }

                if (Number(payload.breakMinutes) >= grossMinutes) {
                    errorBox.textContent =
                        "Thời gian nghỉ phải nhỏ hơn thời lượng ca.";
                    return;
                }

                const body = new URLSearchParams();

                Object.entries(payload).forEach(([key, value]) => {
                    body.append(key, value);
                });

                if (token) {
                    body.append("__RequestVerificationToken", token);
                }

                try {
                    const response = await fetch(
                        id ? updateUrl : createUrl,
                        {
                            method: "POST",
                            headers: {
                                "Content-Type":
                                    "application/x-www-form-urlencoded"
                            },
                            body
                        }
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Không thể lưu ca làm việc."
                        );
                    }

                    closeModal();
                    await loadShifts();

                } catch (error) {
                    errorBox.textContent = error.message;
                }
            }

            async function deactivateShift(id) {
                const item = shifts.find(
                    shift => String(shift.id) === String(id)
                );

                if (!item) return;

                const confirmed = confirm(
                    `Ngừng hoạt động ca "${item.name}"?`
                );

                if (!confirmed) return;

                const body = new URLSearchParams();
                body.append("shiftId", id);

                if (token) {
                    body.append("__RequestVerificationToken", token);
                }

                try {
                    const response = await fetch(deleteUrl, {
                        method: "POST",
                        headers: {
                            "Content-Type":
                                "application/x-www-form-urlencoded"
                        },
                        body
                    });

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || "Không thể cập nhật trạng thái ca."
                        );
                    }

                    await loadShifts();

                } catch (error) {
                    alert(error.message);
                }
            }

            $("hrsOpenAdd").addEventListener(
                "click", () => openModal()
            );

            $("hrsClose").addEventListener("click", closeModal);
            $("hrsCancel").addEventListener("click", closeModal);

            modal.addEventListener("click", event => {
                if (event.target === modal) closeModal();
            });

            document.addEventListener("keydown", event => {
                if (event.key === "Escape" &&
                    modal.classList.contains("show")) {
                    closeModal();
                }
            });

            ["hrsStart", "hrsEnd", "hrsBreak"]
            .forEach(id => {
                $(id).addEventListener("input", updatePreview);
                $(id).addEventListener("change", updatePreview);
            });

            $("hrsSearch").addEventListener("input", render);
            $("hrsStatus").addEventListener("change", render);

            form.addEventListener("submit", saveShift);

            $("hrsRows").addEventListener("click", event => {
                const editButton = event.target.closest("[data-edit]");
                const deleteButton = event.target.closest("[data-delete]");

                if (editButton) {
                    const item = shifts.find(
                        shift => String(shift.id) === editButton.dataset.edit
                    );

                    if (item) openModal(item);
                }

                if (deleteButton) {
                    deactivateShift(deleteButton.dataset.delete);
                }
            });

            loadShifts();
        })();
