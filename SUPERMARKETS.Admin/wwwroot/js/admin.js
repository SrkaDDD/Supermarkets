/* =============================================
   SUPERMARKETS.Admin — Admin JS
   ============================================= */

(function () {
    'use strict';

    // ── Sidebar toggle (desktop: collapse/expand, mobile: drawer) ──────────
    const sidebar = document.getElementById('adminSidebar');
    const overlay = document.getElementById('sidebarOverlay');
    const toggleBtn = document.getElementById('sidebarToggleBtn');
    const closeBtn = document.getElementById('sidebarCloseBtn');
    const mobileMenuBtn = document.getElementById('mobileMenuBtn');
    const main = document.getElementById('adminMain');

    const SIDEBAR_KEY = 'admin_sidebar_collapsed';

    function isMobile() {
        return window.innerWidth < 992;
    }

    function openMobileSidebar() {
        sidebar?.classList.add('open');
        overlay?.classList.add('active');
        document.body.style.overflow = 'hidden';
    }

    function closeMobileSidebar() {
        sidebar?.classList.remove('open');
        overlay?.classList.remove('active');
        document.body.style.overflow = '';
    }

    function toggleDesktopSidebar() {
        const collapsed = sidebar?.classList.toggle('desktop-collapsed');
        if (collapsed) {
            main && (main.style.marginLeft = '0');
            sidebar && (sidebar.style.transform = 'translateX(-100%)');
            localStorage.setItem(SIDEBAR_KEY, '1');
        } else {
            main && (main.style.marginLeft = '');
            sidebar && (sidebar.style.transform = '');
            localStorage.removeItem(SIDEBAR_KEY);
        }
    }

    // Restore desktop sidebar state
    if (!isMobile() && localStorage.getItem(SIDEBAR_KEY) === '1') {
        sidebar?.classList.add('desktop-collapsed');
        sidebar && (sidebar.style.transform = 'translateX(-100%)');
        main && (main.style.marginLeft = '0');
    }

    toggleBtn?.addEventListener('click', () => {
        if (isMobile()) {
            openMobileSidebar();
        } else {
            toggleDesktopSidebar();
        }
    });

    closeBtn?.addEventListener('click', closeMobileSidebar);
    overlay?.addEventListener('click', closeMobileSidebar);
    mobileMenuBtn?.addEventListener('click', openMobileSidebar);

    // Close on resize to desktop
    window.addEventListener('resize', () => {
        if (!isMobile()) {
            closeMobileSidebar();
            // Restore if not collapsed
            if (!sidebar?.classList.contains('desktop-collapsed')) {
                sidebar && (sidebar.style.transform = '');
                main && (main.style.marginLeft = '');
            }
        }
    });

    // ── Toast notifications ────────────────────────────────────────────────
    window.adminToast = function (message, type = 'default', duration = 3000) {
        let container = document.querySelector('.admin-toast-container');
        if (!container) {
            container = document.createElement('div');
            container.className = 'admin-toast-container';
            document.body.appendChild(container);
        }

        const toast = document.createElement('div');
        toast.className = 'admin-toast' + (type !== 'default' ? ' ' + type : '');
        toast.textContent = message;
        container.appendChild(toast);

        requestAnimationFrame(() => {
            requestAnimationFrame(() => { toast.classList.add('show'); });
        });

        setTimeout(() => {
            toast.classList.remove('show');
            setTimeout(() => toast.remove(), 300);
        }, duration);
    };

    // Auto-show TempData toasts from hidden elements
    document.querySelectorAll('[data-toast]').forEach(el => {
        const msg = el.getAttribute('data-toast');
        const type = el.getAttribute('data-toast-type') || 'default';
        if (msg) adminToast(msg, type);
    });

    // ── Confirmation dialog ────────────────────────────────────────────────
    window.adminConfirm = function (message, onYes, onNo) {
        const overlay = document.createElement('div');
        overlay.className = 'dialog-overlay';

        const dialog = document.createElement('div');
        dialog.className = 'confirmation-dialog';
        dialog.innerHTML = `
            <p>${message}</p>
            <div class="confirmation-buttons">
                <button class="confirm-no">Ne</button>
                <button class="confirm-yes">Da</button>
            </div>
        `;

        document.body.appendChild(overlay);
        document.body.appendChild(dialog);

        const cleanup = () => {
            overlay.remove();
            dialog.remove();
        };

        dialog.querySelector('.confirm-yes').addEventListener('click', () => {
            cleanup();
            onYes && onYes();
        });
        dialog.querySelector('.confirm-no').addEventListener('click', () => {
            cleanup();
            onNo && onNo();
        });
        overlay.addEventListener('click', () => {
            cleanup();
            onNo && onNo();
        });
    };

    // ── DataTables default init ────────────────────────────────────────────
    // Auto-init tables with class .admin-datatable
    document.addEventListener('DOMContentLoaded', function () {
        if (typeof $.fn !== 'undefined' && typeof $.fn.DataTable !== 'undefined') {
            $('.admin-datatable').DataTable({
                language: {
                    url: '//cdn.datatables.net/plug-ins/1.13.6/i18n/sr.json',
                    search: 'Pretraga:',
                    lengthMenu: 'Prikaži _MENU_ reda',
                    info: 'Prikazano _START_ do _END_ od _TOTAL_ zapisa',
                    infoEmpty: 'Nema zapisa',
                    paginate: { previous: 'Prethodna', next: 'Sljedeca' }
                },
                pageLength: 25,
                responsive: true
            });
        }
    });

    // ── Image hover zoom ───────────────────────────────────────────────────
    // Handled via CSS .hover-enlarge

    // ── Mobile table enhancement ───────────────────────────────────────────
    // Add touch-friendly styles for tables on small screens
    if (isMobile()) {
        document.querySelectorAll('.table-auto-responsive').forEach(table => {
            const wrapper = table.closest('.table-responsive') || table.parentElement;
            wrapper.style.overflowX = 'auto';
            wrapper.style.webkitOverflowScrolling = 'touch';
        });
    }

    // ── Active bottom nav on scroll / navigation ───────────────────────────
    const currentPath = window.location.pathname.toLowerCase();
    document.querySelectorAll('.bottom-nav-item[href]').forEach(item => {
        const href = item.getAttribute('href')?.toLowerCase();
        if (href && currentPath.startsWith(href) && href !== '/') {
            item.classList.add('active');
        }
    });

})();
