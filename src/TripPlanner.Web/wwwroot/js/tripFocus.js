window.tripFocus = {
    focusById(elementId) {
        document.getElementById(elementId)?.focus();
    }
};

// Skip link: move focus to the page heading (the heading has tabindex=-1), else the main region.
document.addEventListener('click', (event) => {
    const link = event.target instanceof Element ? event.target.closest('a.skip-link') : null;
    if (!link) return;
    const target = document.querySelector('#main-content h1') || document.getElementById('main-content');
    if (!target) return;
    event.preventDefault();
    target.focus();
});