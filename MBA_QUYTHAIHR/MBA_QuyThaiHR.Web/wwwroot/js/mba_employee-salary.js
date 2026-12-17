// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

(() => {
    'use strict';

    const urls = {
        data: scriptElement?.dataset.endpointSalaryData,
        export: scriptElement?.dataset.endpointExportSalaryHistory
    };

    const periodInput = document.getElementById('emsPeriod');
    const yearFilter = document.getElementById('emsYear');
    const statusFilter = document.getElementById('emsPaymentStatus');
    const tableBody = document.getElementById('emsPayrollTableBody');

    let currentPage = 1;
    let totalPages = 0;
    let yearOptionsLoaded = false;

    const money = value => {
        if (value === null || value === undefined) return '—';

        return new Intl.NumberFormat('vi-VN', {
            style: 'currency',
            currency: 'VND',
            maximumFractionDigits: 0
        }).format(Number(value));
    };

    const setText = (id, value) => {
        const element = document.getElementById(id);
        if (element) element.textContent = value ?? '—';
    };

    const escapeHtml = value =>
        String(value ?? '').replace(/[&<>"']/g, char => ({
            '&': '&amp;',
            '<': '&lt;',
            '>': '&gt;',
            '"': '&quot;',
            "'": '&#39;'
        }[char]));

    function setMoney(id, value) {
        setText(id, money(value));
    }

    function renderEmpty(message) {
        tableBody.innerHTML = `
            <tr>
                <td colspan="8">
                    <div class="ems-empty">
                        <div class="ems-empty-icon">
                            <i class="bi bi-receipt-cutoff"></i>
                        </div>
                        <strong>${escapeHtml(message)}</strong>
                        <span>Your monthly payroll history will appear here.</span>
                    </div>
                </td>
            </tr>`;
    }

    // ==========================================
    // UPDATE SALARY OVERVIEW
    // ==========================================
    function renderSummary(summary) {
        if (!summary) {
            [
                'emsNetHighlight',
                'emsBaseSalary',
                'emsAllowancesBonus',
                'emsTotalDeductions',
                'emsDetailBase',
                'emsDetailAllowance',
                'emsDetailBonus',
                'emsDetailOtherIncome',
                'emsGrossSalary',
                'emsSocialInsurance',
                'emsHealthInsurance',
                'emsUnemploymentInsurance',
                'emsPersonalIncomeTax',
                'emsOtherDeduction',
                'emsDetailDeductions',
                'emsNetSalary'
            ].forEach(id => setText(id, '—'));

            setText('emsPaymentStatusText', '—');
            setText('emsPaymentDate', '—');
            setText('emsPaymentMethod', '—');
            setText('emsTransactionReference', '—');

            return;
        }

        const extraIncome =
            Number(summary.overtimePay || 0) +
            Number(summary.otherIncome || 0);

        const allowanceBonus =
            Number(summary.allowance || 0) +
            Number(summary.bonus || 0) +
            extraIncome;

        setMoney('emsNetHighlight', summary.netSalary);
        setMoney('emsBaseSalary', summary.baseSalary);
        setMoney('emsAllowancesBonus', allowanceBonus);
        setMoney('emsTotalDeductions', summary.deduction);

        setMoney('emsDetailBase', summary.baseSalary);
        setMoney('emsDetailAllowance', summary.allowance);
        setMoney('emsDetailBonus', summary.bonus);
        setMoney('emsDetailOtherIncome', extraIncome);

        setMoney('emsGrossSalary', summary.grossSalary);

        setMoney('emsSocialInsurance', summary.socialInsurance);
        setMoney('emsHealthInsurance', summary.healthInsurance);
        setMoney('emsUnemploymentInsurance', summary.unemploymentInsurance);
        setMoney('emsPersonalIncomeTax', summary.personalIncomeTax);
        setMoney('emsOtherDeduction', summary.otherDeduction);

        setMoney('emsDetailDeductions', summary.deduction);
        setMoney('emsNetSalary', summary.netSalary);

        const status = summary.paymentStatus || 'Unpaid';

        const statusText = {
            Paid: 'Paid',
            Pending: 'Pending',
            Processing: 'Processing',
            Failed: 'Failed',
            Unpaid: 'Unpaid'
        };

        const statusElement =
            document.getElementById('emsPaymentStatusText');

        statusElement.textContent = statusText[status] || status;

        statusElement.className =
            `ems-payment-status ${status.toLowerCase()}`;

        setText('emsPaymentDate', summary.paymentDate);
        setText('emsPaymentMethod', summary.paymentMethod);
        setText('emsTransactionReference', summary.transactionReference);
    }

    // ==========================================
    // RENDER PAYROLL HISTORY
    // ==========================================
    function renderHistory(items) {
        if (!items || items.length === 0) {
            renderEmpty('No payroll records');
            return;
        }

        tableBody.innerHTML = items.map(item => {
            const allowanceBonus =
                Number(item.allowance || 0) +
                Number(item.bonus || 0) +
                Number(item.overtimePay || 0) +
                Number(item.otherIncome || 0);

            const status = item.paymentStatus || 'Unpaid';

            return `
                <tr>
                    <td>${String(item.payrollMonth).padStart(2, '0')}/${item.payrollYear}</td>
                    <td>${money(item.baseSalary)}</td>
                    <td>${money(allowanceBonus)}</td>
                    <td>${money(item.deduction)}</td>
                    <td>${money(item.netSalary)}</td>
                    <td>${escapeHtml(item.paymentDate)}</td>
                    <td>
                        <span class="ems-status ${escapeHtml(status.toLowerCase())}">
                            ${escapeHtml(status)}
                        </span>
                    </td>
                    <td>
                        <button type="button"
                                class="ems-detail-button"
                                data-month="${item.payrollMonth}"
                                data-year="${item.payrollYear}"
                                title="View payroll details">
                            <i class="bi bi-eye"></i>
                        </button>
                    </td>
                </tr>`;
        }).join('');
    }

    // ==========================================
    // LOAD SALARY DATA
    // GET /Employee/SalaryData
    // ==========================================
    async function loadSalary() {
        renderEmpty('Loading payroll records...');

        const selectedPeriod = periodInput.value;
        const [periodYear, month] = selectedPeriod
            ? selectedPeriod.split('-').map(Number)
            : [new Date().getFullYear(), new Date().getMonth() + 1];

        const params = new URLSearchParams({
            periodYear: String(periodYear),
            month: String(month),
            page: String(currentPage)
        });

        if (yearFilter.value) {
            params.set('year', yearFilter.value);
        }

        if (statusFilter.value) {
            params.set('paymentStatus', statusFilter.value);
        }

        try {
            if (!urls.data) throw new Error("Thiếu endpoint SalaryData trong mba_Salary.cshtml.");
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
            catch { throw new Error(`Salary API trả về dữ liệu không phải JSON (HTTP ${response.status}).`); }

            if (!response.ok || !result.success) {
                throw new Error(
                    result.message || 'Unable to load salary data.'
                );
            }

            renderSummary(result.summary);
            renderHistory(result.data || []);

            // Year options
            if (!yearOptionsLoaded) {
                const selectedYear = yearFilter.value;

                yearFilter.innerHTML =
                    '<option value="">All years</option>' +
                    (result.years || []).map(year => `
                        <option value="${year}">${year}</option>
                    `).join('');

                yearFilter.value = selectedYear;
                yearOptionsLoaded = true;
            }

            // Pagination
            const pagination = result.pagination || {};

            currentPage = pagination.page || 1;
            totalPages = pagination.totalPages || 0;

            setText(
                'emsPageNumber',
                `${totalPages ? currentPage : 0} / ${totalPages}`
            );

            setText(
                'emsPaginationInfo',
                pagination.totalRecords
                    ? `Showing ${(currentPage - 1) * pagination.pageSize + 1}–${Math.min(
                        currentPage * pagination.pageSize,
                        pagination.totalRecords
                    )} of ${pagination.totalRecords} records`
                    : 'No records to display'
            );

            document.getElementById('emsPrevPage').disabled =
                currentPage <= 1 || totalPages === 0;

            document.getElementById('emsNextPage').disabled =
                currentPage >= totalPages || totalPages === 0;

        } catch (error) {
            renderEmpty(error.message || 'Unable to load payroll data.');

            setText('emsPaginationInfo', 'Unable to load records');
            setText('emsPageNumber', '0 / 0');

            document.getElementById('emsPrevPage').disabled = true;
            document.getElementById('emsNextPage').disabled = true;
        }
    }

    // ==========================================
    // EVENTS
    // ==========================================

    periodInput.addEventListener('change', () => {
        loadSalary();
    });

    document.getElementById('emsSearchButton')
        .addEventListener('click', () => {
            currentPage = 1;
            loadSalary();
        });

    yearFilter.addEventListener('change', () => {
        currentPage = 1;
        loadSalary();
    });

    statusFilter.addEventListener('change', () => {
        currentPage = 1;
        loadSalary();
    });

    document.getElementById('emsPrevPage')
        .addEventListener('click', () => {
            if (currentPage > 1) {
                currentPage--;
                loadSalary();
            }
        });

    document.getElementById('emsNextPage')
        .addEventListener('click', () => {
            if (currentPage < totalPages) {
                currentPage++;
                loadSalary();
            }
        });

    // Xem chi tiết một kỳ lương từ lịch sử
    tableBody.addEventListener('click', event => {
        const button = event.target.closest('[data-month][data-year]');

        if (!button) return;

        const month = String(button.dataset.month).padStart(2, '0');

        periodInput.value = `${button.dataset.year}-${month}`;

        loadSalary();

        window.scrollTo({
            top: 0,
            behavior: 'smooth'
        });
    });

    // Export Excel
    document.getElementById('emsExportButton')
        .addEventListener('click', () => {
            const params = new URLSearchParams();

            if (yearFilter.value) {
                params.set('year', yearFilter.value);
            }

            if (statusFilter.value) {
                params.set('paymentStatus', statusFilter.value);
            }

            if (!urls.export) { renderEmpty("Thiếu endpoint ExportSalaryHistory."); return; }
            window.location.href = `${urls.export}?${params.toString()}`;
        });

    // INITIAL LOAD
    loadSalary();

})();
