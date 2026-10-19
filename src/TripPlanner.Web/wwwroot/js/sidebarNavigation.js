let root;
let content;
let opener;
let closeButton;
let main;
let chatShell;
let dotNet;
let media;
let isOpen = false;
let previousBodyOverflow = "";
let isDisposed = true;

const focusableSelector =
    'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

export function initialize(rootElement, contentElement, openerElement, closeElement, dotNetReference) {
    dispose();
    root = rootElement;
    content = contentElement;
    opener = openerElement;
    closeButton = closeElement;
    main = document.querySelector(".app-main");
    chatShell = document.querySelector(".trip-chat-shell");
    dotNet = dotNetReference;
    media = window.matchMedia("(max-width: 991.98px)");
    isDisposed = false;

    media.addEventListener("change", onViewportChanged);
    window.Blazor.addEventListener("enhancedload", onEnhancedLoad);
    root.addEventListener("keydown", onKeyDown);
    content.addEventListener("click", onDestinationClick);
    onViewportChanged();
    onEnhancedLoad();
}

export function setOpen(open, restoreFocus = true) {
    if (isDisposed) return;
    const wasOpen = isOpen;
    isOpen = Boolean(open && media.matches);
    if (main) main.inert = isOpen;
    if (chatShell) chatShell.inert = isOpen;

    if (isOpen) {
        previousBodyOverflow = document.body.style.overflow;
        document.body.style.overflow = "hidden";
        requestAnimationFrame(() => {
            const target = closeButton || content?.querySelector(focusableSelector);
            target?.focus();
        });
    } else {
        document.body.style.overflow = previousBodyOverflow;
        if (wasOpen && restoreFocus) {
            requestAnimationFrame(() => opener?.focus());
        }
    }
}

function onViewportChanged() {
    if (isOpen) setOpen(false, false);
    dotNet?.invokeMethodAsync("OnViewportChanged", media.matches);
}

function onEnhancedLoad() {
    dotNet?.invokeMethodAsync("OnBrowserLocationChanged", window.location.pathname);
}

function onDestinationClick(event) {
    const link = event.target.closest("a[href]");
    if (!link || !root.contains(link)) return;
    if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey || link.target) return;
    if (link.origin !== window.location.origin) return;
    if (media.matches) dotNet?.invokeMethodAsync("OnDestinationSelected");
}

function onKeyDown(event) {
    if (!isOpen) return;
    if (event.key === "Escape") {
        event.preventDefault();
        dotNet?.invokeMethodAsync("OnEscape");
        return;
    }
    if (event.key !== "Tab") return;

    const items = [...content.querySelectorAll(focusableSelector)]
        .filter(item => item.getClientRects().length > 0);
    if (items.length === 0) {
        event.preventDefault();
        content.focus();
        return;
    }
    const first = items[0];
    const last = items[items.length - 1];
    if (event.shiftKey && (document.activeElement === first || !content.contains(document.activeElement))) {
        event.preventDefault();
        last.focus();
    } else if (!event.shiftKey && (document.activeElement === last || !content.contains(document.activeElement))) {
        event.preventDefault();
        first.focus();
    }
}

export function dispose() {
    if (isDisposed) return;
    isDisposed = true;
    media?.removeEventListener("change", onViewportChanged);
    window.Blazor.removeEventListener("enhancedload", onEnhancedLoad);
    root?.removeEventListener("keydown", onKeyDown);
    content?.removeEventListener("click", onDestinationClick);
    if (main) main.inert = false;
    if (chatShell) chatShell.inert = false;
    document.body.style.overflow = previousBodyOverflow;
    root = undefined;
    content = undefined;
    opener = undefined;
    closeButton = undefined;
    main = undefined;
    chatShell = undefined;
    dotNet = undefined;
    media = undefined;
    isOpen = false;
}
