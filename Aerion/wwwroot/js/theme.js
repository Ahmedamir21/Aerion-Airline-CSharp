// Light/dark switch. The saved choice is applied early by a small script in the layout head.
(function () {
    // Locate the theme toggle button and its icon.
    var button = document.getElementById('theme-toggle');
    // Stop when there is no toggle on this page.
    if (!button) return;
    var icon = button.querySelector('i');

    // Report whether dark mode is currently active.
    function isDark() {
        return document.documentElement.getAttribute('data-theme') === 'dark';
    }

    // Update the button icon to match the current theme.
    function syncIcon() {
        icon.className = isDark() ? 'fas fa-sun' : 'fas fa-moon';
    }

    // Toggle the theme, save the choice and refresh the icon.
    button.addEventListener('click', function () {
        // Flip to the opposite theme and persist it for next visit.
        var next = isDark() ? 'light' : 'dark';
        document.documentElement.setAttribute('data-theme', next);
        // Ignore storage failures such as private browsing restrictions.
        try { localStorage.setItem('theme', next); } catch (e) {}
        syncIcon();
    });
    // Apply the icon for the theme set on page load.
    syncIcon();
})();
