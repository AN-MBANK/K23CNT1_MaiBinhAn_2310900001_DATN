// @ts-nocheck

const violationHistoryApi = '/MBA_HR/AttendanceViolationHistoryData';

    const violationTypeLabels = {
        Late: 'Đi muộn',
        EarlyLeave: 'Về sớm',
        MissingCheckOut: 'Thiếu giờ ra'
    };

    const violationStatusLabels = {
        Pending: 'Chờ xác nhận',
        Confirmed: 'Đã xác nhận',
        Rejected: 'Đã từ chối'
    };

    function escapeViolationHtml(value) {
        return String(value ?? '').replace(/[&<>"']/g, char => ({
            '&': '&amp;',
            '<': '&lt;',
            '>': '&gt;',
            '"': '&quot;',
            "'": '&#39;'
        })[char]);
    }

    function formatViolationDate(value) {
        if (!value) return '—';

        const date = new Date(value);

        if (isNaN(date.getTime())) return '—';

        return date.toLocaleDateString('vi-VN');
    }

    function formatViolationPercent(value) {
        if (value === null || value === undefined) return '—';

        return Number(value).toLocaleString('vi-VN', {
            maximumFractionDigits: 2
        }) + '%';
    }

    function renderViolationEmployees(employees) {
        const select = document.getElementById('hvahEmployee');
        const selectedValue = select.value;

        select.innerHTML =
            '<option value="">Tất cả nhân viên</option>';

        employees.forEach(employee => {
            const option = document.createElement('option');

            option.value = employee.id;
            option.textContent =
                `${employee.code} - ${employee.name}`;

            select.appendChild(option);
        });

        if ([...select.options].some(x => x.value === selectedValue)) {
            select.value = selectedValue;
        }
    }

    function renderViolationStatistics(statistics) {
        document.getElementById('totalViolations').textContent =
            statistics.total ?? 0;

        document.getElementById('lateViolations').textContent =
            statistics.late ?? 0;

        document.getElementById('earlyViolations').textContent =
            statistics.earlyLeave ?? 0;

        document.getElementById('missingCheckoutViolations').textContent =
            statistics.missingCheckOut ?? 0;
    }

    function renderViolationHistory(records) {
        const tbody = document.getElementById('violationHistoryBody');
        const count = document.getElementById('violationRecordCount');

        count.textContent = `Hiển thị ${records.length} bản ghi`;

        if (!records.length) {
            tbody.innerHTML = `
                <tr>
                    <td colspan="8">
                        <div class="hvah-empty">
                            <i class="bi bi-clipboard-x"></i>
                            <strong>Chưa có dữ liệu vi phạm</strong>
                            <span>
                                Lịch sử sẽ xuất hiện khi hệ thống ghi nhận
                                vi phạm chấm công.
                            </span>
                        </div>
                    </td>
                </tr>`;

            return;
        }

        tbody.innerHTML = records.map(record => {
            const employee = `
                <strong>${escapeViolationHtml(record.employeeName)}</strong>
                <br>
                <small>${escapeViolationHtml(record.employeeCode)}</small>`;

            const rule = `
                <strong>${escapeViolationHtml(record.ruleCode)}</strong>
                <br>
                <small>${escapeViolationHtml(record.ruleName)}</small>`;

            const statusLabel =
                violationStatusLabels[record.status] ?? record.status ?? '—';

            return `
                <tr>
                    <td>${formatViolationDate(record.violationDate)}</td>

                    <td>${employee}</td>

                    <td>
                        ${escapeViolationHtml(
                            violationTypeLabels[record.violationType]
                            ?? record.violationType
                        )}
                    </td>

                    <td>${rule}</td>

                    <td>${record.violationMinutes ?? 0} phút</td>

                    <td>${formatViolationPercent(record.assessmentPercent)}</td>

                    <td>
                        <span class="hvah-status">
                            ${escapeViolationHtml(statusLabel)}
                        </span>
                    </td>

                    <td>—</td>
                </tr>`;
        }).join('');
    }

    async function loadViolationHistory() {
        const tbody = document.getElementById('violationHistoryBody');

        tbody.innerHTML = `
            <tr>
                <td colspan="8">
                    <div class="hvah-empty">
                        <i class="bi bi-arrow-repeat"></i>
                        <strong>Đang tải dữ liệu...</strong>
                    </div>
                </td>
            </tr>`;

        const params = new URLSearchParams();

        const month = document.getElementById('hvahMonth').value;
        const employeeId = document.getElementById('hvahEmployee').value;
        const violationType = document.getElementById('hvahViolationType').value;
        const status = document.getElementById('hvahStatus').value;

        if (month) params.append('month', month);
        if (employeeId) params.append('employeeId', employeeId);
        if (violationType) params.append('violationType', violationType);
        if (status) params.append('status', status);

        try {
            const response = await fetch(
                `${violationHistoryApi}?${params.toString()}`,
                {
                    method: 'GET',
                    headers: {
                        'Accept': 'application/json'
                    }
                }
            );

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            const result = await response.json();

            if (!result.success) {
                throw new Error(result.message || 'Không thể tải lịch sử vi phạm.');
            }

            renderViolationEmployees(result.employees ?? []);
            renderViolationStatistics(result.statistics ?? {});
            renderViolationHistory(result.data ?? []);

        } catch (error) {
            console.error('Attendance Violation History:', error);

            tbody.innerHTML = `
                <tr>
                    <td colspan="8">
                        <div class="hvah-empty">
                            <i class="bi bi-exclamation-triangle"></i>
                            <strong>Không thể tải dữ liệu</strong>
                            <span>${escapeViolationHtml(error.message)}</span>
                        </div>
                    </td>
                </tr>`;

            document.getElementById('violationRecordCount').textContent =
                'Lỗi tải dữ liệu';
        }
    }

    document.addEventListener('DOMContentLoaded', function () {
        loadViolationHistory();
    });
