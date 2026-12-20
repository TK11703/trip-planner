let observer;

function publish(element) {
    const height = element.getBoundingClientRect().height;
    const style = document.documentElement.style;
    if (height > 0) style.setProperty("--tp-bottom-nav-height", `${height}px`);
    else style.removeProperty("--tp-bottom-nav-height");
}

function disconnect() {
    observer?.disconnect();
    observer = undefined;
}

// Writes the bar's real height (it grows when labels wrap at large text) so content, the chat button, and notices keep clear of it.
export function observe(element) {
    disconnect();
    if (!element || typeof ResizeObserver === "undefined") return;
    observer = new ResizeObserver(() => publish(element));
    observer.observe(element);
    publish(element);
}

export function dispose() {
    disconnect();
    document.documentElement.style.removeProperty("--tp-bottom-nav-height");
}
