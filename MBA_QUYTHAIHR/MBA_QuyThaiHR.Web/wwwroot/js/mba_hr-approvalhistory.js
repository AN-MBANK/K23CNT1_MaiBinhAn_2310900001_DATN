// @ts-nocheck

const scriptElement = document.currentScript;
const ENDPOINTS = scriptElement ? scriptElement.dataset : {};

(() => {

            // =====================================
            // API URL
            // =====================================

            const dataUrl = 'scriptElement?.getAttribute("data-endpoint-approvalhistorydata")';
            const exportUrl = 'scriptElement?.getAttribute("data-endpoint-exportapprovalhistory")';

            // =====================================
            // DOM ELEMENTS
            // =====================================

            const searchInput = document.getElementById('hrahpSearch');
            const typeSelect = document.getElementById('hrahpType');
            const statusSelect = document.getElementById('hrahpStatus');
            const monthInput = document.getElementById('hrahpMonth');

            const searchButton = document.getElementById('hrahpSearchButton');
            const exportButton = document.getElementById('hrahpExport');

            const tableBody = document.getElementById('hrahpTableBody');

            const totalElement = document.getElementById('hrahpTotal');
            const approvedElement = document.getElementById('hrahpApproved');
            const rejectedElement = document.getElementById('hrahpRejected');

            const resultCount = document.getElementById('hrahpResultCount');
            const pageInfo = document.getElementById('hrahpPageInfo');

            let isLoading = false;


            // =====================================
            // ESCAPE HTML
            // =====================================

            function escapeHtml(value) {

                return String(value ?? '').replace(/[&<>"']/g, character => ({
                    '&': '&amp;',
                    '<': '&lt;',
                    '>': '&gt;',
                    '"': '&quot;',
                    "'": '&#39;'
                })[character]);

            }


            // =====================================
            // GET FILTERS
            // =====================================

            function getFilters() {

                return {
                    keyword: searchInput.value.trim(),
                    type: typeSelect.value,
                    status: statusSelect.value,
                    month: monthInput.value
                };

            }


            // =====================================
            // BUILD QUERY STRING
            // =====================================

            function buildQueryString(filters) {

                const params = new URLSearchParams();

                Object.entries(filters).forEach(([key, value]) => {

                    if (value) {
                        params.append(key, value);
                    }

                });

                return params.toString();

            }


            // =====================================
            // EMPTY STATE
            // =====================================

            function showEmpty(message, description = '') {

                tableBody.innerHTML = `
                    <tr>
                        <td colspan="8">
                            <div class="hrahp-empty">
                                <i class="bi bi-clipboard-x"></i>
                                <strong>${escapeHtml(message)}</strong>
                                <span>${escapeHtml(description)}</span>
                            </div>
                        </td>
                    </tr>`;

            }


            // =====================================
            // RENDER TABLE
            // =====================================

            function renderRows(rows) {

                if (!Array.isArray(rows) || rows.length === 0) {

                    showEmpty(
                        'Chưa có lịch sử phê duyệt',
                        'Không tìm thấy yêu cầu phù hợp với bộ lọc hiện tại.'
                    );

                    return;
                }

                tableBody.innerHTML = rows.map(item => {

                    const isApproved = item.status === 'approved';

                    const statusLabel = isApproved
                        ? 'Đã phê duyệt'
                        : 'Đã từ chối';

                    const statusClass = isApproved
                        ? 'badge bg-success-subtle text-success border border-success-subtle'
                        : 'badge bg-danger-subtle text-danger border border-danger-subtle';

                    const detail = escapeHtml(
                        item.detail || 'Không có chi tiết'
                    );

                    const note = item.approvalNote
                        ? `<div class="text-muted small mt-1">
                                Ghi chú: ${escapeHtml(item.approvalNote)}
                           </div>`
                        : '';

                    return `
                        <tr>

                            <td>
                                ${escapeHtml(item.employeeName)}
                            </td>

                            <td>
                                ${escapeHtml(item.employeeCode)}
                            </td>

                            <td>
                                ${escapeHtml(item.requestType)}
                            </td>

                            <td>
                                ${escapeHtml(item.submittedAt)}
                            </td>

                            <td>
                                ${escapeHtml(item.processedBy)}
                            </td>

                            <td>
                                ${escapeHtml(item.processedAt)}
                            </td>

                            <td>
                                <span class="${statusClass}">
                                    ${statusLabel}
                                </span>
                            </td>

                            <td style="white-space: normal; min-width: 220px;">
                                <div>${detail}</div>
                                ${note}
                            </td>

                        </tr>
                    `;

                }).join('');

            }


            // =====================================
            // LOAD APPROVAL HISTORY
            // =====================================

            async function loadHistory() {

                if (isLoading) return;

                isLoading = true;

                searchButton.disabled = true;

                searchButton.innerHTML =
                    '<i class="bi bi-arrow-repeat"></i> Đang tải';

                showEmpty(
                    'Đang tải lịch sử phê duyệt...',
                    'Vui lòng chờ trong giây lát.'
                );

                try {

                    const query = buildQueryString(getFilters());

                    const response = await fetch(
                        query ? `${dataUrl}?${query}` : dataUrl,
                        {
                            method: 'GET',
                            headers: {
                                'X-Requested-With': 'XMLHttpRequest'
                            }
                        }
                    );

                    const result = await response.json();

                    if (!response.ok || !result.success) {

                        throw new Error(
                            result.message ||
                            'Không thể tải lịch sử phê duyệt.'
                        );

                    }

                    const rows = result.data || [];

                    // Render table
                    renderRows(rows);

                    // Update statistics
                    totalElement.textContent =
                        result.statistics?.total ?? rows.length;

                    approvedElement.textContent =
                        result.statistics?.approved ??
                        rows.filter(x => x.status === 'approved').length;

                    rejectedElement.textContent =
                        result.statistics?.rejected ??
                        rows.filter(x => x.status === 'rejected').length;

                    // Update footer
                    resultCount.textContent =
                        `Hiển thị ${rows.length} bản ghi`;

                    pageInfo.textContent = rows.length
                        ? `${rows.length} / ${rows.length}`
                        : '0 / 0';

                }
                catch (error) {

                    console.error(
                        'ApprovalHistoryData error:',
                        error
                    );

                    totalElement.textContent = '—';
                    approvedElement.textContent = '—';
                    rejectedElement.textContent = '—';

                    resultCount.textContent =
                        'Không tải được dữ liệu';

                    pageInfo.textContent = '—';

                    showEmpty(
                        'Không thể tải lịch sử phê duyệt',
                        error.message || 'Vui lòng thử lại.'
                    );

                }
                finally {

                    isLoading = false;

                    searchButton.disabled = false;

                    searchButton.innerHTML =
                        '<i class="bi bi-search"></i> Tra cứu';

                }

            }


            // =====================================
            // EXPORT EXCEL
            // =====================================

            function exportHistory() {

                const query = buildQueryString(getFilters());

                window.location.href =
                    query
                        ? `${exportUrl}?${query}`
                        : exportUrl;

            }


            // =====================================
            // EVENT LISTENERS
            // =====================================

            searchButton.addEventListener(
                'click',
                loadHistory
            );

            searchInput.addEventListener('keydown', event => {

                if (event.key === 'Enter') {
                    loadHistory();
                }

            });

            exportButton.addEventListener(
                'click',
                exportHistory
            );


            // =====================================
            // INITIAL LOAD
            // =====================================

            loadHistory();

        })();
