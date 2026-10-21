import assert from "node:assert/strict";
import test from "node:test";
import { attach, formatTimestamps } from "../../../src/TripPlanner.Web/wwwroot/js/tripUpdates.js";

const now = Date.parse("2026-10-21T16:00:00Z");

function timeElement(dateTime) {
    return {
        dateTime,
        textContent: "UTC fallback",
        title: "",
        attributes: {},
        setAttribute(name, value) { this.attributes[name] = value; }
    };
}

function cardWith(...elements) {
    return {
        querySelectorAll(selector) {
            assert.equal(selector, "time[data-localize]");
            return elements;
        },
        querySelector() { return null; },
        style: { removeProperty() {} }
    };
}

for (const [seconds, expected] of [
    [-60, "Just now"],
    [0, "Just now"],
    [59, "Just now"],
    [60, "1 minute ago"],
    [119, "1 minute ago"],
    [120, "2 minutes ago"],
    [3599, "59 minutes ago"],
    [3600, "1 hour ago"],
    [7200, "2 hours ago"],
    [86399, "23 hours ago"],
    [86400, "1 day ago"],
    [2 * 86400, "2 days ago"],
    [29 * 86400, "29 days ago"],
    [30 * 86400, "1 month ago"],
    [60 * 86400, "2 months ago"],
    [364 * 86400, "12 months ago"],
    [365 * 86400, "1 year ago"],
    [730 * 86400, "2 years ago"]
]) {
    test(`elapsed ${seconds} seconds displays ${expected}`, context => {
        context.mock.method(Date, "now", () => now);
        const element = timeElement(new Date(now - seconds * 1000).toISOString());

        formatTimestamps(cardWith(element));

        assert.equal(element.textContent, expected);
        assert.ok(element.attributes["aria-label"].startsWith(`${expected}; `));
        assert.ok(element.title.includes(new Date(element.dateTime).toISOString()));
        assert.ok(element.title.includes(Intl.DateTimeFormat().resolvedOptions().timeZone));
    });
}

test("equivalent UTC and event-zone instants have identical elapsed labels", context => {
    context.mock.method(Date, "now", () => now);
    const elements = [
        timeElement("2026-10-21T15:00:00Z"),
        timeElement("2026-10-21T11:00:00-04:00"),
        timeElement("2026-10-22T00:00:00+09:00")
    ];

    formatTimestamps(cardWith(...elements));

    assert.deepEqual(elements.map(element => element.textContent), Array(3).fill("1 hour ago"));
    assert.equal(elements[0].title, elements[1].title);
    assert.equal(elements[0].title, elements[2].title);
});

test("elapsed time across daylight-saving fallback uses absolute instants", context => {
    context.mock.method(Date, "now", () => Date.parse("2026-11-01T01:30:00-05:00"));
    const element = timeElement("2026-11-01T01:30:00-04:00");

    formatTimestamps(cardWith(element));

    assert.equal(element.textContent, "1 hour ago");
});

test("invalid timestamps preserve the existing fallback", () => {
    const element = timeElement("invalid");
    formatTimestamps(cardWith(element));
    assert.equal(element.textContent, "UTC fallback");
});

test("attached card refreshes elapsed labels and disposes its timer and observers", context => {
    let currentTime = now;
    context.mock.method(Date, "now", () => currentTime);
    let refresh;
    let interval;
    let cleared;
    let disconnected = false;
    let measure;
    let onResize;
    let footerHeight = 240;
    const observed = [];
    const timer = {};
    context.mock.method(globalThis, "setInterval", (callback, milliseconds) => {
        refresh = callback;
        interval = milliseconds;
        return timer;
    });
    context.mock.method(globalThis, "clearInterval", value => { cleared = value; });
    const originalGlobals = new Map();
    for (const [name, value] of Object.entries({
        window: { innerHeight: 900, addEventListener() {}, removeEventListener() {} },
        ResizeObserver: class {
            constructor(callback) { onResize = callback; }
            observe(element) { observed.push(element); }
            disconnect() { disconnected = true; }
        },
        requestAnimationFrame: callback => { measure = callback; return 1; },
        cancelAnimationFrame: () => {}
    })) {
        originalGlobals.set(name, Object.getOwnPropertyDescriptor(globalThis, name));
        Object.defineProperty(globalThis, name, { configurable: true, writable: true, value });
    }
    context.after(() => {
        for (const [name, descriptor] of originalGlobals) {
            if (descriptor) Object.defineProperty(globalThis, name, descriptor);
            else delete globalThis[name];
        }
    });
    const element = timeElement(new Date(now - 59_000).toISOString());
    const card = cardWith(element);
    const header = { getBoundingClientRect: () => ({ height: 40 }) };
    const footer = { getBoundingClientRect: () => ({ height: footerHeight }) };
    const region = {};
    const properties = new Map();
    card.getBoundingClientRect = () => ({ top: 100 });
    card.querySelector = selector => ({
        ".trip-updates-list-region": region,
        ".trip-updates-card-header": header,
        ".trip-updates-footer": footer
    })[selector] ?? null;
    card.style.setProperty = (name, value) => properties.set(name, value);
    const handle = attach(card);
    measure();
    assert.ok(observed.includes(footer));
    assert.equal(properties.get("--trip-updates-list-max-height"), "504px");
    footerHeight = 320;
    onResize();
    measure();
    assert.equal(properties.get("--trip-updates-list-max-height"), "424px");
    formatTimestamps(card);
    assert.equal(element.textContent, "Just now");
    assert.equal(interval, 30_000);

    currentTime += 30_000;
    refresh();
    assert.equal(element.textContent, "1 minute ago");

    handle.dispose();
    assert.equal(cleared, timer);
    assert.equal(disconnected, true);
});
