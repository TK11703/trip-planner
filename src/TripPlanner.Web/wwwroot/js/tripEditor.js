// Upgrades links to leg and item forms into the trip page's editor panel on wide screens. Links keep their
// href, so modified clicks, narrow screens, and no-script still open the full entry pages. The listener
// runs in the capture phase because Blazor's own link handler is registered first.
(() => {
    const minWidth = '(min-width: 992px)';
    let current = null;

    const pad = (value) => String(value).padStart(2, '0');

    // Maps a click inside a timeline lane to the half-hour slot it landed on, without any time-zone math.
    const slotStart = (lane, clientX) => {
        const origin = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2})$/.exec(lane.dataset.tpOrigin || '');
        const slotPx = Number(lane.dataset.tpSlotPx);
        const slotMinutes = Number(lane.dataset.tpSlotMinutes);
        if (!origin || !(slotPx > 0) || !(slotMinutes > 0)) {
            return null;
        }

        const slot = Math.max(0, Math.floor((clientX - lane.getBoundingClientRect().left) / slotPx));
        const moment = new Date(Date.UTC(+origin[1], +origin[2] - 1, +origin[3], +origin[4], +origin[5] + slot * slotMinutes, +origin[6]));
        return `${moment.getUTCFullYear()}-${pad(moment.getUTCMonth() + 1)}-${pad(moment.getUTCDate())}T${pad(moment.getUTCHours())}:${pad(moment.getUTCMinutes())}:${pad(moment.getUTCSeconds())}`;
    };

    document.addEventListener('click', (event) => {
        if (!current || event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
            return;
        }

        const opener = event.target instanceof Element ? event.target.closest('[data-tp-edit]') : null;
        if (!opener || !window.matchMedia(minWidth).matches) {
            return;
        }

        const start = opener.dataset.tpSlotPx ? slotStart(opener, event.clientX) : (opener.dataset.tpStart || null);
        event.preventDefault();
        event.stopImmediatePropagation();
        // The click never reaches Bootstrap, so a menu item has to close its own dropdown.
        const menu = opener.closest('.dropdown-menu');
        const toggle = menu?.parentElement?.querySelector('[data-bs-toggle="dropdown"]');
        if (toggle && window.bootstrap?.Dropdown) {
            window.bootstrap.Dropdown.getInstance(toggle)?.hide();
        }
        current.dotNet.invokeMethodAsync('OpenEditor', opener.dataset.tpEdit, opener.dataset.tpLeg || null, start);
    }, true);

    // A sheet that no longer fits sends the page back to the matching full-page form.
    window.matchMedia(minWidth).addEventListener('change', (event) => {
        if (!event.matches && current) {
            current.dotNet.invokeMethodAsync('ViewportNarrowed');
        }
    });

    window.tripPlannerEditor = {
        init(id, dotNet) {
            current = { id, dotNet };
        },
        dispose(id) {
            if (current && current.id === id) {
                current = null;
            }
        },
        isWide() {
            return window.matchMedia(minWidth).matches;
        }
    };
})();
