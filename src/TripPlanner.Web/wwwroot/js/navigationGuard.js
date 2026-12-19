// Pages are separate interactive islands under a static router, so link clicks and Back/Forward are
// enhanced navigations that never reach NavigationLock. This script loads before Blazor so its
// listeners run first, and it only acts while a page's EntryNavigationGuard has armed it.
(() => {
    let current = null;

    const index = () => {
        const entry = window.navigation && window.navigation.currentEntry;
        if (entry && typeof entry.index === 'number') {
            return entry.index;
        }

        const stateIndex = history.state && history.state._index;
        return typeof stateIndex === 'number' ? stateIndex : null;
    };

    const internalAnchor = (event) => {
        if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
            return null;
        }

        const anchor = event.target instanceof Element ? event.target.closest('a[href]') : null;
        if (!anchor || (anchor.target && anchor.target !== '_self') || anchor.hasAttribute('download')) {
            return null;
        }

        const url = new URL(anchor.href, document.baseURI);
        // Other origins unload the page (beforeunload covers them); a hash-only change keeps it.
        if (url.origin !== location.origin || (url.pathname === location.pathname && url.search === location.search)) {
            return null;
        }

        return anchor;
    };

    const ask = async (guard) => {
        guard.asking = true;
        try {
            return await guard.dotNet.invokeMethodAsync('RequestLeave');
        } finally {
            guard.asking = false;
        }
    };

    document.addEventListener('click', async (event) => {
        const guard = current;
        if (!guard || !guard.active) {
            return;
        }

        const anchor = internalAnchor(event);
        if (!anchor) {
            return;
        }

        event.preventDefault();
        event.stopImmediatePropagation();
        if (guard.asking || !(await ask(guard))) {
            return;
        }

        // Click again with the guard off so the router handles the link as it normally would.
        guard.active = false;
        anchor.click();
    }, true);

    window.addEventListener('popstate', async (event) => {
        const guard = current;
        if (!guard) {
            return;
        }

        if (guard.ignorePop) {
            guard.ignorePop = false;
            event.stopImmediatePropagation();
            return;
        }

        if (!guard.active) {
            return;
        }

        event.stopImmediatePropagation();
        const target = index();
        const delta = target !== null && guard.index !== null ? target - guard.index : -1;
        if (delta === 0) {
            return;
        }

        // The browser has already moved; step back to the form, then ask.
        guard.ignorePop = true;
        history.go(-delta);
        if (guard.asking || !(await ask(guard))) {
            return;
        }

        guard.active = false;
        history.go(delta);
    }, true);

    window.tripPlannerNavigationGuard = {
        enable(id, dotNet) {
            current = { id, dotNet, active: false, asking: false, ignorePop: false, index: index() };
        },
        setActive(id, active) {
            if (current && current.id === id) {
                current.active = active;
                if (active) {
                    current.index = index();
                }
            }
        },
        disable(id) {
            if (current && current.id === id) {
                current = null;
            }
        }
    };
})();
