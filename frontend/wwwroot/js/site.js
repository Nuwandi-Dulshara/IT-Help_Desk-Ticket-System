(function () {
    'use strict';

    const STORAGE_KEY = 'ithelpdesk_sidebar_collapsed';

    function initSidebar() {
        const body = document.body;
        const toggleBtn = document.getElementById('sidebarToggleBtn');
        const backdrop = document.getElementById('sidebarBackdrop');

        if (!toggleBtn) return;

        // Restore persisted desktop sidebar state
        if (window.innerWidth >= 992 && localStorage.getItem(STORAGE_KEY) === 'true') {
            body.classList.add('sidebar-collapsed');
        }

        toggleBtn.addEventListener('click', function () {
            if (window.innerWidth < 992) {
                body.classList.toggle('sidebar-mobile-open');
            } else {
                body.classList.toggle('sidebar-collapsed');
                localStorage.setItem(STORAGE_KEY, body.classList.contains('sidebar-collapsed') ? 'true' : 'false');
            }
        });

        if (backdrop) {
            backdrop.addEventListener('click', function () {
                body.classList.remove('sidebar-mobile-open');
            });
        }
    }

    function initSweetAlertConfirmations() {
        document.querySelectorAll('form[data-confirm-title]').forEach(function (form) {
            form.addEventListener('submit', function (e) {
                if (form.dataset.confirmed === 'true') {
                    return;
                }
                e.preventDefault();

                const title = form.getAttribute('data-confirm-title') || 'Are you sure?';
                const text = form.getAttribute('data-confirm-text') || 'Please confirm that you want to proceed.';
                const confirmButtonText = form.getAttribute('data-confirm-btn') || 'Confirm';
                const icon = form.getAttribute('data-confirm-icon') || 'warning';
                const isDanger = form.getAttribute('data-confirm-danger') === 'true';

                if (typeof Swal !== 'undefined') {
                    Swal.fire({
                        title: title,
                        text: text,
                        icon: icon,
                        showCancelButton: true,
                        confirmButtonColor: isDanger ? '#DC2626' : '#2563EB',
                        cancelButtonColor: '#64748B',
                        confirmButtonText: confirmButtonText,
                        cancelButtonText: 'Cancel',
                        reverseButtons: true
                    }).then(function (result) {
                        if (result.isConfirmed) {
                            form.dataset.confirmed = 'true';
                            form.submit();
                        }
                    });
                } else if (window.confirm(text)) {
                    form.dataset.confirmed = 'true';
                    form.submit();
                }
            });
        });
    }

    function initFormLoadingStates() {
        document.querySelectorAll('form[data-loading-btn]').forEach(function (form) {
            form.addEventListener('submit', function () {
                // Only show loading state if client-side validation passes
                if (typeof $ !== 'undefined' && typeof $(form).valid === 'function' && !$(form).valid()) {
                    return;
                }

                const submitBtn = form.querySelector('button[type="submit"]');
                if (submitBtn && !submitBtn.disabled) {
                    const loadingText = form.getAttribute('data-loading-btn') || 'Processing...';
                    submitBtn.disabled = true;
                    submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>' + loadingText;
                }
            });
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        initSidebar();
        initSweetAlertConfirmations();
        initFormLoadingStates();
    });
})();

