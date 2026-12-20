# Contract: Bottom Navigation (markup, layout, layers, hooks, behavior)

**Feature**: `047-mobile-bottom-nav` | Companion to [`destinations-and-state.md`](destinations-and-state.md) (destination catalog, route families, shared state, script interfaces). This file records what the bar looks like in the DOM and CSS, where it sits in the layer order, and how it behaves. `tokens.css`, `app.css`, the component CSS, and `QuickNav.razor` MUST mirror it; the tests in section 11 fail when they disagree.

## 1. Presence matrix

| Viewport width | Visitor | Signed in |
|---|---|---|
| 767.98px and below | No bar. Hamburger and drawer as today | Bar shown. Hamburger `display: none`. Closed sidebar `visibility: hidden`. Drawer opens only from More |
| 768px to 991.98px | No bar. Hamburger and drawer as today | No bar. Hamburger and drawer exactly as today |
| 992px and above | No bar. Rail and expanded sidebar as today | No bar. Rail and expanded sidebar exactly as today |

- Visibility by width is CSS only. The bar's own rule is `display: flex` (scoped CSS) and Bootstrap's `d-md-none` (`display: none !important` from 768px) hides it. The phone rules for the sidebar sit in `@media (max-width: 767.98px)` and are scoped to `.sidebar-has-quick-nav`. No script, `matchMedia` call, or resize listener decides visibility.
- The bar is rendered only when the authentication state is signed in (`IsAuthenticated`, the state `AuthorizeView` reads). A visitor's DOM contains no `.quick-nav`.
- The bar is never rendered by `PrintLayout`.

## 2. Markup

`QuickNav.razor`, placed in `MainLayout.razor` after the `.app-shell` div (so after `<main>` in the DOM and in tab order):

```html
<nav id="quick-nav" class="quick-nav d-md-none d-print-none" aria-label="Quick navigation" inert?>
  <ul class="quick-nav-list">
    <li><a class="quick-nav-tab" href="/trips" aria-current="page"?>
          <svg class="quick-nav-icon" aria-hidden="true">…trip…</svg><span class="quick-nav-label">Trips</span></a></li>
    <li><a class="quick-nav-tab" href="/inbox/drafts" aria-current="page"?>
          …inbox…<span class="quick-nav-label">Inbox</span></a></li>
    <li><a class="quick-nav-tab quick-nav-primary" href="/trips/new?returnUrl=%2Ftrips">
          …add…<span class="quick-nav-label">New Trip</span></a></li>
    <li><a class="quick-nav-tab" href="/notifications" aria-current="page"?>
          …notification…<span class="quick-nav-label">Notifications</span>
          <span class="quick-nav-badge" aria-hidden="true">99+</span><span class="visually-hidden">99+ total</span></a></li>
    <li><button id="quick-nav-more" class="quick-nav-tab" type="button"
                aria-expanded="false" aria-controls="sidebar-content" aria-current="true"? aria-disabled="true"?>
          …menu…<span class="quick-nav-label">More</span></button></li>
  </ul>
</nav>
```

- `?` marks an attribute that is present only in the stated state: `inert` while the drawer is open (`ShellNavigationState.DrawerOpen`); `aria-current="page"` on the link whose family is current; `aria-current="true"` on More when the page belongs to a family with no tab; `aria-disabled="true"` on More until `ShellNavigationState.DrawerReady`.
- Icons are `ActionIcon` components named `trip`, `inbox`, `add`, `notification`, `menu`; decorative (`aria-hidden`), no new glyph, no emoji.
- Tab labels and hrefs come from `NavigationCatalog.Quick` (see destinations contract); More is not a destination and has no href.
- The badge and its hidden text appear only when the unread count is above zero, with the same `99+` cap as the sidebar. The accessible name of the Notifications tab is its visible label plus the hidden text, for example "Notifications 99+ total", the sidebar's form.
- The tab labels are visible text; no tab has an `aria-label` that differs from its visible label (WCAG 2.5.3, label in name). Unlike the sidebar, tabs carry no `title`.
- No duplicate ids: `quick-nav` and `quick-nav-more` are unique; `aria-controls` targets the existing `sidebar-content`.

## 3. Tabs

| Order | Label | Element | Target | Marked current when | Icon |
|---|---|---|---|---|---|
| 1 | Trips | `a` | `/trips` | family Trips | `trip` |
| 2 | Inbox | `a` | `/inbox/drafts` | family Inbox | `inbox` |
| 3 | New Trip | `a`, `.quick-nav-primary` | `EntryPageUrls.TripCreate("/trips")` | never (the new-trip page marks Trips) | `add` |
| 4 | Notifications | `a` | `/notifications` | family Notifications | `notification` |
| 5 | More | `button` | opens the drawer | family Favorites, Currency converter, FAQ, About, or Profile | `menu` |

At most one tab is current for any address; see the parity table in the destinations contract. The marked tab shows: `--tp-nav-active-bg` background, `--tp-nav-text` label at `--tp-weight-semibold`, icon in `--tp-nav-active-edge`, and an inset 3px top edge in `--tp-nav-active-edge`.

## 4. Landmarks and exposure

Accessible names on a signed-in page: bar `nav` "Quick navigation"; sidebar `aside` "Application navigation" containing `nav` "Primary navigation"; open drawer dialog "Main navigation"; page-level navs keep their own names (for example "Breadcrumb"). All names are distinct.

| State | Bar exposed | Sidebar and drawer exposed | Mechanism |
|---|---|---|---|
| 768px and up | No (absent) | Yes | `d-md-none` |
| Below 768px, drawer closed | Yes | No | `.sidebar-has-quick-nav:not(.sidebar-drawer-open) { visibility: hidden }` |
| Below 768px, drawer open | No (inert) | Yes, as modal dialog | `inert` attribute from `DrawerOpen`; `main` and chat shell inert from `sidebarNavigation.js` |
| Below 768px, chat panel open | No | No | `body:has(.trip-chat-panel) .quick-nav { visibility: hidden }` |
| Below 768px, text field focused | No (hidden until blur) | No | text-focus rule (section 7) |
| Native dialog open | No (inert) | No (inert) | `showModal()` |
| Visitor | Absent | Yes | not rendered |

The skip link stays the first focusable element. Focus order on a signed-in phone: skip link, page content, bar tabs (Trips, Inbox, New Trip, Notifications, More), error banner (when shown), chat button, notices.

## 5. Layer order (low to high)

| Layer | z-index | Source |
|---|---|---|
| Page content, sticky page headers | 900 or below (`--tp-z-sticky`, `--tp-z-topbar` 990) | unchanged |
| Sidebar rail (768px and up); Leaflet controls | 1000 (`--tp-z-sidebar`; vendor) | unchanged |
| **Bottom bar** | **1010 (`--tp-z-bottom-nav`)** | new |
| Error banner `#blazor-error-ui` | 1020 (`--tp-z-banner`) | was literal 1000 |
| Chat activator | 1040 | unchanged literal |
| Chat panel | 1045 | unchanged literal |
| Drawer, backdrop, closed-drawer content | 1200 (`--tp-z-drawer`) | unchanged |
| Skip link | `--tp-z-drawer` + 1 | unchanged |
| Feedback notices | 1300 (`--tp-z-toast`) | unchanged |
| Native `<dialog>` (`AppDialog`, `ConfirmDialog`, `ReconnectModal`) | top layer | unchanged |

The chat activator and the notice host are lifted so they sit above the bar and never overlap a tab (section 7). The banner is full width at the bottom and covers the bar while it is shown.

## 6. Tokens and custom properties

Added to `wwwroot/css/tokens.css` (the only place a value is declared):

| Token | Value | Use |
|---|---|---|
| `--tp-z-bottom-nav` | `1010` | bar `z-index` |
| `--tp-z-banner` | `1020` | `#blazor-error-ui` `z-index` |
| `--tp-bottom-nav-height` | `calc(var(--tp-space-8) + env(safe-area-inset-bottom, 0px))` | default bar height (4rem plus the safe-area inset); replaced on `<html>` by `quickNavigation.js` with the measured border-box height |
| `--tp-bottom-nav-offset` | `0px` | the height gated to "bar present below 768px"; what everything else reads |

Reused, not added: `--tp-target-min` (44px target), `--tp-nav-bg`, `--tp-nav-text`, `--tp-nav-muted`, `--tp-nav-hover`, `--tp-nav-active-bg`, `--tp-nav-active-edge`, `--tp-primary`, `--tp-primary-hover`, `--tp-on-primary`, `--tp-danger`, `--tp-on-danger`, `--tp-border`, `--tp-focus`, `--tp-focus-width`, `--tp-focus-offset`, `--tp-space-*`, `--tp-radius-sm`, `--tp-radius-pill`, `--tp-text-xs`, `--tp-weight-semibold`, `--tp-duration-fast`, `--tp-ease`.

No raw color appears in `QuickNav.razor`, its CSS, `app.css`, or either script. The forced-colors block uses system color keywords (`CanvasText`, `Highlight`, `ButtonText`) only.

## 7. CSS hooks

### 7.1 `QuickNav.razor.css` (scoped; layout and token colors)

| Selector | Rules |
|---|---|
| `.quick-nav` | `position: fixed; inset-inline: 0; inset-block-end: 0; z-index: var(--tp-z-bottom-nav); display: flex; background: var(--tp-nav-bg); color: var(--tp-nav-muted); border-block-start: var(--tp-border-width) solid var(--tp-border); padding-block-end: env(safe-area-inset-bottom, 0px); padding-inline: env(safe-area-inset-left, 0px) env(safe-area-inset-right, 0px)` |
| `.quick-nav-list` | `display: flex; flex-wrap: wrap; width: 100%; margin: 0; padding: var(--tp-space-2); list-style: none; gap: var(--tp-space-1)` |
| `.quick-nav-list > li` | `display: flex; flex: 1 1 0; min-inline-size: min-content; max-inline-size: 100%` |
| `.quick-nav-tab` | `position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: var(--tp-space-1); inline-size: 100%; min-block-size: var(--tp-target-min); padding: var(--tp-space-1); border: 0; border-radius: var(--tp-radius-sm); background: transparent; color: inherit; font: inherit; font-size: var(--tp-text-xs); line-height: var(--tp-leading-tight); text-align: center; text-decoration: none; overflow-wrap: break-word` |
| `.quick-nav-tab:hover` | `background: var(--tp-nav-hover); color: var(--tp-nav-text)` |
| `.quick-nav-tab[aria-current]` | `background: var(--tp-nav-active-bg); color: var(--tp-nav-text); font-weight: var(--tp-weight-semibold); box-shadow: inset 0 3px var(--tp-nav-active-edge)`; icon `color: var(--tp-nav-active-edge)` |
| `.quick-nav-primary` and its hover and focus | `background: var(--tp-primary); color: var(--tp-on-primary); font-weight: var(--tp-weight-semibold)`; hover `background: var(--tp-primary-hover)` |
| `.quick-nav-tab[aria-disabled="true"]` | `cursor: default; opacity: .65` (disabled controls are exempt from contrast; it clears on ready) |
| `.quick-nav-badge` | `position: absolute; inset-block-start: 0; inset-inline-start: calc(50% + var(--tp-space-1)); padding: 0 var(--tp-space-1); border-radius: var(--tp-radius-pill); background: var(--tp-danger); color: var(--tp-on-danger); font-size: var(--tp-text-xs); font-weight: var(--tp-weight-bold); line-height: var(--tp-leading-normal); white-space: nowrap` |
| Focus | No override: the global `:focus-visible` ring (2px `--tp-focus`, 2px offset) applies; the 8px list padding keeps it fully on screen |

No fixed pixel height, no `overflow: hidden`, no `!important`.

### 7.2 `app.css` section "Bottom navigation (047)" (global; `:has()` rules)

```css
@media (max-width: 767.98px) {
    body:has(.quick-nav) { --tp-bottom-nav-offset: var(--tp-bottom-nav-height); }
    /* The offset lives on body, so the root reads the measured height itself. */
    html:has(.quick-nav) { scroll-padding-block-end: var(--tp-bottom-nav-height); }

    /* The on-screen keyboard would sit on the bar; hiding keeps the box, so nothing moves. */
    body:has(:is(
        input:is(:not([type]), [type="text"], [type="search"], [type="email"], [type="url"], [type="tel"],
                 [type="number"], [type="password"], [type="date"], [type="time"], [type="datetime-local"],
                 [type="month"], [type="week"]):not([readonly]),
        textarea:not([readonly]),
        [contenteditable]:not([contenteditable="false"])):focus) .quick-nav,
    body:has(.trip-chat-panel) .quick-nav { visibility: hidden; }
}
```

(The selector is the shape, not final text; the final file may split it for readability. The input-type list, `textarea`, `contenteditable`, `readonly` exclusion, the chat-panel rule, and the single `max-width: 767.98px` block are the contract.)

### 7.3 Consumers of `--tp-bottom-nav-offset`

| File | Selector | Rule |
|---|---|---|
| `MainLayout.razor.css` | `.app-content` | `padding: 0 var(--app-content-gutter) calc(1.25rem + var(--tp-bottom-nav-offset))` |
| `MainLayout.razor.css` | `#blazor-error-ui` | `z-index: var(--tp-z-banner)` (was `1000`) |
| `TripDataChat.razor.css` | `.trip-chat-activator` | `bottom: max(1rem, env(safe-area-inset-bottom), calc(var(--tp-bottom-nav-offset) + var(--tp-space-3)))`; the `max-width: 640.98px` rule keeps `.75rem` as its first term |
| `FeedbackHost.razor.css` | `.feedback-host` | `inset-block-end: calc(var(--tp-space-4) + max(env(safe-area-inset-bottom, 0px), var(--tp-bottom-nav-offset)))` |

With no bar the offset is `0px`, so each rule resolves to exactly its previous value (visitors, 768px and up, print).

### 7.4 `NavMenu.razor.css` (phone rules for the signed-in sidebar)

```css
@media (max-width: 767.98px) {
    .sidebar-has-quick-nav .sidebar-toggle { display: none; }
    .sidebar-has-quick-nav:not(.sidebar-drawer-open) { visibility: hidden; }
}
```

`.sidebar-has-quick-nav` is added to `NavMenu`'s root class when the authentication state is signed in. The existing 991.98px rules and the 768px to 991.98px behavior are not changed.

## 8. Behavior

| Situation | Behavior |
|---|---|
| Tap a link tab | Plain anchor navigation. The unsaved-changes guard (`navigationGuard.js`, document-level capture on `a[href]`) applies exactly as for a sidebar link. The enhanced-navigation `enhancedload` path updates the current tab through `NavMenu` and the shared state |
| Tap More (interactive ready) | `ShellNavigationState.RequestDrawerToggle()`; `NavMenu` toggles the drawer when narrow; More's `aria-expanded` follows `DrawerOpen`; the drawer is the existing dialog "Main navigation" with the sidebar's groups |
| Tap More before ready | `aria-disabled="true"`; the click is ignored and not queued; it enables when `DrawerReady` |
| Escape, backdrop, Close | The drawer closes; focus returns to More (`#quick-nav-more`) when it is displayed, else the hamburger |
| Choose a destination in the drawer | The drawer closes (existing); focus follows the page heading (existing) |
| Width crosses 767.98px with the drawer open | The drawer closes through `OnViewportChanged`, the page is not inert, and focus on a control that is no longer displayed moves to `#main-content` |
| Width crosses 991.98px | Existing behavior unchanged (drawer closes, rail resets) |
| Text field focused below 768px | Bar hidden (`visibility: hidden`) until focus leaves text entry; between two text fields there is no hidden-to-visible-to-hidden frame; the reserved bottom space stays |
| Chat panel open below 768px | Bar hidden while the panel exists |
| Unread count changes | Badge and accessible name update from shared state, no request from the bar |
| Sign-in or sign-out in the circuit | The bar appears or disappears on the next render; the hamburger returns when the bar goes |
| Browser Back or Forward | Current tab follows the address with no reload |

## 9. Display conditions

| Condition | Contract |
|---|---|
| Print | `d-print-none` removes the bar; the existing print block already zeroes shell padding, so the bar's bottom space disappears too |
| Forced colors (`forced-colors: active`) | `.quick-nav` keeps a `CanvasText` top border; `.quick-nav-tab[aria-current]` gets a 3px `Highlight` top border (box shadows are not drawn); `.quick-nav-primary` and `.quick-nav-badge` get a `ButtonText` or `CanvasText` border; the focus ring uses the system color through the existing rule |
| Reduced motion | The bar adds no animation; any transition sits inside `prefers-reduced-motion: no-preference` and uses `--tp-duration-fast` and `--tp-ease` |
| Day and Night | One token set, identical structure; contrast pairs below |
| Text size 200% or large root font | Labels stay visible (wrapping allowed, no truncation; `overflow-wrap: break-word`, because `anywhere` would shrink min-content and split "Notifications" mid-word at 360px; the list item is capped at its row's width so a single very long word still breaks rather than overflows); the list wraps to a second row when five min-content widths exceed the screen; targets stay at least `--tp-target-min`; the measured height keeps content, chat button, and notices in step |
| 320px | Five tabs fit without horizontal scroll at default text; each target at least 44px by 44px |
| Landscape phone | Below 768px the bar shows and stays compact; 768px and above shows the sidebar |
| Right-to-left | Logical properties throughout (`inset-inline`, `inset-block-end`, `padding-inline`, `min-inline-size`); DOM order is visual order |
| Safe area | Bottom padding uses `env(safe-area-inset-bottom, 0px)`; side padding in landscape uses the left and right insets; the bar's background extends under them |

## 10. Contrast map

All pairs below are measured by `PaletteContrastTests` in both themes. The bar background is `--tp-nav-bg` = `--tp-surface`.

| Foreground | Background | Threshold | Test entry |
|---|---|---|---|
| `--tp-nav-muted` (muted) inactive label and icon | `--tp-surface` | 4.5 | `{ "muted", "surface" }` (exists) |
| `--tp-nav-text` (text) active label | `--tp-primary-soft` | 4.5 | `{ "text", "primary-soft" }` (exists) |
| `--tp-nav-active-edge` (primary) active icon | `--tp-primary-soft` | 3.0 | `{ "primary", "primary-soft" }` (exists) |
| `--tp-nav-active-edge` (primary) top-edge indicator | `--tp-surface` | 3.0 | `{ "primary", "surface" }` (**added**) |
| `--tp-on-primary` | `--tp-primary`, `--tp-primary-hover` | 4.5 | exist |
| `--tp-on-danger` | `--tp-danger` | 4.5 | exists |
| `--tp-focus` ring | `--tp-surface` | 3.0 | `{ "focus", "surface" }` (exists) |

## 11. Verification map

| Section | Checked by |
|---|---|
| 1, 2, 3 | `QuickNavRenderingTests`, `NavigationCatalogTests`, `NavigationParityTests`, E2E presence, order, targets, and current-tab cases |
| 4 | `ShellLandmarksTests` (names, order), E2E landmark-per-width case, axe scans |
| 5 | `BottomNavStylesTests` (token order and literals), E2E stacking case |
| 6 | `BottomNavStylesTests` (contract sync), `NoRawColorLiteralsTests` |
| 7 | `BottomNavStylesTests` (hooks, breakpoints, consumers, no `!important`), E2E hide-on-focus, bottom-space, and lifted-element cases |
| 8 | `NavMenuShellStateTests`, `QuickNavRenderingTests`, E2E More, crossing, and first-paint cases |
| 9 | `BottomNavStylesTests` (conditions), E2E print, forced-colors, reduced-motion, and 200% text cases |
| 10 | `PaletteContrastTests` |
