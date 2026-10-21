export function formatTimestamps(card) {
    const zone = Intl.DateTimeFormat().resolvedOptions().timeZone || "local time";
    const formatter = new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeStyle: "short" });
    const offsetFormatter = new Intl.DateTimeFormat(undefined, { timeZoneName: "shortOffset" });
    const relativeFormatter = new Intl.RelativeTimeFormat("en", { numeric: "always" });
    const now = Date.now();
    const units = [
        ["year", 365 * 24 * 60 * 60],
        ["month", 30 * 24 * 60 * 60],
        ["day", 24 * 60 * 60],
        ["hour", 60 * 60],
        ["minute", 60]
    ];
    for (const element of card.querySelectorAll("time[data-localize]")) {
        const instant = new Date(element.dateTime);
        if (Number.isNaN(instant.getTime())) continue;
        const offset = offsetFormatter.formatToParts(instant).find(part => part.type === "timeZoneName")?.value;
        // ISO instants already include the event's offset; subtracting local offsets again would skew elapsed time.
        const elapsedSeconds = Math.max(0, (now - instant.getTime()) / 1000);
        const unit = units.find(([, seconds]) => elapsedSeconds >= seconds);
        const text = unit
            ? relativeFormatter.format(-Math.floor(elapsedSeconds / unit[1]), unit[0])
            : "Just now";
        if (element.textContent !== text) element.textContent = text;
        const exactTime = `${formatter.format(instant)} (${zone}${offset ? `, ${offset}` : ""}); ${instant.toISOString()} (UTC)`;
        element.title = exactTime;
        element.setAttribute("aria-label", `${text}; ${exactTime}`);
    }
}

export function attach(card) {
    let previousHeight = -1;
    let frame = 0;
    const measure = () => {
        if (frame) cancelAnimationFrame(frame);
        frame = requestAnimationFrame(() => {
            frame = 0;
            const viewport = window.visualViewport;
            const viewportBottom = viewport ? viewport.offsetTop + viewport.height : window.innerHeight;
            const region = card.querySelector(".trip-updates-list-region");
            const header = card.querySelector(".trip-updates-card-header");
            const footer = card.querySelector(".trip-updates-footer");
            if (!region || !header) return;
            const top = card.getBoundingClientRect().top;
            const fixed = header.getBoundingClientRect().height + (footer?.getBoundingClientRect().height ?? 0);
            const available = Math.max(112, Math.floor(viewportBottom - top - fixed - 16));
            if (Math.abs(available - previousHeight) < 1) return;
            previousHeight = available;
            card.style.setProperty("--trip-updates-list-max-height", `${available}px`);
            card.style.setProperty("--trip-updates-card-max-height", `${Math.max(320, available + fixed)}px`);
        });
    };

    const resizeObserver = new ResizeObserver(measure);
    resizeObserver.observe(card);
    const header = card.querySelector(".trip-updates-card-header");
    const footer = card.querySelector(".trip-updates-footer");
    if (header) resizeObserver.observe(header);
    if (footer) resizeObserver.observe(footer);
    window.addEventListener("resize", measure, { passive: true });
    window.visualViewport?.addEventListener("resize", measure, { passive: true });
    window.visualViewport?.addEventListener("scroll", measure, { passive: true });
    const timestampInterval = setInterval(() => formatTimestamps(card), 30_000);
    measure();

    return {
        dispose() {
            clearInterval(timestampInterval);
            resizeObserver.disconnect();
            window.removeEventListener("resize", measure);
            window.visualViewport?.removeEventListener("resize", measure);
            window.visualViewport?.removeEventListener("scroll", measure);
            if (frame) cancelAnimationFrame(frame);
            card.style.removeProperty("--trip-updates-list-max-height");
            card.style.removeProperty("--trip-updates-card-max-height");
        }
    };
}
