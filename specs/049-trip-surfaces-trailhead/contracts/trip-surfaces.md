# Contract: Trip Surfaces (markup deltas, CSS hooks, breakpoints, roles, map, Trips list)

**Feature**: `049-trip-surfaces-trailhead` | Companion to [`contrast-evidence.md`](contrast-evidence.md) (measured ratios). This file records what changes in the DOM and CSS, what must not change, and how each surface behaves at each width. `trip-surfaces.css`, `app.css`, `components.css`, the scoped CSS, `TripDetails.razor`, `TripTimeline.razor`, `TripMap.razor`, `EntryPageHeading.razor`, and `tripMap.js` MUST mirror it; the tests in section 11 fail when they disagree. Rule values are the contract; selectors may be adjusted if a test is updated with it.

## 1. Scope and invariants

- Presentation only. No route, query value (`tab`, `view`, `date`, `edit`, `legId`, `startLocal`), API call, interaction, keyboard behavior, panel, in-place edit, assignment, popup content, timeline step, jump, scroll, share, delete, or print layout changes (FR-001).
- Markup may gain presentation-only wrappers, classes, and attributes; it MUST NOT lose or rename a hook (section 8), reorder focusable controls, or add a focus stop (FR-002). Visual order equals reading and focus order.
- **Tokens**: no token is added or changed. Every color is an existing token; system color keywords appear only inside `@media (forced-colors: active)`.
- **Stylesheet order** is unchanged: `bootstrap.min.css`, `leaflet.css`, `tokens.css`, `bootstrap-bridge.css`, `base.css`, `components.css`, `trip-surfaces.css`, `app.css`, scoped bundle. A rule for a selector that `app.css` already defines is edited there; a new selector goes in `trip-surfaces.css`. `app.css` MUST NOT contain `.ttl-item {`; `trip-surfaces.css` MUST contain exactly one `filter:` declaration (the tile pane).
- **No `!important`** is added. No vendored Bootstrap or Leaflet file is edited.

## 2. Breakpoints

| Width | Applies |
|---|---|
| 575.98px and below | Existing phone rules: tabs share the width (`flex: 1`), header actions stretch, timeline label column 168px (made real by D10), Trips scope links share the width |
| 767.98px and below | Phone: stacked item cards, 44px row actions and controls, map height `clamp(20rem, 65dvh, ...)`, 44px Leaflet controls and popup close, wrapping trip title and breadcrumb under it, 44px toolbar buttons |
| 768px and up | Real table with six columns (min width 43rem), `clamp(30rem, 70vh, 60rem)` map, Leaflet controls at their native 26 or 30px (at least 24px), two-column heading |
| Region 56rem and up (container query on `.tp-itinerary-grouped`) | Table cell side padding steps from `--tp-space-2` to `--tp-space-3` |
| 992px and up | Sidebar rail or expanded (unchanged). At 992px with the expanded sidebar the table region is 643px and may scroll 45px inside its own region (FR-016) |

No script decides any of these. The only script involvement is `tripTimeline.js` reading the computed `--ttl-label-w`, as today.

## 3. Page frame and Overview

### 3.1 Heading

`EntryPageHeading` gains `[Parameter] public bool WrapTitle { get; set; }`. When true the `<header>` also carries `entry-page-heading-wrap`. The DOM shape (`header > .entry-page-intro > h1`, `header > nav[aria-label="Breadcrumb"]`) is unchanged, and `h1` keeps `tabindex="-1"` and `title="@Title"`. `TripDetails` passes `WrapTitle="true"` for the loaded trip; every other page leaves it false.

| Rule (in `EntryPageHeading.razor.css`, layout) | Value |
|---|---|
| `.entry-page-heading-wrap h1` | `white-space: normal; overflow-wrap: anywhere; display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; line-clamp: 2` and no `font-size`: the title keeps the shared heading size so the band matches every other page (changed after 049 shipped: the larger `--tp-text-xl` and `--tp-text-2xl` sizes made this band look oversized) |
| from 768px | no rule (the earlier 2-line and `--tp-text-2xl` override was removed) |
| below 768px | `.entry-page-heading-wrap { grid-template-columns: minmax(0, 1fr); row-gap: 0; padding-block: var(--tp-space-2); padding-inline-start: var(--app-content-gutter, 1.25rem); }` so the breadcrumb sits under the title; the hamburger space is not reserved because the trip page is signed in and 047 hides the hamburger below 768px |
| from 768px to 991.98px | the existing `padding-inline-start: 3.75rem` (hamburger present) stays |

The description stays `.entry-page-subtitle` (wraps in full). Implementation note: `.entry-page-subtitle` gains `min-width: 0; overflow-wrap: anywhere` (for every page that uses the heading) because an 80-character unbroken description overflowed a 360px viewport in the signed-in run. The page keeps the order heading, description, summary card, section tabs, section.

### 3.2 Summary card, counts, access chip

```html
<div class="col-12 col-md">
  <p class="mb-0 trip-travel-dates">Traveling from … to …</p>                         <!-- text unchanged; tabular numerals come from the .trip-travel-dates rule, no tp-num class -->
  <ul class="trip-counts list-unstyled d-print-none" aria-label="Trip size">          <!-- new -->
    <li class="tp-count-chip"><ActionIcon Name="leg" /><span>3 legs</span></li>
    <li class="tp-count-chip"><ActionIcon Name="item" /><span>12 items</span></li>
  </ul>
</div>
```

- The card's row keeps exactly two children; the second keeps `.trip-header-actions` and `col-12 col-md-auto`.
- Text: `N leg` or `N legs`, `N item` or `N items` (`1` singular, `0` and others plural), always shown (zero included). Source: `_trip.Legs.Count`, `_trip.TrackedItems.Count`; no request.
- `.tp-count-chip` (global, `trip-surfaces.css`): `display: inline-flex; align-items: center; gap: var(--tp-space-1); padding: var(--tp-space-1) var(--tp-space-3); border-radius: var(--tp-radius-pill); background: var(--tp-secondary-soft); color: var(--tp-secondary); font-size: var(--tp-text-sm); font-weight: var(--tp-weight-semibold);`. `.trip-counts` (scoped, layout): `display: flex; flex-wrap: wrap; gap: var(--tp-space-2); margin: var(--tp-space-2) 0 0; padding: 0;`.
- `.trip-travel-dates` takes `color: var(--tp-secondary)` and tabular numerals.
- The shared-trip badge (`Shared - Viewer` or `Shared - Collaborator`) keeps its text and `AccessBadgeClass` and gains a leading `<ActionIcon Name="share" />` (decorative, `aria-hidden`).
- No marigold, no new control, no new request.

### 3.3 Tabs, toggle, toolbar, cards

- `nav.nav-tabs.trip-detail-tabs` keeps `aria-label="Trip sections"` and `aria-current="page"` on the active link. Active link gains `box-shadow: inset 0 -3px 0 var(--tp-primary)` (shape cue; `--tp-primary` on `--tp-page` is a tested 3:1 pair). Links stay 44px high and wrap at 320px and 200% text.
- Below 768px, in `TripDetails.razor.css`: the Table/Timeline `btn-group`, the previous and next day buttons, and Jump to date get `min-height: var(--tp-target-min)`; the toolbars wrap (`flex-wrap: wrap`). Header actions are unchanged (already 44px).
- Travel Legs, Updates, and Sharing keep `.card` tokens (radius lg, `--tp-border`, `--tp-shadow-1`); headings stay display face; row gap stays `g-4`. Leg dates, leg cost, and update times use tabular numerals.
- Long text: `.trip-overview .card-body { overflow-wrap: anywhere; }` (exists) and `min-width: 0` on flex children keep 80-character strings inside at 320px.
- Implementation note: `.trip-updates-card-header { flex-wrap: wrap; }` (global, `trip-surfaces.css`) lets the Latest Trip Updates refresh and collapse buttons drop under the title at 320px and 200% text; they were clipped at 393px before (found by the signed-in 320px large-text case). The Updates card's behavior and markup are unchanged.

## 4. Itinerary table

### 4.1 Markup

`TripItineraryTable.razor` does not change. The contract it already satisfies: `role="table"` on each `table.tp-itinerary-table`, `role="rowgroup"` on `thead` and `tbody`, `role="row"` on rows, `role="columnheader"` with `scope="col"` on the six `th`, `role="cell"` with `data-label` (`Title`, `Location`, `Start`, `End`, `Confirmation`, `Cost`) on item cells, `<caption class="visually-hidden">` with the leg title, region `role="region" aria-label="Itinerary table" tabindex="0"`.

### 4.2 From 768px (rules in `app.css` in place; selectors scoped to `.tp-itinerary-grouped`)

| Property | Value |
|---|---|
| Leg card and table minimum width | `min-width: 43rem` (inside `@media (min-width: 768px)`) |
| Column shares (`col.tp-column-*`) | title 22%, location 18%, start 15%, end 15%, confirmation 17%, cost 13%; `table-layout: fixed` stays |
| Header cell | `background: var(--tp-surface); color: var(--tp-text); font-size: var(--tp-text-sm); font-weight: var(--tp-weight-semibold); text-transform: none; letter-spacing: normal; white-space: normal; padding: var(--tp-space-3) var(--tp-space-2)` |
| Body cell | `padding: var(--tp-space-3) var(--tp-space-2); border-bottom: 1px solid var(--tp-border); vertical-align: top; overflow-wrap: break-word` |
| Side padding in a wide region | `@container (min-width: 56rem) { th, td { padding-inline: var(--tp-space-3); } }` |
| Row | `height: 3rem` (minimum); background `var(--tp-surface-raised)`; **no `nth-child` alternate background**; `tr:hover, tr:focus-within { background: var(--tp-hover); }` |
| Numerals | `font-variant-numeric: tabular-nums` on `td:nth-child(3)`, `td:nth-child(4)`, `td:nth-child(6)` and the leg `when`, `cost`, `confirmation` spans; cost cell keeps `font-weight: var(--tp-weight-semibold)` |
| Unassigned rows | unchanged treatment (`--bs-warning-bg-subtle` and `--bs-warning-text-emphasis`, bridged to `--tp-warning-soft` and `--tp-warning`) |
| Region | `overflow-x: auto; overflow-y: hidden`; focus ring `var(--tp-focus)` (replace `var(--bs-primary)`); still `role="region"` and named |

### 4.3 Below 768px (rules in `trip-surfaces.css`, inside the first `@media screen and (max-width: 767.98px)` block)

Keeps 038's `display: block` on `table`, `tbody`, `tr`, `td`, `colgroup { display: none }`, `min-width: 0`, and the clipped `thead`; the empty-cell rule changes (see the Empty cell row). Changes and additions:

| Element | Rule |
|---|---|
| `tbody` | `display: flex; flex-direction: column; gap: var(--tp-space-3); padding: var(--tp-space-3)` |
| `tr` (item card) | `border: 1px solid var(--tp-border); border-radius: var(--tp-radius-md); background: var(--tp-surface-raised); padding: var(--tp-space-3) var(--tp-space-4)`; `tr:hover, tr:focus-within { background: var(--tp-hover) }`; `tr:last-child` keeps its border |
| `tr.tp-itinerary-leg-empty` | same card with `color: var(--tp-muted)`; its `td` has no `data-label` and shows "No items for this leg." |
| `tr.tp-itinerary-item-warning` | card background `var(--tp-warning-soft)`, text `var(--tp-warning)` (as today through the bridge) |
| `td` | `padding: var(--tp-space-1) 0; border: 0; overflow-wrap: anywhere` |
| Title cell (`td:first-child`) | leads, no caption; type icon plus title link as today |
| Filled non-title cell (`td[data-label]:not(:first-child)`) | grid `minmax(5.5rem, 34%) minmax(0, 1fr)`, gap `var(--tp-space-2)` (as today) |
| Caption | `td[data-label]:not(:first-child)::before { content: attr(data-label); content: attr(data-label) / ""; color: var(--tp-muted); font-size: var(--tp-text-sm); font-weight: var(--tp-weight-semibold); }`. The plain declaration first is the fallback; the second gives the caption empty alternative text |
| Empty cell | `td[data-label]:not(:first-child):empty { display: block; padding: 0; }` and `td[data-label]:not(:first-child):empty::before { content: none; }`, placed after the grid rule. The cell takes no space and shows no lone caption but **stays in the accessibility tree**, so the cells that follow keep their column-header association (038's `display: none` removed the node and shifted later cells under the wrong header) |
| Targets | `.tp-itinerary-title-action, .tp-itinerary-row-add, .tp-itinerary-leg-toggle { min-height: var(--tp-target-min) }`; icon-only controls `min-width: var(--tp-target-min)`; `.tp-itinerary-assign .form-select, .tp-itinerary-assign .btn { min-height: var(--tp-target-min) }` |
| Numerals | tabular on Start, End, Cost values |

### 4.4 Roles, announcement, and the tree check (FR-014)

- The roles listed in 4.1 stay in the markup; `display: block` cannot remove an explicit role, so the accessibility tree at 360px is one `table`, one `rowgroup` for the (clipped, still exposed) header, six `columnheader`, one `rowgroup` for the body, and per item one `row` with six `cell`, including cells that are empty and invisible (they stay in the tree so the column order, and the header each later cell is read under, never shifts).
- Stacked captions are generated content with empty alternative text, so a cell's accessible name is its value and the column header is the only announcement of its column.
- Verification: `GetByRole` counts at 360px, including a row whose Location is empty (six cells, the Start cell is still the third); `Accessibility.getFullAXTree` over CDP in the harness, asserting no cell name starts with its own `data-label`; axe at 360px and 1280px in both themes with no new exclusion.

## 5. Timeline

### 5.1 Markup deltas (`TripTimeline.razor`)

- Remove `--ttl-label-w:@(LabelWidthPx)px;` from the `.ttl` inline style and the `LabelWidthPx` constant (D10); the inline style keeps `--ttl-slot-w:26px`. `grid-template-columns: var(--ttl-label-w) @(TrackWidthPx)px;` stays.
- Add `private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);` and use it in `TodayInRange` and `GoToTodayAsync`.
- In the day loop, when `TodayInRange && date == Today`: `.ttl-day` gets `aria-current="date"` and the label span gets a trailing marker:

```html
<div class="ttl-day" aria-current="date" style="width:…px">
  <span class="ttl-day-label">Mon 7/13 <span class="ttl-today d-print-none">Today</span></span>
</div>
```

  `.ttl-day-label` stays the first child of `.ttl-day`. Outside the range no marker and no attribute.
- Everything else (ids, items, lanes, `data-tp-*`, `title`, hidden text) is unchanged. Geometry constants are unchanged: slot 26px, `SlotsPerDay` 48, lane height 1.6rem, gap .3rem, pad .35rem, bottom buffer 1.4rem.

### 5.2 Geometry invariants

Item `left`, `width`, `top`, the lane `min-height`, the day width (`48 x 26 = 1248px`), and the track width MUST be identical before and after for the same data. Only typography, color, border, radius, and non-positional spacing change. `--ttl-item-h: 1.6rem` stays (chips stay at least 24px high).

### 5.3 Rules

| Surface | Rule |
|---|---|
| Frame | `.ttl-scroll` keeps `overflow-x: auto`, border and radius tokens; horizontal scroll stays inside the frame |
| Lines | `--ttl-line: var(--tp-border)` for hour lines and row dividers; new `--ttl-line-day: var(--tp-border-strong)` for day boundaries (`.ttl-day`, `.ttl-lane-hour-dayend`) and the sticky column edge, so hour lines are softer than day lines |
| Day header | `.ttl-day`: `background: var(--tp-surface)`, `color: var(--tp-text)`, `font-size: var(--tp-text-sm)`, `font-weight: var(--tp-weight-bold)` |
| Hour labels | `.ttl-hour`: `color: var(--tp-muted)`, `font-size: var(--tp-text-xs)`, `font-weight: var(--tp-weight-regular)`; the day header is visibly stronger than the hour labels |
| Corner and sticky labels | tokens only; `.ttl-leg-label` hover `--tp-primary-soft`; label column 220px, and 168px at 576px and below |
| Leg band | unchanged tokens (`--tp-timeline-band`, `-border`, `-inner`) |
| Add leg, Add item | `.ttl-leg-add`: border `--tp-border-strong`, text `--tp-link`, hover `--tp-primary-soft`, focus ring `--tp-focus`; below 768px `min-height: var(--tp-target-min)` |
| Chip | see 5.4 |
| Today | see 5.5 |

### 5.4 Chip (`trip-surfaces.css`, `.ttl-item` block stays first; the existing tests read it)

```css
.ttl-item {
    /* unchanged geometry: position, top, height: var(--ttl-item-h, 1.6rem), z-index, overflow, display */
    border: 1px solid var(--tp-muted);                       /* the boundary: >= 3:1 on lane and band, all 16 swatches */
    border-inline-start: 4px solid var(--tp-item, var(--tp-item-slate));
    border-radius: var(--tp-radius-sm);
    background: var(--tp-item-bg, var(--tp-item-slate-chip));
    color: var(--tp-text);
    padding: .15rem .4rem;
}
.ttl-item:hover { border-color: var(--tp-text); border-inline-start-color: var(--tp-item, var(--tp-item-slate)); }
.ttl-item:focus-visible {
    border-color: var(--tp-text); border-inline-start-color: var(--tp-item, var(--tp-item-slate));
    outline: var(--tp-focus-width) solid var(--tp-focus);
    outline-offset: calc(-1 * var(--tp-focus-width));         /* inside the chip, never clipped by the scroll frame */
    z-index: 2;
}
.ttl-item.is-outside { outline: 2px dashed var(--tp-warning); outline-offset: -2px; }   /* focus ring above replaces it while focused */
.ttl-item-outside-icon { color: var(--tp-warning); font-size: var(--tp-text-sm); }
```

- `.ttl-item-title` (in `app.css`, edited in place): `font-size: var(--tp-text-xs); font-weight: var(--tp-weight-semibold); white-space: nowrap; min-width: 0` plus the existing `text-truncate` class gives the single-line ellipsis; the `title` attribute is unchanged.
- `.ttl-item-type-icon`: remove `opacity: .95`; `font-size: var(--tp-text-sm)`; color follows `currentColor`.
- No `filter` on hover, focus, or any state. Hover, focus, and (not present today) selected states use a border and the ring, never color alone or brightness.
- Outside-leg and unassigned chips keep the warning icon, the hidden "(outside leg range)" text, and the dashed outline.
- The sixteen `.tp-item-<color>` classes and their values are untouched (pinned by `EveryItemColor_HasAChipClass_ThatMapsToItsTokens`).

### 5.5 Today marker

```css
.ttl-today {
    display: inline-flex; align-items: center; gap: var(--tp-space-1);
    margin-inline-start: var(--tp-space-2);
    padding: 0 var(--tp-space-2);
    border-radius: var(--tp-radius-pill);
    background: var(--tp-primary); color: var(--tp-on-primary);
    font-size: var(--tp-text-xs); font-weight: var(--tp-weight-semibold);
}
.ttl-today::before { content: ""; width: .5em; height: .5em; border-radius: var(--tp-radius-pill); background: currentColor; }  /* the shape */
.ttl-day[aria-current="date"] { background: var(--tp-primary-soft); }
@media (forced-colors: active) { .ttl-today { forced-color-adjust: none; background: Highlight; color: HighlightText; } }
@media print { .ttl-today { display: none; } }
```

## 6. Map

### 6.1 Markup deltas

- `TripMap.razor`: the canvas becomes `<div class="tp-map-canvas tp-trip-map" @ref="_mapElement" aria-label="Map of trip locations"></div>`. Nothing else changes; the section keeps `aria-label="Trip map"`, the Refresh button keeps its name, and the loading (`role="status"`), failed (`role="alert"`), and no-locations (`role="status"`) states keep their text and roles.
- `FavoritePlaceMapModal` keeps `class="tp-map-canvas"` only.

### 6.2 Frame and heights

| Rule | Value |
|---|---|
| `.tp-map-canvas` (`app.css`, in place) | `width: 100%; border: 1px solid var(--tp-border); border-radius: var(--tp-radius-md); height: 70vh; min-height: 320px` (the base, shared with the Favorites modal) |
| `.tp-map-canvas.tp-trip-map`, below 768px | `height: clamp(20rem, 65vh, calc(100vh - var(--tp-bottom-nav-offset))); height: clamp(20rem, 65dvh, calc(100dvh - var(--tp-bottom-nav-offset)));` (the `vh` line is the fallback). `clamp` lets the minimum win when the viewport is shorter than 20rem plus the bar; the offset is `0px` when the bar is absent |
| `.tp-map-canvas.tp-trip-map`, from 768px | `height: clamp(30rem, 70vh, 60rem)` (560px at 1280x800, at least 480px) |
| Clip | Leaflet's `overflow: hidden` clips panes to the radius |
| Card | `.card.shadow-sm.tp-static` unchanged; the bridge gives `--tp-radius-lg`, `--tp-border`, `--tp-shadow-1` |

### 6.3 Stacking

`.leaflet-container { isolation: isolate; }` (global, `trip-surfaces.css`). The map and every pane and control of it paint inside their own context at the page's base level, below the sticky header (`--tp-z-topbar` 990), the sidebar (`--tp-z-sidebar` 1000), the bottom bar (`--tp-z-bottom-nav` 1010), notices (`--tp-z-toast`), the drawer (`--tp-z-drawer`), the chat button (1040), Bootstrap dropdowns (1000), and dialogs (top layer). No `z-index` or fixed offset is added to the map. The 047 content bottom space (`.app-content { padding-bottom: calc(1.25rem + var(--tp-bottom-nav-offset)) }`) already keeps the map frame, the table, the timeline, and the Sharing card clear of the bar.

### 6.4 Controls, popup, attribution

| Surface | Rule |
|---|---|
| Zoom buttons | existing token rules (`--tp-surface-raised`, `--tp-text`, `--tp-border-strong`, `--tp-hover`, `--tp-disabled-text`); `:focus-visible { outline: var(--tp-focus-width) solid var(--tp-focus); outline-offset: calc(-1 * var(--tp-focus-width)); }`; below 768px `.leaflet-container .leaflet-bar a { width: var(--tp-target-min); height: var(--tp-target-min); line-height: var(--tp-target-min); }` |
| Popup surface | `--tp-surface-overlay`, `--tp-text`, `--tp-shadow-overlay` (existing); `.leaflet-popup-content { font-size: var(--tp-text-sm); }` |
| Popup close | `--tp-muted` (existing); below 768px 44px by 44px with `line-height: var(--tp-target-min)`, and `.leaflet-popup-content { margin-inline-end: 3rem; }` so text clears it |
| Popup width | `.leaflet-popup-content { max-width: min(18.75rem, calc(100vw - 6rem)); }` so it fits a 320px map |
| "Open item" link | `.tp-map-popup a` keeps `btn btn-sm btn-link` classes and text; below 768px `display: inline-flex; align-items: center; min-height: var(--tp-target-min);` |
| Attribution | unchanged text, link, and backing; `--tp-muted` text and `--tp-link` link, at least 4.5:1 over any tile (evidence section 6) |
| Tile filter | unchanged: `--tp-map-tile-filter` per resolved theme in `tokens.css`, applied only to `.leaflet-tile-pane`; no new provider, dependency, or tile request; vendored Leaflet byte-identical |

### 6.5 Marker (`tripMap.js` and `trip-surfaces.css`)

```js
const icon = L.divIcon({
    className: 'tp-map-marker',
    html: '<span class="tp-map-pin"></span>',        // constant string; no data
    iconSize: [44, 44], iconAnchor: [22, 44], popupAnchor: [0, -40]
});
const marker = L.marker([point.latitude, point.longitude], { icon }).addTo(map);
// same accessible name as the old image alt; set when Leaflet adds the element (it only exists once the map has a view)
marker.on('add', () => marker.getElement()?.setAttribute('aria-label', 'Marker'));
```

```css
.leaflet-marker-icon.tp-map-marker { background: none; border: 0; }
.tp-map-marker:focus-visible { outline: var(--tp-focus-width) solid var(--tp-focus); outline-offset: calc(-1 * var(--tp-focus-width)); }
.tp-map-pin {
    position: absolute; inset-inline-start: 50%; inset-block-end: .36rem;   /* tuned (.6rem in the first draft): the rotated tip meets the anchor, the bottom-center of the 44px box */
    width: 1.75rem; height: 1.75rem; margin-inline-start: -.875rem;
    border: 3px solid var(--tp-surface-raised);
    border-radius: var(--tp-radius-pill) var(--tp-radius-pill) var(--tp-radius-pill) 0;
    background: var(--tp-primary);
    box-shadow: var(--tp-shadow-1);
    transform: rotate(-45deg);
}
.tp-map-pin::after { content: ""; position: absolute; inset: 50% auto auto 50%; width: .5rem; height: .5rem; margin: -.25rem 0 0 -.25rem; border-radius: var(--tp-radius-pill); background: var(--tp-on-primary); }
@media (forced-colors: active) { .tp-map-pin { forced-color-adjust: none; background: Highlight; border-color: CanvasText; } .tp-map-pin::after { background: HighlightText; } }
```

(The exact `inset-block-end` is tuned so the rotated tip lands on the anchor; the harness asserts the tip within 1px of the projected coordinate.)

- Same coordinates; same popup (`bindPopup` content unchanged, opens on click and Enter); same focusability (`tabindex="0"`, `role="button"` set by Leaflet because `keyboard` is on); same accessible name ("Marker"). **Space does not open the popup today and does not after** (open question 1).
- Activatable area: the 44px box at every width (at least 44px below 768px, at least 24px above).
- Fill `--tp-primary`, ring `--tp-surface-raised` (3:1 or better, evidence section 5), dot `--tp-on-primary`. No route lines, clustering, or other marker logic. Not inverted in Night (the filter is on the tile pane only).
- Marker and control rules are global: the Favorites place modal map gets them too; its canvas height rule is unchanged.

### 6.6 Keyboard and states

Tab enters the map container (`tabindex="0"` from Leaflet), the zoom controls, then the markers, and leaves with Tab or Shift+Tab; nothing is trapped. A map shown after being hidden sizes correctly through the existing `ResizeObserver` and `invalidateSize`. Refresh behaves as before.

## 7. Trips list (FR-036)

| File | Rule |
|---|---|
| `TripsIndex.razor.css` | `.trips-scope-switch { flex-wrap: wrap; }` and `.trips-scope-switch .btn { min-width: 0; padding-inline: var(--tp-space-3); overflow-wrap: anywhere; }`; `@media (min-width: 576px) { .trips-scope-switch .btn { padding-inline: 1.25rem; } }` restores today's look; the existing `@media (max-width: 575.98px)` block keeps `display: flex; width: 100%` and `flex: 1 1 0; justify-content: center`, with `flex-basis: 8rem` so the links stack when they cannot share the row. Min height stays 2.75rem |
| `components.css` (beside the `.trip-card` rules) | `.trip-card .badge { white-space: normal; text-align: start; overflow-wrap: anywhere; }` and the badge group `min-width: 0` |
| Unchanged | `.trip-card-name` single-line ellipsis, `.trip-card-description` two-line clamp with `overflow-wrap: anywhere`, the filter row (measured clean at 320px and 200% text), `aria-current="page"` and the `btn-primary` fill on the current scope link |

Root cause, measured: the switch's links cannot shrink below longest-word-plus-padding (327px of content in a 272px box at 200% text) and badge labels are `nowrap` (a label wider than the 206px card body). Both are fixed. At 768px and wider the list looks and behaves as before.

## 8. Hooks that MUST survive

Ids: `item-<guid>`, `leg-<guid>`, `unassigned-items`, `tp-table-add-leg`, `tp-table-edit-leg-<guid>`, `tp-table-edit-item-<guid>`, `tp-table-add-item-<guid>`, `leg-items-<guid>`, `assign-leg-<suffix>-<guid>`, `blazor-error-ui`. Test ids: `trip-add-menu`, `trip-more-menu`, `trip-scope-switch`, `unassigned-list`, `unassigned-item`, `unassigned-leg-select`, `unassigned-assign`, `unassigned-no-leg`, `unassigned-error`, `leg-mode`, `leg-confirmation`, `leg-travel-cost`, `trip-editor-panel`, `trip-delete-confirm`. Data attributes: `data-tp-edit`, `data-tp-leg`, `data-tp-start`, `data-tp-origin`, `data-tp-slot-px`, `data-tp-slot-minutes`, `data-label`. Accessible names and landmarks: `Trip sections`, `Itinerary view`, `Step timeline by day`, `Go to previous day`, `Go to next day`, `Jump to date in the trip`, `Itinerary table`, `Trip details`, `Trip overview`, `Trip map`, `Map of trip locations`, `Refresh map`, `Add leg to trip`, `Add item to <leg>`, `Edit leg <title>`, `Edit item <title>`, `Toggle items for <leg>`, `Trip scope`, `Trips pages`. Classes the existing tests and scripts read: `.ttl`, `.ttl-scroll`, `.ttl-day`, `.ttl-day-label` (first child of `.ttl-day`), `.ttl-leg-count`, `.ttl-item`, `.ttl-item-title`, `.ttl-item-type-icon`, `.ttl-item-outside-icon`, `.ttl-lane`, `.ttl-leg-band`, `.tp-itinerary-table-region`, `.tp-itinerary-grouped`, `.tp-itinerary-item`, `.trip-summary-card`, `.trip-travel-dates`, `.trip-header-actions`, `.trip-detail-tabs`, `.trip-overview`, `.trip-legs-card`, `.trip-leg-list`, `.tp-map-canvas`, `.leaflet-marker-icon`. Visible text: every string the page shows today.

## 9. Forced colors, reduced motion, print

- **Forced colors** (`@media (forced-colors: active)`): stacked cards and table rows keep a `1px solid CanvasText` boundary; chips keep their 1px border and 4px edge (borders survive); the Today pill and the marker use `Highlight`, `HighlightText`, and `CanvasText` with `forced-color-adjust: none`; the map frame, controls, popup, and count chips keep borders (`CanvasText`); focus and current states use `Highlight` through the global rule, and the active tab keeps its border and the inset edge.
- **Reduced motion**: no animation is added. Any new transition (row hover tint) is declared inside `@media (prefers-reduced-motion: no-preference)` with `--tp-duration-*`; under `reduce` the tokens are already 1ms.
- **Print**: the stacked block is `@media screen`; desktop table rules are scoped to `.tp-itinerary-grouped`; `.ttl-today` and the counts are `d-print-none`; Leaflet and the timeline are not in the print route; the existing `@media print` blocks and `tp-print-*` rules are not edited. The print route and the browser print output are unchanged.

## 10. Tokens used (no additions)

Color: `--tp-page`, `--tp-surface`, `--tp-surface-raised`, `--tp-surface-overlay`, `--tp-text`, `--tp-muted`, `--tp-border`, `--tp-border-strong`, `--tp-primary`, `--tp-primary-soft`, `--tp-on-primary`, `--tp-link`, `--tp-secondary`, `--tp-secondary-soft`, `--tp-warning`, `--tp-warning-soft`, `--tp-hover`, `--tp-focus`, `--tp-disabled-text`, `--tp-item-*` and `--tp-timeline-band*` (unchanged). Size: `--tp-text-xs`, `-sm`, `-xl`, `-2xl`, `--tp-space-1` to `-4`, `--tp-radius-sm`, `-md`, `-pill`, `--tp-target-min`, `--tp-focus-width`, `--tp-weight-*`, `--tp-bottom-nav-offset`, `--tp-shadow-1`, `--tp-shadow-overlay`, `--tp-map-tile-filter`. Component aliases (not tokens): `--ttl-line`, `--ttl-line-day`.

## 11. Verification map

| Rule area | Test |
|---|---|
| Hooks, counts, chip, heading class, label width, Today marker, map class | `TripSurfaceHooksTests`, `TripOverviewCountsTests`, `TripTimelineTodayMarkerTests` (bUnit) |
| Table rules, stacked block, alt-text captions, targets | `TripSurfacesTrailheadStylesTests`, `TripSurfaceStylesTests` (updated), harness tree check |
| Chip contrast (tokens), attribution, Today, marker | `TimelineChipContrastTests`, `PaletteContrastTests` (two added pairs) |
| Chip contrast (cascade), stacked tree, map frame, controls, popup, marker tip, stacking | `TripSurfacesHarnessTests` (both themes) |
| Real sections at 320, 360, 768, 1280, heights, Tab pass-through, bar layering, reflow, Trips list, print, scans | `TripSurfacesFlowTests` (signed in) |
| Behavior parity | The existing suites, unedited (plan table) |
