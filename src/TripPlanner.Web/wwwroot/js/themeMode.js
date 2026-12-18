(() => {
    const cookieKey = 'tp-theme';
    const legacyStorageKey = 'trip-planner.theme-mode';
    const channelName = 'tp-theme';
    const darkQuery = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;
    const channel = typeof BroadcastChannel === 'function' ? new BroadcastChannel(channelName) : null;

    function browserMode() {
        return darkQuery && darkQuery.matches ? 'dark' : 'light';
    }

    // Anything unrecognized means "system".
    function normalize(mode) {
        return mode === 'light' || mode === 'dark' ? mode : 'system';
    }

    function resolve(chosen) {
        return chosen === 'system' ? browserMode() : chosen;
    }

    function readCookie(name) {
        const match = document.cookie.match(new RegExp('(?:^|; )' + name + '=([^;]*)'));
        return match ? decodeURIComponent(match[1]) : null;
    }

    function writeCookie(name, value) {
        // One year, root path, Lax so it is sent on top-level navigations and the
        // server can render the correct theme on the very first response.
        document.cookie = `${name}=${encodeURIComponent(value)}; path=/; max-age=31536000; SameSite=Lax`;
    }

    function chosenMode() {
        // Prefer a mode the server already applied to <html>, then the cookie,
        // then a legacy localStorage value, then System.
        return normalize(document.documentElement.dataset.themeMode
            || readCookie(cookieKey)
            || localStorage.getItem(legacyStorageKey));
    }

    function syncThemeColor() {
        // Resolves --tp-page for the active theme; skipped until tokens.css has loaded.
        const root = document.documentElement;
        if (!getComputedStyle(root).getPropertyValue('--tp-page').trim()) return;
        const probe = document.createElement('span');
        probe.style.display = 'none';
        probe.style.color = 'var(--tp-page)';
        root.appendChild(probe);
        const color = getComputedStyle(probe).color;
        probe.remove();
        let meta = document.querySelector('meta[name="theme-color"]');
        if (!meta) {
            meta = document.createElement('meta');
            meta.setAttribute('name', 'theme-color');
            document.head.appendChild(meta);
        }
        meta.setAttribute('content', color);
    }

    function apply(mode, source) {
        const chosen = normalize(mode);
        const root = document.documentElement;
        root.dataset.themeMode = chosen;
        root.dataset.bsTheme = resolve(chosen);
        root.dataset.themeSource = source || 'deviceBrowser';
        syncThemeColor();
        return chosen;
    }

    window.tripPlannerTheme = {
        applyInitialTheme: (preferredMode) => apply(preferredMode || chosenMode(), readCookie(cookieKey) ? 'accountPreference' : 'deviceBrowser'),
        applyTheme: (mode, source, persistForVisitor) => {
            const applied = apply(mode, source);
            if (persistForVisitor || source === 'accountPreference') {
                // Persist to a server-readable cookie so the theme is rendered
                // server-side on the next load with no visible flip.
                writeCookie(cookieKey, applied);
                localStorage.setItem(legacyStorageKey, applied);
                if (channel) channel.postMessage({ mode: applied, source: source || 'deviceBrowser' });
            }
            return applied;
        },
        getChosenMode: () => document.documentElement.dataset.themeMode || chosenMode(),
        getResolvedMode: () => document.documentElement.dataset.bsTheme || resolve(chosenMode()),
        getAppliedMode: () => document.documentElement.dataset.bsTheme || resolve(chosenMode()),
        getBrowserMode: browserMode
    };

    window.tripPlannerTheme.applyInitialTheme();

    // While following the device, track operating-system changes without a reload.
    if (darkQuery) {
        darkQuery.addEventListener('change', () => {
            if (chosenMode() === 'system') apply('system', document.documentElement.dataset.themeSource);
        });
    }

    // Another tab changed the mode.
    if (channel) {
        channel.addEventListener('message', (event) => {
            if (event.data && typeof event.data.mode === 'string') apply(event.data.mode, event.data.source);
        });
    }

    document.addEventListener('DOMContentLoaded', syncThemeColor);
    window.addEventListener('load', syncThemeColor);

    // Blazor enhanced navigation morphs the <html> element to match the
    // server response, which does not carry the theme attributes. Re-apply
    // the persisted theme after each enhanced page load so it is retained
    // when navigating between pages.
    function reapplyTheme() {
        window.tripPlannerTheme.applyInitialTheme();
    }

    function attachEnhancedNavigationHandler() {
        if (window.Blazor && typeof window.Blazor.addEventListener === 'function') {
            window.Blazor.addEventListener('enhancedload', reapplyTheme);
        } else {
            setTimeout(attachEnhancedNavigationHandler, 50);
        }
    }

    attachEnhancedNavigationHandler();
})();
