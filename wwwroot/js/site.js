// =================================================================
// HMS — Client-side helpers
// =================================================================

// ----- Theme toggle -----
(function () {
    const saved = localStorage.getItem('hms-theme') || 'light';
    document.documentElement.setAttribute('data-theme', saved);

    document.addEventListener('DOMContentLoaded', () => {
        const btn = document.getElementById('themeToggle');
        if (!btn) return;
        updateThemeIcon();
        btn.addEventListener('click', () => {
            const cur = document.documentElement.getAttribute('data-theme') || 'light';
            const next = cur === 'light' ? 'dark' : 'light';
            document.documentElement.setAttribute('data-theme', next);
            localStorage.setItem('hms-theme', next);
            updateThemeIcon();
            if (window.refreshDashboardCharts) window.refreshDashboardCharts();
        });
    });

    function updateThemeIcon() {
        const btn = document.getElementById('themeToggle');
        if (!btn) return;
        const cur = document.documentElement.getAttribute('data-theme') || 'light';
        btn.innerHTML = cur === 'dark'
            ? '<i class="fa-solid fa-sun"></i>'
            : '<i class="fa-solid fa-moon"></i>';
    }
})();

// ----- Notification dropdown with mark-as-read -----
document.addEventListener('DOMContentLoaded', () => {
    const btn = document.getElementById('notifBtn');
    const dd  = document.getElementById('notifDropdown');
    if (!btn || !dd) return;

    btn.addEventListener('click', (e) => {
        e.stopPropagation();
        const willOpen = !dd.classList.contains('open');
        dd.classList.toggle('open');
        if (willOpen) {
            loadNotifications();
            // Auto-mark all as read after 1.5 seconds of opening (gives user time to see them)
            setTimeout(() => {
                if (dd.classList.contains('open')) {
                    markAllAsRead();
                }
            }, 1500);
        }
    });
    document.addEventListener('click', () => dd.classList.remove('open'));
    dd.addEventListener('click', (e) => e.stopPropagation());

    loadNotificationCount();

    // Manual "Mark all as read" button (added in dropdown header)
    document.addEventListener('click', (e) => {
        if (e.target.closest('.notif-mark-all')) {
            e.preventDefault(); e.stopPropagation();
            markAllAsRead();
        }
    });
});

async function loadNotificationCount() {
    try {
        const res = await fetch('/Dashboard/NotificationCount');
        if (!res.ok) return;
        const data = await res.json();
        updateBadge(data.count);
    } catch { /* silent */ }
}

function updateBadge(count) {
    const badge = document.getElementById('notifBadge');
    if (!badge) return;
    if (count > 0) {
        badge.textContent = count > 99 ? '99+' : count;
        badge.style.display = 'flex';
    } else {
        badge.style.display = 'none';
    }
}

async function loadNotifications() {
    const list = document.getElementById('notifList');
    if (!list) return;
    list.innerHTML = '<div class="notif-item"><div class="notif-body"><div class="notif-text">Loading…</div></div></div>';
    try {
        const res = await fetch('/Dashboard/Notifications');
        const data = await res.json();
        if (!data.items || data.items.length === 0) {
            list.innerHTML = '<div class="notif-item"><div class="notif-body"><div class="notif-text text-muted">All caught up — no new alerts.</div></div></div>';
            return;
        }
        list.innerHTML = data.items.map(n => `
            <div class="notif-item ${n.severity || ''}">
                <div class="notif-icon"><i class="fa-solid ${n.icon || 'fa-bell'}"></i></div>
                <div class="notif-body">
                    <div class="notif-title">${escapeHtml(n.title)}</div>
                    <div class="notif-text">${escapeHtml(n.text)}</div>
                </div>
            </div>
        `).join('');
    } catch (err) {
        list.innerHTML = '<div class="notif-item"><div class="notif-body"><div class="notif-text text-danger">Failed to load.</div></div></div>';
    }
}

async function markAllAsRead() {
    try {
        const tokenEl = document.querySelector('input[name="__RequestVerificationToken"]');
        const token = tokenEl ? tokenEl.value : '';
        const res = await fetch('/Dashboard/MarkAllRead', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded',
                'RequestVerificationToken': token
            },
            body: '__RequestVerificationToken=' + encodeURIComponent(token)
        });
        if (res.ok) {
            updateBadge(0);
        }
    } catch { /* silent */ }
}

function escapeHtml(s) {
    if (s == null) return '';
    return String(s)
        .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
}

// ----- Toast notifications -----
function toast(icon, title) {
    if (typeof Swal === 'undefined') { alert(title); return; }
    Swal.fire({
        toast: true, position: 'top-end',
        icon, title, showConfirmButton: false,
        timer: 3500, timerProgressBar: true,
        background: getComputedStyle(document.documentElement).getPropertyValue('--surface').trim(),
        color: getComputedStyle(document.documentElement).getPropertyValue('--text-primary').trim()
    });
}
function toastSuccess(msg) { toast('success', msg); }
function toastError  (msg) { toast('error',   msg); }
function toastInfo   (msg) { toast('info',    msg); }
function toastWarn   (msg) { toast('warning', msg); }

document.addEventListener('DOMContentLoaded', () => {
    const success = document.getElementById('tempSuccess')?.value;
    const error   = document.getElementById('tempError')?.value;
    const info    = document.getElementById('tempInfo')?.value;
    if (success) toastSuccess(success);
    if (error)   toastError(error);
    if (info)    toastInfo(info);
});

// ----- Confirm delete helper -----
async function confirmDelete(message) {
    if (typeof Swal === 'undefined') return confirm(message || 'Delete this item?');
    const r = await Swal.fire({
        title: 'Are you sure?',
        text: message || 'This action cannot be undone.',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonText: 'Delete',
        confirmButtonColor: '#D32F2F',
        cancelButtonColor: '#6B7280',
        background: getComputedStyle(document.documentElement).getPropertyValue('--surface').trim(),
        color: getComputedStyle(document.documentElement).getPropertyValue('--text-primary').trim()
    });
    return r.isConfirmed;
}

document.addEventListener('submit', async (e) => {
    const f = e.target;
    if (!f.matches('form[data-confirm]')) return;
    e.preventDefault();
    const ok = await confirmDelete(f.getAttribute('data-confirm'));
    if (ok) f.submit();
});

// ----- Real-time table search -----
document.addEventListener('input', (e) => {
    if (!e.target.matches('.table-search')) return;
    const q = e.target.value.toLowerCase();
    const target = e.target.getAttribute('data-target');
    const tbody = document.querySelector(target + ' tbody');
    if (!tbody) return;
    Array.from(tbody.rows).forEach(row => {
        row.style.display = row.textContent.toLowerCase().includes(q) ? '' : 'none';
    });
});

// ----- Modal helpers -----
function openModal(id) {
    const m = document.getElementById(id);
    if (m) m.classList.add('open');
}
function closeModal(id) {
    const m = document.getElementById(id);
    if (m) m.classList.remove('open');
}
document.addEventListener('click', (e) => {
    if (e.target.matches('.modal-backdrop')) e.target.classList.remove('open');
});
