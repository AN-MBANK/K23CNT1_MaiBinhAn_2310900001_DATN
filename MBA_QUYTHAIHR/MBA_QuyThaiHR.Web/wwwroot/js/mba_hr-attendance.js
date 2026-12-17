// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

(() => {
    const modal = document.getElementById('hraModal');
    const form = document.getElementById('hraAttendanceForm');
    const tbody = document.getElementById('hraAttendanceBody');
    if (!modal || !form || !tbody) return;

    const byId = id => document.getElementById(id);
    const records = [];
    let editingId = null;
    const statusLabels = { ontime: 'Đúng giờ', late: 'Đi muộn', absent: 'Vắng mặt' };
    const today = new Date();
    const localDate = new Date(today.getTime() - today.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
    byId('hraDate').value = localDate;
    byId('hraWorkDate').value = localDate;

    const escapeHtml = value => String(value ?? '').replace(/[&<>"']/g, char => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[char]));
    const duration = (start, end) => {
        if (!start || !end) return '—';
        const [sh, sm] = start.split(':').map(Number);
        const [eh, em] = end.split(':').map(Number);
        let minutes = eh * 60 + em - (sh * 60 + sm);
        if (minutes < 0) minutes += 1440;
        return `${Math.floor(minutes / 60)}h ${String(minutes % 60).padStart(2, '0')}m`;
    };
    const openModal = record => {
        form.reset();
        byId('hraFormError').textContent = '';
        editingId = record ? record.id : null;
        byId('hraModalTitle').textContent = record ? 'Cập nhật chấm công' : 'Điều chỉnh chấm công';
        byId('hraEmployeeName').value = record?.name || '';
        byId('hraEmployeeCode').value = record?.code || '';
        byId('hraEmployeeDepartment').value = record?.department || '';
        byId('hraWorkDate').value = record?.date || localDate;
        byId('hraCheckIn').value = record?.checkIn || '';
        byId('hraCheckOut').value = record?.checkOut || '';
        byId('hraRecordStatus').value = record?.status || 'ontime';
        byId('hraAdjustmentNote').value = record?.note || '';
        modal.classList.add('is-open');
        modal.setAttribute('aria-hidden', 'false');
        document.body.classList.add('hra-modal-open');
        setTimeout(() => byId('hraEmployeeName').focus(), 30);
    };
    const closeModal = () => {
        modal.classList.remove('is-open');
        modal.setAttribute('aria-hidden', 'true');
        document.body.classList.remove('hra-modal-open');
        editingId = null;
    };
    const filteredRecords = () => {
        const date = byId('hraDate').value;
        const department = byId('hraDepartment').value.toLowerCase();
        const status = byId('hraStatus').value;
        const keyword = byId('hraSearch').value.trim().toLowerCase();
        return records.filter(item => (!date || item.date === date)
            && (!department || item.department.toLowerCase() === department)
            && (!status || item.status === status)
            && (!keyword || `${item.name} ${item.code} ${item.department}`.toLowerCase().includes(keyword)));
    };
    const render = () => {
        const list = filteredRecords();
        const departments = [...new Set(records.map(item => item.department).filter(Boolean))].sort();
        const departmentSelect = byId('hraDepartment');
        const currentDepartment = departmentSelect.value;
        departmentSelect.innerHTML = '<option value="">Tất cả phòng ban</option>' + departments.map(dept => `<option value="${escapeHtml(dept)}">${escapeHtml(dept)}</option>`).join('');
        if (departments.includes(currentDepartment)) departmentSelect.value = currentDepartment;

        const distinctEmployees = new Set(records.map(item => item.code.toLowerCase()));
        byId('hraAttendanceBody').innerHTML = list.length ? list.map(item => `
            <tr>
                <td><div class="hra-employee-cell"><span class="hra-avatar">${escapeHtml(item.name.trim().split(/\s+/).slice(-1)[0]?.charAt(0).toUpperCase() || 'N')}</span><strong>${escapeHtml(item.name)}</strong></div></td>
                <td>${escapeHtml(item.code)}</td>
                <td>${escapeHtml(item.department)}</td>
                <td>${escapeHtml(item.date)}</td>
                <td>${escapeHtml(item.checkIn || '—')}</td>
                <td>${escapeHtml(item.checkOut || '—')}</td>
                <td>${duration(item.checkIn, item.checkOut)}</td>
                <td><span class="hra-status-badge ${item.status}">${statusLabels[item.status]}</span></td>
                <td><div class="hra-row-actions"><button type="button" data-action="edit" data-id="${item.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button><button type="button" data-action="delete" data-id="${item.id}" title="Xóa"><i class="bi bi-trash3"></i></button></div></td>
            </tr>`).join('') : `<tr class="hra-empty-row"><td colspan="9"><div class="hra-empty"><div class="hra-empty-icon"><i class="bi bi-calendar2-check"></i></div><strong>${records.length ? 'Không tìm thấy bản ghi phù hợp' : 'Chưa có dữ liệu chấm công'}</strong><span>${records.length ? 'Thử thay đổi điều kiện tìm kiếm hoặc bộ lọc.' : 'Chọn “Điều chỉnh chấm công” để thêm bản ghi minh họa vào danh sách xem trước.'}</span>${records.length ? '' : '<button type="button" class="hra-empty-action" id="hraEmptyOpenBtn">Điều chỉnh chấm công</button>'}</div></td></tr>`;

        const selectedDate = byId('hraDate').value;
        const dayRecords = records.filter(item => !selectedDate || item.date === selectedDate);
        byId('hraStatEmployees').textContent = distinctEmployees.size;
        byId('hraStatRecorded').textContent = dayRecords.filter(item => item.status !== 'absent').length;
        byId('hraStatLate').textContent = dayRecords.filter(item => item.status === 'late').length;
        byId('hraStatAbsent').textContent = dayRecords.filter(item => item.status === 'absent').length;
        byId('hraRecordCount').textContent = `Hiển thị ${list.length} / ${records.length} bản ghi`;
        byId('hraPageLabel').textContent = list.length ? '1 / 1' : '0 / 0';
        const emptyOpen = byId('hraEmptyOpenBtn');
        if (emptyOpen) emptyOpen.addEventListener('click', () => openModal());
    };

    // Link the stat elements without changing the existing visual markup.
    document.querySelectorAll('.hra-stat-card').forEach((card, index) => {
        const value = card.querySelector('strong');
        if (value) value.id = ['hraStatEmployees', 'hraStatRecorded', 'hraStatLate', 'hraStatAbsent'][index];
    });

    byId('hraOpenModalBtn').addEventListener('click', () => openModal());
    byId('hraEmptyOpenBtn')?.addEventListener('click', () => openModal());
    byId('hraCloseModalBtn').addEventListener('click', closeModal);
    byId('hraCancelModalBtn').addEventListener('click', closeModal);
    modal.addEventListener('click', event => { if (event.target === modal) closeModal(); });
    document.addEventListener('keydown', event => { if (event.key === 'Escape' && modal.classList.contains('is-open')) closeModal(); });
    ['hraDate', 'hraDepartment', 'hraStatus', 'hraSearch'].forEach(id => byId(id).addEventListener(id === 'hraSearch' ? 'input' : 'change', render));

    form.addEventListener('submit', event => {
        event.preventDefault();
        const item = {
            id: editingId || `${Date.now()}-${Math.random().toString(16).slice(2)}`,
            name: byId('hraEmployeeName').value.trim(),
            code: byId('hraEmployeeCode').value.trim(),
            department: byId('hraEmployeeDepartment').value.trim(),
            date: byId('hraWorkDate').value,
            checkIn: byId('hraCheckIn').value,
            checkOut: byId('hraCheckOut').value,
            status: byId('hraRecordStatus').value,
            note: byId('hraAdjustmentNote').value.trim()
        };
        if (!item.name || !item.code || !item.department || !item.date) {
            byId('hraFormError').textContent = 'Vui lòng nhập đầy đủ họ tên, mã nhân viên, phòng ban và ngày làm việc.';
            return;
        }
        if (item.status !== 'absent' && !item.checkIn && !item.checkOut) {
            byId('hraFormError').textContent = 'Vui lòng nhập ít nhất giờ vào hoặc giờ ra, hoặc chọn trạng thái Vắng mặt.';
            return;
        }
        if (item.checkIn && item.checkOut && item.checkIn === item.checkOut) {
            byId('hraFormError').textContent = 'Giờ vào và giờ ra không được trùng nhau.';
            return;
        }
        const duplicate = records.some(existing => existing.id !== item.id && existing.code.toLowerCase() === item.code.toLowerCase() && existing.date === item.date);
        if (duplicate) {
            byId('hraFormError').textContent = 'Mã nhân viên đã có bản ghi chấm công trong ngày này.';
            return;
        }
        if (editingId) {
            const index = records.findIndex(existing => existing.id === editingId);
            if (index >= 0) records[index] = item;
        } else records.push(item);
        closeModal();
        byId('hraDate').value = item.date;
        byId('hraDepartment').value = '';
        byId('hraStatus').value = '';
        byId('hraSearch').value = '';
        render();
    });

    tbody.addEventListener('click', event => {
        const button = event.target.closest('button[data-action]');
        if (!button) return;
        const record = records.find(item => item.id === button.dataset.id);
        if (!record) return;
        if (button.dataset.action === 'edit') openModal(record);
        if (button.dataset.action === 'delete' && confirm(`Xóa bản ghi chấm công của ${record.name} ngày ${record.date} khỏi bản xem trước?`)) {
            records.splice(records.indexOf(record), 1);
            render();
        }
    });

    byId('hraExportBtn').addEventListener('click', () => {
        const list = filteredRecords();
        if (!list.length) { alert('Không có bản ghi để xuất.'); return; }
        const rows = [['Họ và tên','Mã nhân viên','Phòng ban','Ngày làm việc','Giờ vào','Giờ ra','Tổng giờ','Trạng thái','Ghi chú'], ...list.map(item => [item.name,item.code,item.department,item.date,item.checkIn,item.checkOut,duration(item.checkIn,item.checkOut),statusLabels[item.status],item.note])];
        const csv = '\ufeff' + rows.map(row => row.map(value => `"${String(value ?? '').replace(/"/g,'""')}"`).join(',')).join('\r\n');
        const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8;' }));
        const link = document.createElement('a'); link.href = url; link.download = 'bao-cao-cham-cong.csv'; link.click(); URL.revokeObjectURL(url);
    });
    

        // =========================================
        // QR USB SCANNER - KEYBOARD WEDGE
        // PROCESS ATTENDANCE
        // =========================================

        const qrScannerInput = byId('hraQrScannerInput');
        const qrScannerStatus = byId('hraScannerStatus');
        const qrScannerResult = byId('hraScannerResult');
                // Chỉ tự động focus trên thiết bị desktop
        const isDesktopScanner = window.matchMedia(
            '(hover: hover) and (pointer: fine)'
        ).matches;

        const focusQrScanner = () => {
            if (isDesktopScanner) {
                qrScannerInput.focus();
            }
        };
        if (qrScannerInput && qrScannerStatus && qrScannerResult) {

            let isProcessingQr = false;

            // API ghi nhận chấm công trực tiếp
            const processAttendanceUrl =
                'scriptElement?.getAttribute("data-endpoint-processattendanceqr")';

            // Cập nhật trạng thái máy quét
            const setScannerStatus = message => {
                const textNode = [...qrScannerStatus.childNodes]
                    .find(node => node.nodeType === Node.TEXT_NODE);

                if (textNode) {
                    textNode.textContent = message;
                }
            };

            // Hiển thị kết quả
            const showScannerResult = (message, type = 'info') => {
                const icon = qrScannerResult.querySelector('i');
                const text = qrScannerResult.querySelector('span');

                if (icon) {
                    icon.className = type === 'success'
                        ? 'bi bi-check-circle'
                        : type === 'error'
                            ? 'bi bi-exclamation-circle'
                            : 'bi bi-info-circle';
                }

                if (text) {
                    text.textContent = message;
                }
            };

            // Định dạng thời gian từ API
            const formatDateTime = value => {
                if (!value) return 'Chưa ghi nhận';

                const date = new Date(value);

                if (Number.isNaN(date.getTime())) {
                    return value;
                }

                return date.toLocaleTimeString('vi-VN', {
                    hour: '2-digit',
                    minute: '2-digit',
                    second: '2-digit'
                });
            };

            // Gửi QR lên server để xử lý chấm công
            const processAttendanceQr = async token => {

                if (isProcessingQr) return;

                isProcessingQr = true;
                qrScannerInput.disabled = true;

                setScannerStatus('Đang xử lý chấm công...');
                showScannerResult('Đang gửi mã QR đến hệ thống...');

                try {

                    const formData = new FormData();

                    formData.append('token', token);

                    // Anti-forgery token
                    const antiForgeryToken = document.querySelector(
                        'input[name="__RequestVerificationToken"]'
                    )?.value;

                    if (antiForgeryToken) {
                        formData.append(
                            '__RequestVerificationToken',
                            antiForgeryToken
                        );
                    }

                    const response = await fetch(processAttendanceUrl, {
                        method: 'POST',
                        body: formData,
                        headers: {
                            'X-Requested-With': 'XMLHttpRequest'
                        },
                        credentials: 'same-origin'
                    });

                    const result = await response.json();

                    if (!response.ok || !result.success) {
                        throw new Error(
                            result.message || 'Không thể xử lý chấm công.'
                        );
                    }

                    const employee = result.employee;
                    const shift = result.shift;

                    const checkIn = formatDateTime(result.checkInTime);
                    const checkOut = formatDateTime(result.checkOutTime);

                    // Lượt 1: Check-in
                    if (result.action === 'checkin') {

                        setScannerStatus('Check-in thành công');

                        showScannerResult(
                            `${result.message} Nhân viên: ${employee.employeeName} | ` +
                            `Mã NV: ${employee.employeeCode} | ` +
                            `Ca: ${shift.shiftName} | Giờ vào: ${checkIn}`,
                            'success'
                        );

                    }

                    // Lượt 2: Check-out
                    else if (result.action === 'checkout') {

                        setScannerStatus('Check-out thành công');

                        showScannerResult(
                            `${result.message} Nhân viên: ${employee.employeeName} | ` +
                            `Mã NV: ${employee.employeeCode} | ` +
                            `Ca: ${shift.shiftName} | ` +
                            `Giờ vào: ${checkIn} | Giờ ra: ${checkOut}`,
                            'success'
                        );

                    }

                    else {

                        setScannerStatus('Đã xử lý');

                        showScannerResult(
                            result.message,
                            'success'
                        );

                    }

                } catch (error) {

                    setScannerStatus('Chấm công thất bại');

                    showScannerResult(
                        error.message || 'Có lỗi xảy ra khi chấm công.',
                        'error'
                    );

                    console.error('QR Attendance Error:', error);

                } finally {

                    isProcessingQr = false;
                    qrScannerInput.disabled = false;
                    qrScannerInput.value = '';

                    focusQrScanner();
                }
            };

            // Sẵn sàng nhận dữ liệu từ máy quét
                 focusQrScanner();

            qrScannerInput.addEventListener('keydown', event => {

                if (event.key !== 'Enter') return;

                event.preventDefault();

                if (isProcessingQr) return;

                const qrValue = qrScannerInput.value.trim();

                if (!qrValue) return;

                processAttendanceQr(qrValue);
            });

            // Tự động focus lại khi mất focus
                  // Chỉ tự động focus lại trên desktop
        qrScannerInput.addEventListener('blur', () => {

            if (
                isDesktopScanner &&
                !modal.classList.contains('is-open') &&
                !isValidatingQr
            ) {
                setTimeout(() => {
                    if (!isValidatingQr) {
                        focusQrScanner();
                    }
                }, 100);
            }
        });
        }


    render();
})();
