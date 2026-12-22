// Shows the slim page strip once the page heading has scrolled out of view. One document-level listener, so it survives
// enhanced navigation and circuit re-renders: the state lives on <html> and the CSS does the rest.
(function () {
    var root = document.documentElement;
    var on = false;
    var queued = false;

    function update() {
        queued = false;
        var heading = document.querySelector('.entry-page-heading');
        var next = !!heading && heading.getBoundingClientRect().bottom < 4;
        if (next === on) return;
        on = next;
        if (next) root.setAttribute('data-header-strip', 'on');
        else root.removeAttribute('data-header-strip');
    }

    function schedule() {
        if (queued) return;
        queued = true;
        requestAnimationFrame(update);
    }

    window.addEventListener('scroll', schedule, { passive: true });
    window.addEventListener('resize', schedule);
    window.addEventListener('load', schedule);
    new MutationObserver(schedule).observe(document.body, { childList: true, subtree: true });
    schedule();
})();
