// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Sidebar Toggle Functionality
document.addEventListener('DOMContentLoaded', function() {
    const sidebarToggle = document.getElementById('sidebarToggle');
    const sidebar = document.getElementById('sidebar');
    const sidebarOverlay = document.getElementById('sidebarOverlay');
    const body = document.body;

    const isMobileView = () => window.matchMedia('(max-width: 768px)').matches;

    const setBodyCollapsedState = (isCollapsed) => {
        if (isCollapsed) {
            body.classList.add('sidebar-collapsed');
        } else {
            body.classList.remove('sidebar-collapsed');
        }
    };

    const restoreSidebarState = () => {
        if (!sidebar) {
            return;
        }
        const sidebarCollapsed = localStorage.getItem('sidebarCollapsed') === 'true';
        if (!isMobileView()) {
            if (sidebarCollapsed) {
                sidebar.classList.add('collapsed');
            } else {
                sidebar.classList.remove('collapsed');
            }
            setBodyCollapsedState(sidebarCollapsed);
            sidebar.classList.remove('show');
            sidebarOverlay?.classList.remove('show');
        } else {
            sidebar.classList.remove('collapsed');
            setBodyCollapsedState(false);
        }
    };

    const closeMobileSidebar = () => {
        if (isMobileView() && sidebar) {
            sidebar.classList.remove('show');
            sidebarOverlay?.classList.remove('show');
        }
    };
    
    if (sidebarToggle && sidebar) {
        sidebarToggle.addEventListener('click', function(e) {
            e.preventDefault();
            e.stopPropagation();

            if (isMobileView()) {
                sidebar.classList.toggle('show');
                sidebarOverlay?.classList.toggle('show', sidebar.classList.contains('show'));
            } else {
                sidebar.classList.toggle('collapsed');
                const isCollapsed = sidebar.classList.contains('collapsed');
                localStorage.setItem('sidebarCollapsed', isCollapsed ? 'true' : 'false');
                setBodyCollapsedState(isCollapsed);
            }
        });
    }
    
    if (sidebarOverlay) {
        sidebarOverlay.addEventListener('click', closeMobileSidebar);
    }

    document.addEventListener('click', function(e) {
        if (isMobileView() && sidebar && sidebar.classList.contains('show')) {
            const target = e.target;
            if (!sidebar.contains(target) && target !== sidebarToggle) {
                closeMobileSidebar();
            }
        }
    });

    restoreSidebarState();

    window.addEventListener('resize', function() {
        restoreSidebarState();
        if (!isMobileView()) {
            closeMobileSidebar();
        }
    });
    
    // Highlight active menu item
    const currentPath = window.location.pathname;
    const sidebarLinks = document.querySelectorAll('.sidebar-link');
    
    sidebarLinks.forEach(link => {
        if (link.getAttribute('href') === currentPath) {
            link.classList.add('active');
        }
    });
});
