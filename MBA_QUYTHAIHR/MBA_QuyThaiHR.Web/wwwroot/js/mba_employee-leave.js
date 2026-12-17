// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

(() => {
    'use strict';

    const urls = {
        data: scriptElement?.dataset.endpointLeaveData,
        submit: scriptElement?.dataset.endpointSubmitLeaveRequest,
        cancel: scriptElement?.dataset.endpointCancelLeaveRequest
    };

    const form = document.getElementById('emlLeaveForm');
    const yearFilter = document.getElementById('emlFilterYear');
    const typeFilter = document.getElementById('emlFilterType');
    const statusFilter = document.getElementById('emlFilterStatus');
    const tableBody = document.getElementById('emlLeaveTableBody');
    const formMessage = document.getElementById('emlFormMessage');
    const submitButton = document.getElementById('emlSubmitButton');

    let currentPage = 1;
    let totalPages = 0;

    const escapeHtml = value => String(value ?? '').replace(/[&<>"']/g, char => ({
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#39;'
    }[char]));

    function showFormMessage(message, isError = false) {
        formMessage.textContent = message;
        formMessage.classList.toggle('text-danger', isError);
    }

    // ==========================================
    // CALCULATE LEAVE DURATION
    // ==========================================
    function updateDuration() {
        const start = document.getElementById('emlStartDate').value;
        const end = document.getElementById('emlEndDate').value;
        const duration = document.getElementById('emlDuration');

        if (!start || !end) {
            duration.value = '';
            return;
        }

        const from = new Date(`${start}T00:00:00`);
        const to = new Date(`${end}T00:00:00`);

        const days = Math.round((to - from) / 86400000) + 1;

        duration.value = days > 0 ? `${days} day(s)` : '';
    }

    function setLoading(message) {
        tableBody.innerHTML = `
            <tr>
                <td colspan="8">${escapeHtml(message)}</td>
            </tr>`;
    }

    // ==========================================
    // RENDER LEAVE REQUEST TABLE
    // ==========================================
    function renderRows(items) {
        if (!items || items.length === 0) {
            tableBody.innerHTML = `
                <tr>
                    <td colspan="8">
                        <div class="eml-empty">
                            <div class="eml-empty-icon">
                                <i class="bi bi-calendar2-x"></i>
                            </div>
                            <strong>No leave requests</strong>
                            <span>Your submitted leave requests will appear here.</span>
                        </div>
                    </td>
                </tr>`;
            return;
        }

        tableBody.innerHTML = items.map(item => {
            const status = String(item.status || '').toLowerCase();

            const statusClass = [
                'pending',
                'approved',
                'rejected',
                'cancelled'
            ].includes(status) ? status : '';

            const action = item.canCancel
                ? `<button type="button"
                           class="eml-cancel-button"
                           data-cancel-id="${Number(item.id)}">
                       Cancel
                   </button>`
                : '—';

            return `
                <tr>
                    <td>${escapeHtml(item.createdAt)}</td>
                    <td>${escapeHtml(item.leaveType)}</td>
                    <td>${escapeHtml(item.startDate)}</td>
                    <td>${escapeHtml(item.endDate)}</td>
                    <td>${Number(item.totalDays) || 0} day(s)</td>
                    <td>${escapeHtml(item.reason)}</td>
                    <td>
                        <span class="eml-status ${statusClass}">
                            ${escapeHtml(item.statusText || item.status)}
                        </span>
                    </td>
                    <td>${action}</td>
                </tr>`;
        }).join('');
    }

    // ==========================================
    // POPULATE LEAVE TYPES
    // ==========================================
    function populateLeaveTypes(types) {
        const current = typeFilter.value;

        typeFilter.innerHTML =
            '<option value="">All leave types</option>' +
            (types || []).map(type => `
                <option value="${escapeHtml(type)}">
                    ${escapeHtml(type)}
                </option>
            `).join('');

        if ((types || []).includes(current)) {
            typeFilter.value = current;
        }

        const requestSelect = document.getElementById('emlLeaveType');

        if (requestSelect.options.length <= 1) {
            requestSelect.innerHTML =
                '<option value="">Select leave type</option>' +
                (types || []).map(type => `
                    <option value="${escapeHtml(type)}">
                        ${escapeHtml(type)}
                    </option>
                `).join('');
        }
    }

    // ==========================================
    // LOAD LEAVE DATA
    // GET /Employee/LeaveData
    // ==========================================
    async function loadLeaveData() {
        setLoading('Loading leave requests...');

        const params = new URLSearchParams({
            page: String(currentPage)
        });

        if (yearFilter.value) {
            params.set('year', yearFilter.value);
        }

        if (typeFilter.value) {
            params.set('leaveType', typeFilter.value);
        }

        if (statusFilter.value) {
            params.set('status', statusFilter.value);
        }

        try {
            if (!urls.data) throw new Error("Thiếu endpoint LeaveData trong mba_Leave.cshtml.");
            const response = await fetch(
                `${urls.data}?${params.toString()}`,
                {
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                }
            );

            const responseText = await response.text();
            let result;
            try { result = responseText ? JSON.parse(responseText) : {}; }
            catch { throw new Error(`Leave API trả về dữ liệu không phải JSON (HTTP ${response.status}).`); }

            if (!response.ok || !result.success) {
                throw new Error(
                    result.message || 'Unable to load leave data.'
                );
            }

            // STATISTICS
            const stats = result.statistics || {};

            document.getElementById('emlApprovedDays').textContent =
                stats.approvedDays ?? 0;

            document.getElementById('emlPendingRequests').textContent =
                stats.pendingRequests ?? 0;

            document.getElementById('emlApprovedRequests').textContent =
                stats.approvedRequests ?? 0;

            document.getElementById('emlRejectedRequests').textContent =
                stats.rejectedRequests ?? 0;

            // FILTER OPTIONS
            populateLeaveTypes(result.filters?.leaveTypes || []);

            // TABLE
            renderRows(result.data || []);

            // PAGINATION
            const pagination = result.pagination || {};

            currentPage = pagination.page || 1;
            totalPages = pagination.totalPages || 0;

            document.getElementById('emlPageNumber').textContent =
                `${totalPages ? currentPage : 0} / ${totalPages}`;

            document.getElementById('emlPaginationInfo').textContent =
                pagination.totalRecords
                    ? `Showing ${(currentPage - 1) * (pagination.pageSize || 10) + 1}–${Math.min(
                        currentPage * (pagination.pageSize || 10),
                        pagination.totalRecords
                    )} of ${pagination.totalRecords} requests`
                    : 'No records to display';

            document.getElementById('emlPrevPage').disabled =
                currentPage <= 1 || totalPages === 0;

            document.getElementById('emlNextPage').disabled =
                currentPage >= totalPages || totalPages === 0;

        } catch (error) {
            setLoading(
                error.message || 'An error occurred while loading data.'
            );

            document.getElementById('emlPaginationInfo').textContent =
                'Unable to load records';

            document.getElementById('emlPageNumber').textContent = '0 / 0';

            document.getElementById('emlPrevPage').disabled = true;
            document.getElementById('emlNextPage').disabled = true;
        }
    }

    // ==========================================
    // DATE INPUT EVENTS
    // ==========================================
    document.getElementById('emlStartDate').addEventListener('change', () => {
        const startDate = document.getElementById('emlStartDate').value;

        document.getElementById('emlEndDate').min = startDate;

        updateDuration();
    });

    document.getElementById('emlEndDate').addEventListener('change', updateDuration);

    // ==========================================
    // SUBMIT LEAVE REQUEST
    // POST /Employee/SubmitLeaveRequest
    // ==========================================
    form.addEventListener('submit', async event => {
        event.preventDefault();

        if (!form.reportValidity()) {
            return;
        }

        const start = document.getElementById('emlStartDate').value;
        const end = document.getElementById('emlEndDate').value;

        if (start > end) {
            showFormMessage(
                'End date must not be earlier than start date.',
                true
            );
            return;
        }

        submitButton.disabled = true;

        showFormMessage('Submitting leave request...');

        try {
            if (!urls.submit) throw new Error("Thiếu endpoint SubmitLeaveRequest.");
            const response = await fetch(urls.submit, {
                method: 'POST',
                body: new FormData(form),
                headers: {
                    'X-Requested-With': 'XMLHttpRequest'
                }
            });

            const responseText = await response.text();
            let result;
            try { result = responseText ? JSON.parse(responseText) : {}; }
            catch { throw new Error(`Leave API trả về dữ liệu không phải JSON (HTTP ${response.status}).`); }

            if (!response.ok || !result.success) {
                throw new Error(
                    result.message || 'Unable to submit leave request.'
                );
            }

            form.reset();

            document.getElementById('emlDuration').value = '';
            document.getElementById('emlEndDate').min = '';

            showFormMessage(
                result.message || 'Leave request submitted successfully.'
            );

            currentPage = 1;

            await loadLeaveData();

        } catch (error) {
            showFormMessage(
                error.message || 'An error occurred while submitting.',
                true
            );
        } finally {
            submitButton.disabled = false;
        }
    });

    // ==========================================
    // FILTER EVENTS
    // ==========================================
    document.getElementById('emlSearchButton').addEventListener('click', () => {
        currentPage = 1;
        loadLeaveData();
    });

    yearFilter.addEventListener('change', () => {
        currentPage = 1;
        loadLeaveData();
    });

    typeFilter.addEventListener('change', () => {
        currentPage = 1;
        loadLeaveData();
    });

    statusFilter.addEventListener('change', () => {
        currentPage = 1;
        loadLeaveData();
    });

    // ==========================================
    // PAGINATION EVENTS
    // ==========================================
    document.getElementById('emlPrevPage').addEventListener('click', () => {
        if (currentPage > 1) {
            currentPage--;
            loadLeaveData();
        }
    });

    document.getElementById('emlNextPage').addEventListener('click', () => {
        if (currentPage < totalPages) {
            currentPage++;
            loadLeaveData();
        }
    });

    // ==========================================
    // CANCEL LEAVE REQUEST
    // POST /Employee/CancelLeaveRequest
    // ==========================================
    tableBody.addEventListener('click', async event => {
        const button = event.target.closest('[data-cancel-id]');

        if (!button) {
            return;
        }

        const id = button.dataset.cancelId;

        if (!confirm(
            'Are you sure you want to cancel this pending leave request?'
        )) {
            return;
        }

        button.disabled = true;

        const token = form.querySelector(
            'input[name="__RequestVerificationToken"]'
        )?.value;

        const body = new FormData();

        body.append('id', id);

        if (token) {
            body.append('__RequestVerificationToken', token);
        }

        try {
            if (!urls.cancel) throw new Error("Thiếu endpoint CancelLeaveRequest.");
            const response = await fetch(urls.cancel, {
                method: 'POST',
                body,
                headers: {
                    'X-Requested-With': 'XMLHttpRequest'
                }
            });

            const responseText = await response.text();
            let result;
            try { result = responseText ? JSON.parse(responseText) : {}; }
            catch { throw new Error(`Leave API trả về dữ liệu không phải JSON (HTTP ${response.status}).`); }

            if (!response.ok || !result.success) {
                throw new Error(
                    result.message || 'Unable to cancel request.'
                );
            }

            await loadLeaveData();

        } catch (error) {
            alert(
                error.message || 'An error occurred while cancelling.'
            );

            button.disabled = false;
        }
    });

    // ==========================================
    // INITIALIZE YEAR FILTER
    // ==========================================
    const currentYear = new Date().getFullYear();

    yearFilter.innerHTML = Array.from(
        { length: 6 },
        (_, index) => {
            const year = currentYear - index;

            return `<option value="${year}">${year}</option>`;
        }
    ).join('');

    yearFilter.value = String(currentYear);

    // INITIAL LOAD
    loadLeaveData();

})();
