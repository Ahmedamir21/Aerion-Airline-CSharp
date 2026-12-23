// Small UI helpers
// Validate required fields and matching route selects on form submit.
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('.auth-form, .search-form').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            var ok = true;
            // Check every required input and mark empty ones with an error border.
            form.querySelectorAll('[required]').forEach(function (input) {
                // Flag empty values and clear the error border once filled.
                if (!input.value.trim()) {
                    ok = false;
                    input.style.borderColor = 'var(--bad-fg)';
                } else {
                    input.style.borderColor = '';
                }
            });
            // Block submission when a required field is still empty.
            if (!ok) e.preventDefault();
        });
    });

    // Find the origin and destination selects used by flight searches.
    var origin = document.querySelector('select[name="origin"]');
    var dest = document.querySelector('select[name="destination"]');
    if (origin && dest) {
        // Reject submissions where origin and destination are the same.
        origin.closest('form').addEventListener('submit', function (e) {
            // Prevent submit and warn when both selects share a value.
            if (origin.value && origin.value === dest.value) {
                e.preventDefault();
                alert('Origin and destination must be different.');
            }
        });
    }
});

// Swap origin and destination on the landing search card
document.addEventListener('DOMContentLoaded', function () {
    var swap = document.getElementById('swap');
    // Stop if the landing search card is not on this page.
    if (!swap) return;
    // Swap the origin and destination values when clicked.
    swap.addEventListener('click', function () {
        var o = document.querySelector('select[name="origin"]');
        var d = document.querySelector('select[name="destination"]');
        var t = o.value; o.value = d.value; d.value = t;
    });
});

// Show or hide a password field (works for every .pw-toggle button)
document.addEventListener('DOMContentLoaded', function () {
    // Wire every password visibility toggle on the page.
    document.querySelectorAll('.pw-toggle').forEach(function (btn) {
        var input = btn.parentElement.querySelector('input');
        // Skip toggles that have no matching input field.
        if (!input) return;
        // Flip the field type and update the icon and ARIA label on click.
        btn.addEventListener('click', function () {
            var show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.setAttribute('aria-pressed', show ? 'true' : 'false');
            btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
            btn.querySelector('i').className = show ? 'fas fa-eye-slash' : 'fas fa-eye';
        });
    });
});

// Bottom toasts: auto-dismiss and close button
document.addEventListener('DOMContentLoaded', function () {
    // Set up dismissal behavior for each toast on the page.
    document.querySelectorAll('.toast').forEach(function (t) {
        // Fade the toast out, then remove it from the DOM.
        function close() { t.classList.add('out'); setTimeout(function () { t.remove(); }, 300); }
        // Connect the optional close button.
        var x = t.querySelector('.toast-x');
        if (x) x.addEventListener('click', close);
        // Auto-dismiss after a longer delay for error toasts.
        setTimeout(close, t.classList.contains('toast-error') ? 9000 : 6000);
    });
});
