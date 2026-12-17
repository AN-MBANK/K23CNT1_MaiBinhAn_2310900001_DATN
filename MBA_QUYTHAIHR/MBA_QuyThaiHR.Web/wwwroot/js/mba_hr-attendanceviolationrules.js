// @ts-nocheck

(() => {
    const api = {
        list: '/MBA_HR/AttendanceViolationRulesData',
        create: '/MBA_HR/CreateAttendanceViolationRule',
        update: '/MBA_HR/UpdateAttendanceViolationRule',
        toggle: '/MBA_HR/ToggleAttendanceViolationRule/'
    };

    const $ = id => document.getElementById(id);

    let rules = [];

    const token = document.querySelector(
        '#antiforgeryForm input[name="__RequestVerificationToken"]'
    )?.value;

    function escapeHtml(value) {
        return String(value ?? '').replace(/[&<>"']/g, char => ({
            '&': '&amp;',
            '<': '&lt;',
            '>': '&gt;',
            '"': '&quot;',
            "'": '&#39;'
        })[char]);
    }

    function typeName(type) {
        const names = {
            Late: 'Đi muộn',
            EarlyLeave: 'Về sớm',
            MissingCheckOut: 'Thiếu check-out'
        };
        return names[type] || type;
    }

    function formatMinutes(min, max) {
        if (max === null || max === undefined)
            return `Từ ${min} phút trở lên`;

        return `${min} – ${max} phút`;
    }

    function formatDate(value) {
        if (!value) return 'Không giới hạn';
        return new Date(value).toLocaleDateString('vi-VN');
    }

    async function request(url, options = {}) {
        const response = await fetch(url, {
            ...options,
            headers: {
                ...(options.headers || {}),
                ...(options.method === 'POST'
                    ? { 'RequestVerificationToken': token }
                    : {})
            }
        });

        const result = await response.json().catch(() => null);

        if (!response.ok || result?.success === false) {
            throw new Error(result?.message || 'Có lỗi xảy ra.');
        }

        return result;
    }

    function renderStatistics() {
        $('hvarTotal').textContent = rules.length;
        $('hvarLate').textContent =
            rules.filter(r => r.violationType === 'Late').length;
        $('hvarEarly').textContent =
            rules.filter(r => r.violationType === 'EarlyLeave').length;
        $('hvarMissing').textContent =
            rules.filter(r => r.violationType === 'MissingCheckOut').length;
    }

    function renderTable() {
        const body = $('hvarTableBody');

        if (!rules.length) {
            body.innerHTML = `
                <tr>
                    <td colspan="8" class="hvar-empty">
                        <i class="bi bi-clipboard-x"></i>
                        <strong>Chưa có quy tắc nào</strong>
                        <span>Hãy thêm quy tắc chấm công đầu tiên.</span>
                    </td>
                </tr>`;
        } else {
            body.innerHTML = rules.map(rule => `
                <tr>
                    <td><strong>${escapeHtml(rule.code)}</strong></td>
                    <td>${escapeHtml(rule.name)}</td>
                    <td>${escapeHtml(typeName(rule.violationType))}</td>
                    <td>${escapeHtml(formatMinutes(rule.minMinutes, rule.maxMinutes))}</td>
                    <td>${Number(rule.assessmentPercent).toFixed(2)}%</td>
                    <td>
                        ${formatDate(rule.effectiveFrom)}
                        <br>
                        <small>Đến: ${formatDate(rule.effectiveTo)}</small>
                    </td>
                    <td>
                        <span class="hvar-status ${rule.isActive ? 'active' : 'inactive'}">
                            ${rule.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}
                        </span>
                    </td>
                    <td>
                        <div class="hvar-actions">
                            <button type="button" data-edit="${rule.id}"
                                    title="Chỉnh sửa">
                                <i class="bi bi-pencil-square"></i>
                            </button>
                            <button type="button" data-toggle="${rule.id}"
                                    title="Bật / tắt">
                                <i class="bi bi-power"></i>
                            </button>
                        </div>
                    </td>
                </tr>
            `).join('');
        }

        $('hvarRecordCount').textContent = `${rules.length} quy tắc`;
        $('hvarFooterCount').textContent =
            `Hiển thị ${rules.length} quy tắc`;
    }

    async function loadRules() {
        $('hvarTableBody').innerHTML = `
            <tr><td colspan="8" class="hvar-loading">Đang tải dữ liệu...</td></tr>`;

        try {
            const params = new URLSearchParams();

            if ($('hvarTypeFilter').value)
                params.set('violationType', $('hvarTypeFilter').value);

            if ($('hvarStatusFilter').value)
                params.set('status', $('hvarStatusFilter').value);

            const result = await request(
                `${api.list}?${params.toString()}`
            );

            rules = result.data || [];

            renderStatistics();
            renderTable();
        } catch (error) {
            $('hvarTableBody').innerHTML = `
                <tr>
                    <td colspan="8" class="hvar-error">
                        ${escapeHtml(error.message)}
                    </td>
                </tr>`;
        }
    }

    function openModal(rule = null) {
        $('hvarRuleId').value = rule?.id ?? 0;
        $('hvarModalTitle').textContent =
            rule ? 'Cập nhật quy tắc' : 'Thêm quy tắc vi phạm';

        $('hvarRuleCode').value = rule?.code ?? '';
        $('hvarRuleName').value = rule?.name ?? '';
        $('hvarViolationType').value = rule?.violationType ?? 'Late';
        $('hvarMinMinutes').value = rule?.minMinutes ?? 1;
        $('hvarMaxMinutes').value = rule?.maxMinutes ?? '';
        $('hvarAssessmentPercent').value =
            rule?.assessmentPercent ?? 0;

        $('hvarEffectiveFrom').value =
            rule?.effectiveFrom?.substring(0, 10) ??
            new Date().toISOString().substring(0, 10);

        $('hvarEffectiveTo').value =
            rule?.effectiveTo?.substring(0, 10) ?? '';

        $('hvarDescription').value = rule?.description ?? '';
        $('hvarIsActive').checked = rule?.isActive ?? true;

        $('hvarModal').classList.add('show');
    }

    function closeModal() {
        $('hvarModal').classList.remove('show');
    }

    async function saveRule() {
        const id = Number($('hvarRuleId').value);

        const min = Number($('hvarMinMinutes').value);
        const maxValue = $('hvarMaxMinutes').value;

        const data = {
            ruleId: id,
            ruleCode: $('hvarRuleCode').value.trim(),
            ruleName: $('hvarRuleName').value.trim(),
            violationType: $('hvarViolationType').value,
            minMinutes: min,
            maxMinutes: maxValue === '' ? null : Number(maxValue),
            assessmentPercent: Number($('hvarAssessmentPercent').value),
            effectiveFrom: $('hvarEffectiveFrom').value,
            effectiveTo: $('hvarEffectiveTo').value || null,
            description: $('hvarDescription').value.trim(),
            isActive: $('hvarIsActive').checked
        };

        if (!data.ruleCode || !data.ruleName || !data.effectiveFrom) {
            alert('Vui lòng nhập đầy đủ thông tin bắt buộc.');
            return;
        }

        if (!Number.isInteger(min) || min < 0) {
            alert('Số phút bắt đầu không hợp lệ.');
            return;
        }

        if (data.maxMinutes !== null &&
            (!Number.isInteger(data.maxMinutes) ||
             data.maxMinutes < min)) {
            alert('Số phút kết thúc không hợp lệ.');
            return;
        }

        if (data.assessmentPercent < 0 ||
            data.assessmentPercent > 100) {
            alert('Mức đánh giá phải từ 0 đến 100%.');
            return;
        }

        if (data.effectiveTo &&
            data.effectiveTo < data.effectiveFrom) {
            alert('Ngày kết thúc không được trước ngày bắt đầu.');
            return;
        }

        const button = $('hvarSaveBtn');
        button.disabled = true;

        try {
            const result = await request(
                id ? api.update : api.create,
                {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(data)
                }
            );

            alert(result.message);
            closeModal();
            await loadRules();
        } catch (error) {
            alert(error.message);
        } finally {
            button.disabled = false;
        }
    }

    async function toggleRule(id) {
        if (!confirm('Bạn có chắc muốn thay đổi trạng thái quy tắc này?'))
            return;

        try {
            const result = await request(api.toggle + id, {
                method: 'POST'
            });

            alert(result.message);
            await loadRules();
        } catch (error) {
            alert(error.message);
        }
    }

    $('hvarAddBtn').addEventListener('click', () => openModal());
    $('hvarCloseBtn').addEventListener('click', closeModal);
    $('hvarCancelBtn').addEventListener('click', closeModal);
    $('hvarSaveBtn').addEventListener('click', saveRule);

    $('hvarTypeFilter').addEventListener('change', loadRules);
    $('hvarStatusFilter').addEventListener('change', loadRules);

    $('hvarModal').addEventListener('click', event => {
        if (event.target === $('hvarModal'))
            closeModal();
    });

    $('hvarTableBody').addEventListener('click', event => {
        const editButton = event.target.closest('[data-edit]');
        const toggleButton = event.target.closest('[data-toggle]');

        if (editButton) {
            const id = Number(editButton.dataset.edit);
            const rule = rules.find(r => r.id === id);
            if (rule) openModal(rule);
        }

        if (toggleButton) {
            toggleRule(Number(toggleButton.dataset.toggle));
        }
    });

    window.loadRules = loadRules;

    loadRules();
})();
