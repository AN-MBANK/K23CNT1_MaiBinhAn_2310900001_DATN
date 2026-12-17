// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {
    const modal = document.getElementById("hrContractModal");
    const form = document.getElementById("hrContractForm");
    const rows = document.getElementById("hrContractRows");
    const search = document.getElementById("hrContractSearch");
    const typeFilter = document.getElementById("hrContractType");
    const statusFilter = document.getElementById("hrContractStatus");

    const employeeSelect = document.getElementById("hrcEmployee");
    const idInput = document.getElementById("hrcId");
    const codeInput = document.getElementById("hrcCode");
    const endInput = document.getElementById("hrcEnd");
    const submitButton = document.getElementById("hrcSubmit");

    const token = form.querySelector(
        'input[name="__RequestVerificationToken"]'
    )?.value;

    let contracts = [];
    let employees = [];

    const labels = {
        active: "Đang hiệu lực",
        soon: "Sắp hết hạn",
        expired: "Đã hết hạn",
        inactive: "Đã ngừng"
    };

    const today = () => {
        const d = new Date();
        d.setHours(0, 0, 0, 0);
        return d;
    };

    const escapeHtml = value =>
        String(value ?? "").replace(/[&<>"']/g, ch => ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#39;"
        })[ch]);

    const formatDate = value => {
        if (!value) return "Không thời hạn";

        const d = new Date(value);
        if (Number.isNaN(d.getTime())) return "--";

        return d.toLocaleDateString("vi-VN");
    };

    const dateInputValue = value => {
        if (!value) return "";

        const d = new Date(value);
        if (Number.isNaN(d.getTime())) return "";

        return [
            d.getFullYear(),
            String(d.getMonth() + 1).padStart(2, "0"),
            String(d.getDate()).padStart(2, "0")
        ].join("-");
    };

    function getStatus(contract) {
        if (!contract.isActive) return "inactive";
        if (!contract.end) return "active";

        const end = new Date(contract.end);
        end.setHours(0, 0, 0, 0);

        const diff = Math.ceil(
            (end - today()) / 86400000
        );

        if (diff < 0) return "expired";
        if (diff <= 30) return "soon";

        return "active";
    }

    function openModal(editing = false) {
        modal.classList.add("is-open");
        modal.setAttribute("aria-hidden", "false");
        document.body.classList.add("hrc-modal-open");

        document.getElementById("hrcModalTitle").textContent =
            editing ? "Cập nhật hợp đồng" : "Thêm hợp đồng mới";

        submitButton.innerHTML = editing
            ? '<i class="bi bi-check2"></i> Lưu thay đổi'
            : '<i class="bi bi-check2"></i> Thêm hợp đồng';

        setTimeout(() => codeInput.focus(), 50);
    }

    function closeModal() {
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        document.body.classList.remove("hrc-modal-open");
    }

    function resetForm() {
        form.reset();
        idInput.value = "0";
        codeInput.setCustomValidity("");
        endInput.setCustomValidity("");
    }

    document.getElementById("hrContractOpenModal")
        .addEventListener("click", () => {
            resetForm();
            openModal();
        });

    document.getElementById("hrContractEmptyAdd")
        .addEventListener("click", () => {
            resetForm();
            openModal();
        });

    document.getElementById("hrContractClose")
        .addEventListener("click", closeModal);

    document.getElementById("hrContractCancel")
        .addEventListener("click", closeModal);

    modal.addEventListener("click", e => {
        if (e.target === modal) closeModal();
    });

    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && modal.classList.contains("is-open")) {
            closeModal();
        }
    });

    async function loadContracts() {
        try {
            const response = await fetch("/MBA_HR/ContractsData");
            const result = await response.json();

            if (!response.ok || !result.success) {
                throw new Error(result.message || "Không tải được hợp đồng.");
            }

            contracts = result.data || [];
            employees = result.employees || [];

            renderEmployees();
            render();
        } catch (error) {
            console.error(error);
            rows.innerHTML = `
                <tr><td colspan="7">
                    <div class="hr-contract-empty">
                        <strong>Không tải được dữ liệu hợp đồng</strong>
                        <span>${escapeHtml(error.message)}</span>
                    </div>
                </td></tr>`;
        }
    }

    function renderEmployees(selectedId = "") {
        employeeSelect.innerHTML =
            '<option value="">Chọn nhân viên</option>';

        employees.forEach(employee => {
            const option = document.createElement("option");
            option.value = employee.id;
            option.textContent =
                `${employee.code} - ${employee.name}`;

            if (String(employee.id) === String(selectedId)) {
                option.selected = true;
            }

            employeeSelect.appendChild(option);
        });
    }

    
    
            function render() {
                const keyword = search.value.trim().toLocaleLowerCase("vi");

                const filtered = contracts.filter(c => {
                    const status = getStatus(c);

                    const matchesKeyword =
                        !keyword ||
                        [c.code, c.employee, c.employeeCode]
                            .join(" ")
                            .toLocaleLowerCase("vi")
                            .includes(keyword);

                    const matchesType =
                        !typeFilter.value ||
                        c.type === typeFilter.value;

                    const matchesStatus =
                        !statusFilter.value ||
                        status === statusFilter.value;

                    return matchesKeyword && matchesType && matchesStatus;
                });

                rows.innerHTML = "";

                if (filtered.length === 0) {
                    rows.innerHTML = `
                        <tr>
                            <td colspan="7">
                                <div class="hr-contract-empty">
                                    <i class="bi bi-file-earmark-x"></i>
                                    <strong>
                                        ${contracts.length
                                            ? "Không tìm thấy hợp đồng phù hợp"
                                            : "Chưa có dữ liệu hợp đồng"}
                                    </strong>
                                    <span>
                                        ${contracts.length
                                            ? "Thử thay đổi từ khóa hoặc điều kiện lọc."
                                            : "Thêm hợp đồng đầu tiên để bắt đầu."}
                                    </span>
                                </div>
                            </td>
                        </tr>`;
                } else {
                    filtered.forEach(c => {
                        const status = getStatus(c);
                        const tr = document.createElement("tr");

                        tr.innerHTML = `
                            <td>
                                <span class="hrc-code">
                                    ${escapeHtml(c.code)}
                                </span>
                            </td>
                            <td>
                                <div class="hrc-person">
                                    <strong>${escapeHtml(c.employee)}</strong>
                                    <small>${escapeHtml(c.employeeCode)}</small>
                                </div>
                            </td>
                            <td>${escapeHtml(c.type)}</td>
                            <td>${formatDate(c.start)}</td>
                            <td>${formatDate(c.end)}</td>
                            <td>
                                <span class="hrc-status ${status}">
                                    ${labels[status]}
                                </span>
                            </td>
                            <td>
                                <button type="button"
                                    class="hrc-edit"
                                    title="Sửa hợp đồng">
                                    <i class="bi bi-pencil-square"></i>
                                </button>

                                <button type="button"
                                    class="hrc-delete"
                                    title="${c.isActive
                                        ? "Ngừng hợp đồng"
                                        : "Kích hoạt hợp đồng"}">
                                    <i class="bi ${c.isActive
                                        ? "bi-toggle-on"
                                        : "bi-toggle-off"}"></i>
                                </button>
                            </td>`;

                        tr.querySelector(".hrc-edit")
                            .addEventListener("click", () => editContract(c.id));

                        tr.querySelector(".hrc-delete")
                            .addEventListener("click", () => toggleContract(c));

                        rows.appendChild(tr);
                    });
                }

                const statuses = contracts.map(getStatus);

                document.getElementById("hrContractTotal").textContent =
                    contracts.length;

                document.getElementById("hrContractActive").textContent =
                    statuses.filter(s => s === "active").length;

                document.getElementById("hrContractSoon").textContent =
                    statuses.filter(s => s === "soon").length;

                document.getElementById("hrContractExpired").textContent =
                    statuses.filter(s => s === "expired").length;

                document.getElementById("hrContractResultCount").textContent =
                    `Hiển thị ${filtered.length} / ${contracts.length} hợp đồng`;

                document.getElementById("hrContractPageLabel").textContent =
                    filtered.length ? "1 / 1" : "0 / 0";
            }

    async function postJson(url, data) {
        const response = await fetch(url, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token
            },
            body: JSON.stringify(data)
        });

        const result = await response.json();

        if (!response.ok || !result.success) {
            throw new Error(result.message || "Thao tác thất bại.");
        }

        return result;
    }

    form.addEventListener("submit", async e => {
        e.preventDefault();

        if (!form.reportValidity()) return;

        const start = document.getElementById("hrcStart").value;
        const end = endInput.value;

        if (end && end < start) {
            endInput.setCustomValidity(
                "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu."
            );
            endInput.reportValidity();
            return;
        }

        endInput.setCustomValidity("");

        const id = Number(idInput.value);

        const data = {
            contractNumber: codeInput.value.trim(),
            employeeId: Number(employeeSelect.value),
            contractType: document.getElementById("hrcType").value,
            startDate: start,
            endDate: end || null,
            baseSalary: Number(
                document.getElementById("hrcSalary").value || 0
            ),
            notes: document.getElementById("hrcNotes").value.trim()
        };

        try {
            submitButton.disabled = true;

            const url = id > 0
                ? `/MBA_HR/UpdateContract/${id}`
                : "/MBA_HR/CreateContract";

            const result = await postJson(url, data);

            alert(result.message);
            resetForm();
            closeModal();
            await loadContracts();
        } catch (error) {
            alert(error.message);
        } finally {
            submitButton.disabled = false;
        }
    });

    function editContract(id) {
        const c = contracts.find(x => x.id === id);
        if (!c) return;

        resetForm();

        idInput.value = c.id;
        codeInput.value = c.code;

        document.getElementById("hrcType").value = c.type;
        document.getElementById("hrcStart").value =
            dateInputValue(c.start);

        endInput.value = dateInputValue(c.end);

        document.getElementById("hrcSalary").value = c.salary;

        document.getElementById("hrcNotes").value = c.notes || "";

        renderEmployees(c.employeeId);
        openModal(true);
            }

    async function toggleContract(c) {
        const action = c.isActive ? "ngừng" : "kích hoạt";

        if (!confirm(`Bạn có chắc muốn ${action} hợp đồng ${c.code}?`)) {
            return;
        }

        try {
            const result = await postJson(
                `/MBA_HR/ToggleContractStatus/${c.id}`,
                {}
            );

            alert(result.message);
            await loadContracts();
        } catch (error) {
            alert(error.message);
        }
    }

    [search, typeFilter, statusFilter].forEach(el => {
        el.addEventListener("input", render);
        el.addEventListener("change", render);
    });

    codeInput.addEventListener("input", function () {
        this.setCustomValidity("");
    });

    endInput.addEventListener("input", function () {
        this.setCustomValidity("");
    });

    document.getElementById("hrContractExport")
        .addEventListener("click", () => {
            if (!contracts.length) {
                alert("Chưa có dữ liệu hợp đồng để xuất.");
                return;
            }

            const header = [
                "Mã hợp đồng",
                "Nhân viên",
                "Mã nhân viên",
                "Loại hợp đồng",
                "Ngày bắt đầu",
                "Ngày kết thúc",
                "Mức lương",
                "Trạng thái"
            ];

            const data = contracts.map(c => [
                    c.code,
                    c.employee,
                    c.employeeCode,
                    c.type,
                    formatDate(c.start),
                    formatDate(c.end),
                    c.salary,
                    labels[getStatus(c)]
                ]);

            const csv = [header, ...data]
                .map(row => row.map(v =>
                    `"${String(v ?? "").replace(/"/g, '""')}"`
                ).join(","))
                .join("\r\n");

            const url = URL.createObjectURL(
                new Blob(["\uFEFF" + csv], {
                    type: "text/csv;charset=utf-8;"
                })
            );

            const a = document.createElement("a");
            a.href = url;
            a.download = "danh-sach-hop-dong.csv";
            a.click();

            URL.revokeObjectURL(url);
        });

    loadContracts();
});
