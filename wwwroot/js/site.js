// NexusHub - site.js
// Genel yardımcı fonksiyonlar

// Tab switching
function showTab(name) {
    const parent = document.querySelector('.tabs');
    if (!parent) return;
    const tabs = parent.querySelectorAll('.tab');
    const panels = document.querySelectorAll('[id^="tab-"]');

    panels.forEach(p => p.style.display = 'none');
    const target = document.getElementById('tab-' + name);
    if (target) target.style.display = 'block';

    tabs.forEach(t => t.classList.remove('active'));
    tabs.forEach((t, i) => {
        if (t.getAttribute('onclick')?.includes(`'${name}'`)) {
            t.classList.add('active');
        }
    });
}

// Auto-refresh sayfayı yeniler
let autoRefreshTimer = null;
function toggleAutoRefresh(intervalMs = 30000) {
    if (autoRefreshTimer) {
        clearInterval(autoRefreshTimer);
        autoRefreshTimer = null;
        return false;
    } else {
        autoRefreshTimer = setInterval(() => location.reload(), intervalMs);
        return true;
    }
}

// Sayfa yüklenince aktif nav-item vurgula
document.addEventListener('DOMContentLoaded', () => {
    const path = window.location.pathname.toLowerCase();
    document.querySelectorAll('.nav-item').forEach(item => {
        const href = item.getAttribute('href')?.toLowerCase();
        if (href && href !== '/' && path.startsWith(href)) {
            item.classList.add('active');
        } else if (href === '/' && path === '/') {
            item.classList.add('active');
        }
    });
});
