// @ts-nocheck

(() => {
    const $ = id => document.getElementById(id);
    const requests = [
        { id: 1, name: 'Nguyễn Minh Anh', code: 'NV001', type: 'leave', content: 'Xin nghỉ phép năm 02 ngày (20/11 – 21/11/2026)', date: '2026-11-17', note: 'Giải quyết việc cá nhân.', status: 'pending' },
        { id: 2, name: 'Trần Quốc Bảo', code: 'NV014', type: 'attendance', content: 'Điều chỉnh giờ vào từ 08:35 thành 08:00 ngày 16/11/2026', date: '2026-11-17', note: 'Máy chấm công không ghi nhận lượt vào.', status: 'pending' },
        { id: 3, name: 'Lê Thu Hà', code: 'NV008', type: 'leave', content: 'Xin nghỉ phép 01 ngày (15/11/2026)', date: '2026-11-14', note: 'Đã bàn giao công việc cho đồng nghiệp.', status: 'approved' }
    ];
    let activeTab = 'all';
    let selectedId = null;
    const typeText = type => type === 'leave' ? 'Nghỉ phép' : 'Điều chỉnh chấm công';
    const statusText = status => ({ pending: 'Chờ phê duyệt', approved: 'Đã phê duyệt', rejected: 'Đã từ chối' })[status] || status;
    const dateText = value => value ? new Date(value + 'T00:00:00').toLocaleDateString('vi-VN') : '—';

    function updateStats() {
        $('hrapPendingCount').textContent = requests.filter(x => x.status === 'pending').length;
        $('hrapApprovedCount').textContent = requests.filter(x => x.status === 'approved').length;
        $('hrapRejectedCount').textContent = requests.filter(x => x.status === 'rejected').length;
        $('hrapTotalCount').textContent = requests.length;
    }
    function filtered() {
        const q = $('hrapSearch').value.trim().toLowerCase();
        const type = $('hrapType').value || activeTab;
        const status = $('hrapStatus').value;
        const date = $('hrapDate').value;
        return requests.filter(x => (type === 'all' || !type || x.type === type) && (!status || x.status === status) && (!date || x.date === date) && (!q || (x.name + ' ' + x.code + ' ' + x.content).toLowerCase().includes(q)));
    }
    function render() {
        const rows = filtered();
        $('hrapTableBody').innerHTML = rows.length ? rows.map(x => `
            <tr>
                <td><div class="hrap-employee-cell"><span class="hrap-avatar">${x.name.split(' ').slice(-1)[0].charAt(0)}</span><strong>${x.name}</strong></div></td>
                <td>${x.code}</td><td><span class="hrap-type-pill ${x.type}">${typeText(x.type)}</span></td>
                <td class="hrap-content-cell">${x.content}</td><td>${dateText(x.date)}</td>
                <td><span class="hrap-status-pill ${x.status}">${statusText(x.status)}</span></td>
                <td><div class="hrap-row-actions"><button type="button" class="hrap-view-btn" data-view="${x.id}">Chi tiết</button>${x.status === 'pending' ? `<button type="button" class="hrap-quick-approve" data-approve="${x.id}" title="Phê duyệt"><i class="bi bi-check-lg"></i></button>` : ''}</div></td>
            </tr>`).join('') : `<tr><td colspan="7"><div class="hrap-empty"><div class="hrap-empty-icon"><i class="bi bi-inbox"></i></div><strong>Không có yêu cầu phù hợp</strong><span>Thử thay đổi bộ lọc hoặc từ khóa tìm kiếm.</span></div></td></tr>`;
        $('hrapResultCount').textContent = `${rows.length} / ${requests.length} yêu cầu`;
        $('hrapPageCount').textContent = rows.length ? '1 / 1' : '0 / 0';
        updateStats();
    }
    function openModal(id) {
        const item = requests.find(x => x.id === id); if (!item) return;
        selectedId = id;
        $('hrapDetailName').textContent = item.name; $('hrapDetailCode').textContent = item.code;
        $('hrapDetailType').textContent = typeText(item.type); $('hrapDetailDate').textContent = dateText(item.date);
        $('hrapDetailContent').textContent = item.content; $('hrapDetailNote').textContent = item.note || 'Không có ghi chú';
        $('hrapDetailStatus').textContent = statusText(item.status);
        $('hrapDecisionActions').style.display = item.status === 'pending' ? 'flex' : 'none';
        $('hrapDecisionWrap').style.display = item.status === 'pending' ? 'block' : 'none';
        $('hrapDecisionNote').value = ''; $('hrapValidation').textContent = '';
        $('hrapModal').classList.add('show'); $('hrapModal').setAttribute('aria-hidden', 'false');
        document.body.classList.add('hrap-modal-open'); $('hrapModalClose').focus();
    }
    function closeModal() { $('hrapModal').classList.remove('show'); $('hrapModal').setAttribute('aria-hidden', 'true'); document.body.classList.remove('hrap-modal-open'); selectedId = null; }
    function decide(status) {
        const item = requests.find(x => x.id === selectedId); if (!item || item.status !== 'pending') return;
        const note = $('hrapDecisionNote').value.trim();
        if (status === 'rejected' && !note) { $('hrapValidation').textContent = 'Vui lòng nhập lý do từ chối.'; $('hrapDecisionNote').focus(); return; }
        item.status = status; item.processNote = note; closeModal(); render();
    }
    $('hrapTableBody').addEventListener('click', e => {
        const view = e.target.closest('[data-view]'); const approve = e.target.closest('[data-approve]');
        if (view) openModal(Number(view.dataset.view));
        if (approve) { selectedId = Number(approve.dataset.approve); openModal(selectedId); decide('approved'); }
    });
    document.querySelectorAll('.hrap-tab').forEach(btn => btn.addEventListener('click', () => {
        activeTab = btn.dataset.tab; $('hrapType').value = activeTab === 'all' ? '' : activeTab;
        document.querySelectorAll('.hrap-tab').forEach(x => x.classList.toggle('active', x === btn)); render();
    }));
    ['hrapSearch','hrapType','hrapStatus','hrapDate'].forEach(id => $(id).addEventListener(id === 'hrapSearch' ? 'input' : 'change', render));
    $('hrapApprove').addEventListener('click', () => decide('approved'));
    $('hrapReject').addEventListener('click', () => decide('rejected'));
    ['hrapModalClose','hrapCancel'].forEach(id => $(id).addEventListener('click', closeModal));
    $('hrapModal').addEventListener('click', e => { if (e.target === $('hrapModal')) closeModal(); });
    document.addEventListener('keydown', e => { if (e.key === 'Escape' && $('hrapModal').classList.contains('show')) closeModal(); });
    $('hrapExport').addEventListener('click', () => {
        const rows = filtered(); const csv = [['Nhân viên','Mã nhân viên','Loại yêu cầu','Nội dung','Ngày gửi','Trạng thái'], ...rows.map(x => [x.name,x.code,typeText(x.type),x.content,dateText(x.date),statusText(x.status)])];
        const content = '\ufeff' + rows.map(r => r.map(v => `"${String(v).replace(/"/g,'""')}"`).join(',')).join('\n');
        const blob = new Blob([content], { type: 'text/csv;charset=utf-8;' }); const url = URL.createObjectURL(blob); const a = document.createElement('a'); a.href = url; a.download = 'danh-sach-phe-duyet.csv'; a.click(); URL.revokeObjectURL(url);
    });
    render();
})();
