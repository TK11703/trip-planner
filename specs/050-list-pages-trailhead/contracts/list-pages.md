# Contract: List Pages (markup deltas, CSS hooks, tokens, breakpoints, stacked-table ARIA, sticky toolbar, Inbox cards, filter sizing)

**Feature**: `050-list-pages-trailhead` | Measured evidence is in [`../research.md`](../research.md). This file records what changes in the DOM and CSS of the Trips list, Favorites, Inbox drafts, and Inbox history, what must not change, and how each surface behaves at each width. `list-pages.css`, `App.razor`, the four pages, `TripsIndex.razor.css`, `Favorites.razor.css`, and `DraftReviewCard.razor.css` MUST mirror it; the tests in section 11 fail when they disagree. Rule values are the contract; selectors may be adjusted if a test is updated with them.

## 1. Scope and invariants

- Presentation only. No route, query value (`q`, `from`, `to`, `scope`, `page`, `pageSize`, `returnUrl`), API call or its count, filter, sort order, paging, selection, bulk delete, map dialog, import, refresh, leg choice, confirm, bulk add, discard, edit, re-process, dialog, notice, or focus behavior changes (FR-001). The Trips list has no sort control and Favorites has no export; neither is added.
- Markup may gain presentation-only wrappers, classes, roles, `data-*` attributes, and decorative icons (section 8 lists all of them). It MUST NOT lose or rename a hook (section 9), reorder focusable controls, add a focus stop, or change text (FR-002). Visual order equals reading and focus order: no CSS `order`, no `flex-direction: *-reverse`, no `grid-row` reordering.
- **Not changed**: `TripCard.razor`, `DraftReviewCard.razor`, `NoTripsEmptyState.razor`, `PublicContentFallback.razor`, `EntryPageHeading.*`, `ConfirmDialog`, `FavoritePlaceMapModal`, `tokens.css`, `bootstrap-bridge.css`, `base.css`, `components.css`, `app.css`, `trip-surfaces.css`, `dashboard.css`, every vendored file.
- **Tokens**: no token is added or changed. Every color is an existing token (system color keywords appear only inside `forced-colors`).
- **Stylesheet order**: `bootstrap.min.css`, `leaflet.css`, `tokens.css`, `bootstrap-bridge.css`, `base.css`, `components.css`, `trip-surfaces.css`, `dashboard.css`, **`list-pages.css`**, `app.css`, scoped bundle. `list-pages.css` is new and sits directly after `dashboard.css` (resolved, owner-approved 2026-12-21).
- **`!important`**: exactly one, in `list-pages.css`, with a same-line reason (section 6.1). `trip-surfaces.css` and `components.css` stay free of it.
- **Screen only (FR-044)**: every top-level rule in `list-pages.css` is inside `@media screen { … }`; appearance-changing scoped rules are inside `@media screen`; icons added to markup carry `d-print-none`.
- **Scoping (FR-004)**: no selector reaches an out-of-scope page. Page hooks are `.trips-grid`, `.trips-pager`, `.trips-filter-card`, `.trips-scope-switch`, `.favorites-page`, `.favorites-card`, `.favorites-table`, `.favorites-tabs`, `.inbox-drafts-page`, `.inbox-history-page`, `.inbox-history-table`, `.draft-group`, `.draft-review-card`, and `.tp-list-state` (which only the four pages use). Rules that need the shared classes (`.trip-card`, `.tp-table-card`, `.card`) are always prefixed by a page hook.

## 2. Breakpoints

| Width | Applies |
|---|---|
| 575.98px and below | Draft actions fill the card width; the scope switch links share the width (049); the Favorites tab strip wraps |
| 767.98px and below | **Stacked cards** for Favorites and History (same query as 049: `@media screen and (max-width: 767.98px)`); frames transparent; the Favorites toolbar scrolls with the page; the 16px field font in the Trips filter (existing) |
| 768px and up | Real tables with the same five columns; the table region is the raised card; the Favorites toolbar is sticky; Trips grid 2 columns (Bootstrap `col-md-6`); filter fields 44px |
| 768px to 991.98px | The Favorites toolbar starts 3.75rem in from the card edge to clear the fixed hamburger |
| 992px and up | Trips grid 3 columns (`col-lg-4`); the filter form is one row with the date columns at least 8.5rem wide; sidebar rail or expanded (unchanged) |

No script decides any of these.

## 3. Page frame and spacing (all four pages)

- Header: `EntryPageHeading` as today. Title 18px on one line, band at least 64px, breadcrumb and subtitle unchanged; no page passes `WrapTitle` (FR-005, SC-012). Measured identical before and after.
- Blocks stack with at least `--tp-space-4` between them below 768px and `--tp-space-5` from 768px; cards pad at least `--tp-space-4`; gaps inside card grids use `--tp-space-3`. All values are `--tp-space-*`.
- The bottom bar clearance is the existing `.app-content` bottom space (81px at 360 in this layout); no fixed offset is added (FR-010).
- Surfaces: raised fill `--tp-surface-raised`, `1px solid --tp-border`, `--tp-radius-lg`, `--tp-shadow-1`. No card sits inside a card (FR-007): frames are flattened (section 3.1).

### 3.1 Frame flattening (CSS only, markup untouched)

| Selector | Rule |
|---|---|
| `.favorites-card.tp-table-card`, `.inbox-history-page > .card.tp-table-card`, `.inbox-drafts-page > .card.tp-table-card` | `border: 0; border-radius: 0; box-shadow: none; background: transparent;` |
| their `> .card-header` | `background: transparent; border: 0; border-radius: 0; padding-inline: 0;` (Favorites: see 6.3; Drafts and History: toolbar on the page background, `padding-block: 0 var(--tp-space-3)`) |
| their `> .card-body` | `overflow: visible; border-radius: 0;` (Drafts: `padding: 0 !important; /* beats Bootstrap's !important .p-3 utility */`, the only `!important`) |
| from 768px, `.favorites-card .table-responsive`, `.inbox-history-page .table-responsive` | the table card: `background: var(--tp-surface-raised); border: 1px solid var(--tp-border); border-radius: var(--tp-radius-lg); box-shadow: var(--tp-shadow-1);` (Bootstrap's `overflow-x: auto` stays and clips the corners; the tables never scroll, section 6.4) |
| below 768px, `.table-responsive` on both pages | `overflow: visible; background: none; border: 0; box-shadow: none;` |

`.favorites-card.tp-table-card > .card-header > .row { --bs-gutter-x: 0; }`: the flat header has no inline padding, so Bootstrap's `.row.g-2` negative margins would overhang the card by 4px on each side (shipped deviation; content is flush with the card edge).

`components.css` `.tp-table-card` stays exactly as is (Notifications uses it).

## 4. Shared state pattern: `tp-list-state`

```html
<!-- Shared empty / no-match / loading / failure / filter-error state -->
<div class="alert alert-info d-flex align-items-center gap-2 tp-list-state tp-list-state-info" role="status">
  <ActionIcon Name="info" CssClass="flex-shrink-0 d-print-none" />
  <span>No trips have been shared with you yet.</span>
</div>
```

| Selector | Rule |
|---|---|
| `.tp-list-state` | `display: flex; align-items: flex-start; gap: var(--tp-space-3); padding: var(--tp-space-4); margin: 0 0 var(--tp-space-4); background: var(--tp-surface-raised); border: var(--tp-border-width) solid var(--tp-border); border-radius: var(--tp-radius-lg); box-shadow: var(--tp-shadow-1); color: var(--tp-text); min-inline-size: 0; overflow-wrap: anywhere;` |
| `.tp-list-state > svg:first-child` | `flex: 0 0 auto; font-size: var(--tp-text-lg); margin-block-start: .125rem; color: var(--tp-info);` |
| `.tp-list-state-warning > svg:first-child` | `color: var(--tp-warning);` |
| `.tp-list-state-stack` | `flex-direction: column; align-items: center; text-align: center;` (Favorites first-run; its vertical padding comes from the existing `py-4` utility, 1.5rem) |
| `.tp-list-state .btn` | `display: inline-flex; align-items: center; justify-content: center; min-height: var(--tp-target-min);` (first-run action, 44px) |
| `.tp-list-state > .alert` | `flex: 1 1 auto; min-width: 0; margin: 0; padding: 0; border: 0; background: transparent; color: inherit;` (host form around `PublicContentFallback`) |
| `.tp-list-state a:not(.btn)` | `color: var(--tp-link); min-height: 1.5rem;` (24px plain-link target) |

Where it is applied (existing copy, roles, and actions kept):

| Page | State | Element and added hooks | Icon |
|---|---|---|---|
| Trips | loading | `div.text-secondary` + `tp-list-state tp-list-state-info` (no role, as today) | `refresh` |
| Trips | load failure | `<div class="tp-list-state tp-list-state-warning">` around `PublicContentFallback` (host form) | `warning` |
| Trips | invalid filter | `div.text-secondary[role=status]` + `tp-list-state tp-list-state-info` | `info` |
| Trips | Shared empty, no match | the two `.alert.alert-info[role=status]` + `tp-list-state tp-list-state-info` | `info` (Shared already has one; no match gains one) |
| Trips | first run | `NoTripsEmptyState` unchanged (dashed illustrated card, `btn-lg`, tips) | existing globe |
| Favorites | loading | `p.text-secondary[role=status]` + classes | `refresh` |
| Favorites | load failure | `.alert.alert-warning[role=alert]` + `tp-list-state tp-list-state-warning` | `warning` |
| Favorites | empty (first run) | `.favorites-card-section.py-4.text-center` + `tp-list-state tp-list-state-stack`; the `h2`, copy, and `#favorite-add-empty` stay (the button is 44px or more by section 6) | `favorite` |
| Favorites | no match | `p.favorites-card-section.text-secondary.text-center[role=status]` + `tp-list-state tp-list-state-info` | `info` |
| Favorites | saved or removed notice | `.alert.alert-success.alert-dismissible[role=status]` keeps its own alert styling and icon; its dismiss button is 44x44 (section 6.2) | existing `success` |
| Drafts | loading, load failure, empty | the three existing blocks + classes (the empty one already has `info` and the "See processed emails" link) | `refresh`, `warning`, existing `info` |
| History | loading, load failure, empty | the three existing blocks + classes (the `p-3` wrappers stay) | `refresh`, `warning`, `info` |

Every added icon has `CssClass="flex-shrink-0 d-print-none"`. Roles stay exactly as listed in section 9.

## 5. Trips list (`/trips`)

### 5.1 Markup deltas (`TripsIndex.razor`)

- `div.row.g-3.mb-3` also carries `trips-grid`.
- Pager `nav[aria-label="Trips pages"]` also carries `trips-pager`.
- State blocks and icons per section 4.
- Everything else (scope switch, filter form, `TripCard`, `NoTripsEmptyState`, `MotivationalTravelFactList`, `col-md-6 col-lg-4`) is unchanged.

### 5.2 Rules (`list-pages.css`, scoped to the hooks)

| Surface | Rule |
|---|---|
| Grid gap | `.trips-grid { --bs-gutter-x: var(--tp-space-3); --bs-gutter-y: var(--tp-space-3); }`. Columns stay `col-md-6 col-lg-4` (1 / 2 / 3), cards `h-100` (equal heights per row) |
| Card name | `.trips-grid .trip-card-name { display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; line-clamp: 2; overflow: hidden; overflow-wrap: anywhere; white-space: normal; }` (full name stays in `title`); display face and 20px size already apply (`h3.h5`) |
| Dates | `.trips-grid .trip-card-name + p { font-variant-numeric: tabular-nums; }` |
| Description | unchanged (`app.css`: two-line clamp, `height: 3em`, "No description yet." muted italic) |
| Badges | unchanged (`components.css`: wrap, `overflow-wrap: anywhere`); the item-count, Owned, Shared, Collaborator, and Viewer badges keep their text |
| Hover and focus | unchanged and verified: border tint on `:hover` and `:focus-visible` (`components.css`), the global 046 ring (`base.css`, 2px with 2px offset, not clipped because `.row` and `.col-*` have no `overflow`), lift only under `prefers-reduced-motion: no-preference` |
| Pager | `.trips-pager .btn { min-height: var(--tp-target-min); display: inline-flex; align-items: center; }`; `.trips-pager .btn.disabled { opacity: 1; background: var(--tp-surface); color: var(--tp-disabled-text); border-color: var(--tp-border); border-style: dashed; }` (shape cue) |
| Tips under the list | not restyled: the tiles already use the surface and radius tokens (FR-022 verified, not changed) |

No state label is shown on the card (spec clarification). The dashboard rail rules (`.dash-rail-item …`) and `.trip-card` rules in `components.css` and `app.css` are not edited.

### 5.3 Scope switch (unchanged, verified)

`TripsIndex.razor.css` already has the 049 rules: `flex-wrap`, `min-height: 2.75rem`, shared width below 576px, wrapping labels, `aria-current="page"` plus the filled `btn-primary` style. Measured 44px high and 168.5px wide each at 360, 88px high at 200% text. The literal `2.75rem` stays (not touched by this feature).

### 5.4 Filter form (`TripsIndex.razor.css`, layout only)

| Rule | Value |
|---|---|
| Heights, all widths | `.trips-filter-card .form-control, .trips-filter-card .form-select { min-height: var(--tp-target-min); }` (moved out of the `max-width: 767.98px` block; replaces the literal `2.75rem` there). The `form-control-sm` class stays (tests read it) |
| Below 768px | unchanged: 16px font, padding `.375rem .75rem`, date placeholder at `left: .75rem`, Apply and Clear 44x44 |
| From 768px | fields keep their 14px (`form-control-sm`) font and gain the 44px height; the overlaid placeholder (`.trips-filter-placeholder`) stays vertically centered and `pointer-events: none`, `aria-hidden` |
| From 992px | `.trips-filter-card .col-lg-2 { width: max(16.66666667%, 8.5rem); }` so a date value (about 115px of content at 14px) is never clipped; the form stays on one row |
| Buttons | Apply and Clear unchanged in form (icon-only, accessible names, `title`s), 44x44 |
| Layout rules | search on its own row below 992px; the two dates side by side at half width each at every width; buttons after them; one row from 992px (all as today) |
| Placeholder color | `--tp-muted` on `--tp-surface-raised` (existing `var(--bs-secondary-color)` bridged), 4.5:1 |

The filter card keeps `.card` styling (radius lg, border, shadow 1); no new rule.

## 6. Favorites (`/favorites`)

### 6.1 `!important`

The only `!important` in `list-pages.css` is for Drafts (section 3.1). Favorites needs none.

### 6.2 Tabs, toolbar controls, notice

| Surface | Rule |
|---|---|
| `.favorites-tabs .nav-link` | `display: inline-flex; align-items: center; gap: var(--tp-space-1); min-height: var(--tp-target-min);` (the Bootstrap `.nav` already wraps) |
| Current tab | `.favorites-tabs .nav-link[aria-current="page"] { box-shadow: inset 0 -3px 0 var(--tp-primary); }` in addition to the active tab's bordered, semibold treatment; forced colors: `border-bottom: 3px solid Highlight` |
| Badges | unchanged (`favorite-count-badge`, `favorite-import-badge`, `favorite-import-processing`, `favorite-import-failed-badge` keep their text and accessible names) |
| Search | `#favorite-search { min-height: var(--tp-target-min); }` |
| New, Delete | unchanged (44px by the icon rule); Delete keeps its disabled state and `(N)` count |
| Notice dismiss | `.favorites-card .btn-close { min-width: var(--tp-target-min); min-height: var(--tp-target-min); }` (the `.alert-dismissible` padding already reserves room) |
| Empty first-run button | `#favorite-add-empty` is `btn btn-primary`, 44px or more through the `.tp-list-state .btn` rule (section 4) |

### 6.3 Sticky toolbar (`Favorites.razor.css`, layout only)

```css
@media screen {
  .favorites-card > .card-header { padding-block: var(--tp-space-2); }
}
@media screen and (min-width: 768px) {
  .favorites-card > .card-header {
    position: sticky;
    top: 0;
    z-index: var(--tp-z-sticky);
    background: var(--tp-page);
  }
}
@media screen and (min-width: 768px) and (max-width: 991.98px) {
  .favorites-card > .card-header { padding-inline-start: 3.75rem; }
}
```

- `top: 0` because no page chrome is sticky at any width (measured); `--tp-z-sticky` (900) is below the top bar, sidebar, bottom bar, banner, drawer, and toast layers, so it never paints above chrome, notices, or dialogs. No literal `z-index` and no `3.5rem`.
- Below 768px it is `position: static` (the toolbar scrolls with the page).
- The 3.75rem inset (768 to 991.98px) matches the inset `EntryPageHeading` reserves for the fixed hamburger; measured search start 81px against a hamburger edge at 52px.
- The fill is the page background so rows scroll under an opaque band; the surface of the toolbar's controls (search field, buttons) is their own.
- The existing `.favorites-card-section { padding: … }` rule is replaced by `margin-block-end: var(--tp-space-4)`, and `.favorites-select-col { width: 2.5rem }` is replaced by `width: 3.75rem` (section 6.4).

### 6.4 Markup deltas (`Favorites.razor`, table only)

```html
<table class="table table-striped table-hover align-middle favorites-table tp-card-table mb-0" role="table">
  <thead role="rowgroup">
    <tr role="row">
      <th scope="col" role="columnheader" class="favorites-select-col">
        <label class="favorites-check"><input id="favorite-select-all" class="form-check-input" type="checkbox" aria-label="Select all favorites" … /><span class="favorites-select-all-label" aria-hidden="true">Select all</span></label>
      </th>
      <th scope="col" role="columnheader">Name</th> … Address, City, Country
    </tr>
  </thead>
  <tbody role="rowgroup">
    <tr role="row" class="… table-active?">
      <td role="cell" class="favorites-select-col"><label class="favorites-check"><input … aria-label="Select @favorite.Name" data-testid="favorite-select-@id" /></label></td>
      <th scope="row" role="rowheader"><a class="btn btn-link p-0 text-start fw-semibold" data-testid="favorite-edit-@id" …>@favorite.Name</a></th>
      <td role="cell"><button … data-testid="favorite-map-@id" …>(same three texts)</button></td>
      <td role="cell" data-label="City">@favorite.City</td>
      <td role="cell" data-label="Country">@favorite.Country</td>
    </tr>
  </tbody>
</table>
```

- Every attribute, id, `data-testid`, `@key`, and text stays; the cell order is unchanged; the header texts become `["Select all", "Name", "Address", "City", "Country"]` (the select cell now holds the visible span; owner decision 3).
- The `table-responsive` wrapper stays as is (no `tabindex`, no `role=region`: no new focus stop; research D8).
- The span is the visible "Select all" below 768px (section 6.6); it is `aria-hidden` because the input's `aria-label="Select all favorites"` already names the control and contains the visible text.

### 6.5 From 768px: the airy table (`list-pages.css`, `.favorites-table`)

| Property | Value |
|---|---|
| Variables | `--bs-table-striped-bg: transparent; --bs-table-hover-bg: var(--tp-hover); --bs-table-hover-color: var(--tp-text); --bs-table-active-bg: var(--tp-primary-soft); --bs-table-active-color: var(--tp-text);` |
| Layout | `width: 100%; table-layout: auto;` (no `min-width`); `.favorites-select-col { width: 3.75rem; padding-inline: var(--tp-space-2); text-align: center; }` |
| Header cell | `background: var(--tp-surface); color: var(--tp-text); font-size: var(--tp-text-sm); font-weight: var(--tp-weight-semibold); text-transform: none; letter-spacing: normal; padding-block: var(--tp-space-3); overflow-wrap: anywhere;` |
| Body cell | `padding-block: var(--tp-space-3); border-bottom: 1px solid var(--tp-border); vertical-align: middle; overflow-wrap: anywhere;` and `tbody tr:last-child > * { border-bottom-width: 0; }` |
| Row | `min-height: 3rem` (`> tr { height: 3rem }`), no alternating fill (the striped class stays in the markup, its fill is transparent), the hover fill comes from Bootstrap's `.table-hover` and the `--bs-table-hover-bg` variable, and `tr:focus-within > * { --bs-table-bg-state: var(--bs-table-hover-bg); }` |
| Selected | `tr.table-active` uses `--tp-primary-soft` (and the checked box) |
| Controls | `.favorites-check { display: inline-flex; align-items: center; justify-content: center; min-width: 1.5rem; min-height: 1.5rem; margin: 0; }` (24px from 768px; 44px in the stacked block); the name link and address button (`.btn-link`) stay small inline links, `display: inline-flex; min-height: 1.5rem; vertical-align: top` (24px minimum target; owner decision 2; `vertical-align: top` stops the inline-flex control from stretching the line box), so rows measure about 51px. The select-all input measures 14 by 14px in the header from 768px (`.form-check-input` is `1em` in a 14px header); its label is 24 by 24px |
| Numerals | tabular (existing `.table td` rule) |
| Fit | no inner scroll at 768, 992, and 1280 at 100% and 200% text (measured); the page never scrolls sideways |

### 6.6 Below 768px: stacked cards (`@media screen and (max-width: 767.98px)`)

| Element | Rule |
|---|---|
| `table`, `tbody`, `tr`, `td`, `th` | `display: block; min-width: 0;` (explicit roles keep the semantics) |
| `colgroup` | `display: none` |
| `tbody` | `display: flex; flex-direction: column; gap: var(--tp-space-3);` |
| `thead` | block; its four non-select header cells are visually clipped (`position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; padding: 0; border: 0`) and stay in the tree; never `display: none` |
| Select-all | the first `thead th`: `display: block; padding: 0; border: 0; background: transparent;` containing the 44px label; `thead .favorites-select-all-label { display: inline; margin-inline-start: var(--tp-space-2); font-weight: var(--tp-weight-semibold); }` is a real visible span (hidden with `display: none` from 768px; no CSS-generated text); the input keeps `aria-label="Select all favorites"` and the span is `aria-hidden` so nothing is announced twice |
| Row card | `tbody > tr { display: grid; grid-template-columns: var(--tp-target-min) minmax(0, 1fr) minmax(0, 1fr); column-gap: var(--tp-space-2); align-items: center; padding: var(--tp-space-1) var(--tp-space-3) var(--tp-space-2); background: var(--tp-surface-raised); border: 1px solid var(--tp-border); border-radius: var(--tp-radius-lg); box-shadow: var(--tp-shadow-1); }` |
| Row states | `tr:not(.table-active):hover, tr:not(.table-active):focus-within` background `var(--tp-hover)` (a selected card keeps its tint on hover); `.table-active` background `var(--tp-primary-soft)` and `border-color: var(--tp-primary)` |
| Cells | `.favorites-table.tp-card-table > tbody > tr > * { padding: var(--tp-space-1) 0; border: 0; background: none; box-shadow: none; overflow-wrap: anywhere; }` (the doubled class beats `components.css`, which insets the first and last cell of every `.tp-card-table` row at `(0,2,2)`); `.favorites-select-col { width: auto; text-align: start; }` in the same doubled form; the name and address cells have `padding-block: 0`; Address, City, and Country `grid-column: 1 / -1`, except City `1 / 3` and Country `3` (one row) |
| Name | `th[role="rowheader"]`, `grid-column: 1 / -1` so it sits on its own row under the checkbox, `margin-block-start: calc(var(--tp-space-2) * -1)` (only the checkbox label's empty padding overlaps); the link wraps in full (`white-space: normal`), `display: inline-flex; align-items: flex-end; min-height: 2rem` (a 32px target, owner decision 2026-12-22; the text sits at the bottom of its box) |
| Checkbox | `.favorites-check` alone in the top-left corner: `display: inline-flex; align-items: center; justify-content: flex-start; min-width` and `min-height: var(--tp-target-min)` (44px) |
| Address | its `.btn`: `display: inline-flex; align-items: flex-start; width: 100%; min-height: 2rem; text-align: start; white-space: normal;` (a 32px target with the text at the top, directly under the name; same three texts, same map dialog) |
| City, Country | `td[data-label]:nth-child(n+4) { display: flex; flex-wrap: wrap; align-items: baseline; color: var(--tp-muted); font-size: var(--tp-text-sm); }`, Country `justify-content: flex-end; text-align: end`. **No visible captions**: `::before { content: none; }` (the column headers still name the cells, so assistive technology reads each cell as its value) |
| Empty cell | `td[data-label]:empty { display: block; padding: 0; }` and `td[data-label]:empty::before { content: none; }`, **after** the grid rule: the cell stays in the tree, takes no space, shows no lone caption |
| Frame | transparent (section 3.1); `.table-responsive { overflow: visible; }` |

### 6.7 Accessibility tree below 768px (verified in the prototype, Chromium CDP)

`table` > `rowgroup` > `row` > 5 `columnheader` ("Select all favorites", Name, Address, City, Country) > `rowgroup` > per favorite `row` > `cell` ("Select <name>"), `rowheader` (name), `cell` (address), `cell` (city), `cell` (country). Favorites cards show no visible captions, so a cell's name is its value; the column headers (clipped, still in the tree) name the columns. History keeps its captions with empty alternative text, so no caption is announced on top of the column header there. Verification (plan): `GetByRole` counts at 360 (one `table`, five `columnheader`, one `row` per favorite plus the header row, five cells per body row including empty ones), a CDP `Accessibility.getFullAXTree` assertion that no cell name starts with its own `data-label`, and axe at 360 and 1280 in both themes with no new exclusion. Caveat: Firefox before 128 and Safari before 17.4 ignore `content: … / ""`, so the caption is also read there.

### 6.8 States

Section 4 table. The saved-or-removed notice, delete confirmation, and map dialog are unchanged.

## 7. Inbox drafts (`/inbox/drafts`)

### 7.1 Markup deltas (`InboxDrafts.razor`)

State classes and icons only (section 4). The wrapper structure `.inbox-drafts-page > .card.tp-table-card > .card-body.p-3 > section[data-testid=draft-group-*] > ul > li#draft-…` stays exactly. `DraftReviewCard.razor` does not change.

### 7.2 Rules

| Surface | Rule |
|---|---|
| Frame | section 3.1 (flat; draft cards are the only raised surfaces; page header, toolbar, groups, and states sit on the page background) |
| Toolbar | `.inbox-drafts-page > .card.tp-table-card > .card-header` on the page background, right-aligned (existing `justify-content-end`); Refresh and History 44px (existing) |
| Group | `.draft-group { margin-block-end: var(--tp-space-5); }` is already met by `mb-4` (1.5rem), so no override; `.draft-group > div:first-child` (heading row) wraps at 320px (existing `flex-wrap`) |
| Group heading | `.draft-group h2 { font-size: var(--tp-text-lg); font-weight: var(--tp-weight-semibold); }`; count pill `.draft-group h2 .badge { border-radius: var(--tp-radius-pill); font-size: var(--tp-text-xs); }` (the pill would otherwise inherit 75% of an 18px heading and be taller than the Favorites tab count) |
| Bulk button | `[data-testid="draft-bulk-add"]` unchanged (44px) |
| Card | `.draft-review-card { border-radius: var(--tp-radius-lg); }` (spacing already `mb-3` 1rem, at least `--tp-space-3`); `.draft-review-card h3 { font-size: var(--tp-text-lg); font-weight: var(--tp-weight-semibold); }` (display face from `base.css`) |
| Secondary lines | unchanged (`small text-secondary`, muted at 4.5:1; icons `map-pin`, `clock`); every optional line stays omitted when empty |
| Refusal | unchanged (`.alert.alert-danger[role=alert][data-draft-error]` inside the card at the same place) |
| Leg chooser | `.draft-review-card .form-select { min-height: var(--tp-target-min); max-width: 100%; }`; label "Trip leg" and options unchanged |
| Status sentence | `.draft-review-status { padding: var(--tp-space-2) var(--tp-space-3); border-radius: var(--tp-radius-md); font-size: var(--tp-text-sm); }`; `[data-tone="success"] { background: var(--tp-success-soft); color: var(--tp-success); }`, `[data-tone="info"] { background: var(--tp-info-soft); color: var(--tp-info); }`, `[data-tone="warning"] { background: var(--tp-warning-soft); color: var(--tp-warning); }`. Keeps its icon, text, `role="status"`, `id`, `data-placement`, `data-tone`; the scoped `[data-tone="success"] { color }` rule is deleted from `DraftReviewCard.razor.css` |
| Actions (scoped CSS, layout) | `.draft-review-body { flex-wrap: wrap; }`, `.draft-review-details { flex: 1 1 14rem; min-width: 0; overflow-wrap: anywhere; }`, `.draft-review-actions { flex: 0 0 auto; }`; below 576px `.draft-review-actions { flex: 1 1 100%; }`; buttons 44px, gap `--tp-space-2` (existing). Beside the details from 576px; beneath them when 14rem plus the actions does not fit. The body stays a wrapping row below 576px (no `flex-direction: column`, which would turn the 14rem flex basis into a 224px height) |
| Disabled Add | `.draft-review-actions .btn-primary { --bs-btn-disabled-bg: var(--tp-surface); --bs-btn-disabled-color: var(--tp-muted); --bs-btn-disabled-border-color: var(--tp-border-strong); --bs-btn-disabled-opacity: 1; }` |
| Forced colors | cards and status lines get a `1px solid CanvasText` boundary (a tint is overridden) |

## 8. Inbox history (`/inbox/history`)

### 8.1 Markup deltas (`InboxHistory.razor`)

```html
<table class="table table-striped table-hover align-middle tp-card-table inbox-history-table mb-0" aria-label="Inbox email history" role="table">
  <thead role="rowgroup"><tr role="row">
    <th scope="col" role="columnheader">Subject</th> … From, Received, Status, <th scope="col" role="columnheader"></th>
  </tr></thead>
  <tbody role="rowgroup">
    <tr role="row">
      <td role="cell">@item.Subject</td>
      <td role="cell" data-label="From">@item.Sender</td>
      <td role="cell" data-label="Received">@item.ReceivedAt.ToLocalTime().ToString("g")</td>
      <td role="cell" data-label="Status">
        <span class="badge @StatusBadgeClass(item.ParseStatus)" aria-label="@item.ParseStatus.ToString()"><ActionIcon Name="…" CssClass="me-1 d-print-none" />@item.ParseStatus</span>
      </td>
      <td role="cell" class="inbox-history-action">@if (Failed or Unsupported) { <button … Re-process (hidden text) … /> }</td>
    </tr>
  </tbody>
</table>
```

Status icons: `success` (Parsed), `cancel` (Failed), `warning` (Unsupported), `info` for any other status. The `table-responsive` wrapper and the `card-body.p-0` stay. State classes and icons per section 4.

### 8.2 Rules

| Surface | Rule |
|---|---|
| From 768px | the same airy rules as 6.5 scoped to `.inbox-history-table` (no select column; no `min-width`; auto layout); header texts and the label "Inbox email history" unchanged; received time tabular |
| Below 768px | the same stacked technique as 6.6 scoped to `.inbox-history-table`: `tr` is a block card (not a grid), the Subject cell leads (`font-family: var(--tp-font-display); font-size: var(--tp-text-lg); font-weight: var(--tp-weight-semibold); overflow-wrap: anywhere;`, no caption), From, Received, and Status are caption and value pairs from `data-label`, the action cell is last and start-aligned; `thead` clipped but in the tree. The pairs are a wrapping flex, not the Favorites grid: `td[data-label] { display: flex; flex-wrap: wrap; align-items: baseline; gap: var(--tp-space-1) var(--tp-space-2); }` with `::before { flex: 0 0 max(5.5rem, 34%); }`, so a value that does not fit beside its caption drops beneath it (the grid left a 16px value column at 320px with 200% text and the badge overflowed the card by 16px). The cell reset and the clipped header cells use the doubled form `.inbox-history-table.tp-card-table > …` to beat `components.css` |
| Action cell | `.inbox-history-table > tbody > tr > .inbox-history-action:not(:has(.btn)) { display: block; padding: 0; }` (the long selector outranks the doubled cell reset); with a button it keeps the 44x44 control (`.btn:has(> svg)` rule in `components.css`; no History rule sets it) |
| Status badge | existing `tp-badge-success|danger|warning` pairs (4.5:1), icon plus text, accessible name kept; `.inbox-history-table .badge { display: inline-flex; align-items: center; white-space: normal; text-align: start; }` so the icon stays beside the word and a wide badge wraps at 320px; under forced colors the badge gets `border: 1px solid CanvasText` (the soft fill is dropped) |
| Long subject or sender | `overflow-wrap: anywhere` (150 characters or an unbroken 80); the row wraps and nothing scrolls the page |
| Frame | section 3.1 |

The accessibility tree below 768px is the same shape as 6.7 (five `columnheader`, five `cell` per row including the action cell).

## 9. Hooks that must survive (inventory the hooks test asserts)

- **Trips**: `form.trips-filter-card` (and its `.card`, `.card-body`), `#trip-search`, `#trip-date-from`, `#trip-date-to` (all `form-control form-control-sm`), `.trips-filter-placeholder` (two, `aria-hidden`), `.trips-filter-date`, `.trips-filter-date-empty`, `.trips-filter-action` (two, with `aria-label` "Apply trip filters" and "Clear filters" and their titles), `nav.trips-scope-switch[aria-label="Trip scope"][data-testid="trip-scope-switch"]` with `aria-current`, `nav[aria-label="Trips pages"]`, the "Page X of Y (N trips)" text, Previous and Next with `aria-disabled`, `a.card.trip-card` (no `aria-labelledby` on this page: `TripsIndex` passes no `HeadingId`), `.trip-card-name`, `.trip-card-description`, badge texts, `NoTripsEmptyState` copy and "Create your first trip", the state texts and roles of section 4.
- **Favorites**: `section.favorites-page`, `header.entry-page-heading:first-child`, `nav.favorites-tabs[aria-label="Favorite destinations"]`, `#favorite-tab-list` (`aria-current`, `aria-controls`), `#favorite-tab-import`, the four badge test ids, `#favorite-panel-list.card.favorites-card.tp-table-card`, `#favorite-search`, `[role=toolbar][aria-label="Favorite actions"]`, `#favorite-add`, `#favorite-delete-selected`, `#favorite-add-empty`, `#favorite-save-message-close`, `[data-testid=favorite-save-message]`, `table.favorites-table.tp-card-table.table-striped.table-hover`, `#favorite-select-all`, `[data-testid=favorite-select-{id}]`, `[data-testid=favorite-edit-{id}]`, `[data-testid=favorite-map-{id}]`, the three address texts, the dialogs and ids, the header texts `["Select all", "Name", "Address", "City", "Country"]`, the body cell texts in order.
- **Drafts**: `section.inbox-drafts-page`, `.card.tp-table-card > .card-header [role=toolbar][aria-label="Inbox draft actions"]`, `.card-body.p-3`, `section.draft-group[data-testid=draft-group-ready|choice|details]` with its `h2` and count badge, `[data-testid=draft-bulk-add]`, `ul > li#draft-{id}.draft-review-card[data-readiness]`, `.draft-review-details`, `.draft-review-actions .btn` (Add to itinerary, Edit, Discard with hidden title suffixes, `aria-describedby`), `.draft-review-status[role=status][data-placement][data-tone]`, `[data-placement=ambiguous]` select `#placement-{id}`, `[data-draft-error]`, `[data-testid=draft-outcome-badge]`, the dialogs and their test ids.
- **History**: `section.inbox-history-page`, `.card.tp-table-card > .card-header [role=toolbar][aria-label="Inbox history actions"]`, `.card-body.p-0 > .table-responsive > table.tp-card-table.mb-0[aria-label="Inbox email history"].table-striped.table-hover.align-middle`, the five header texts, the status badge text and `aria-label`, the "Re-process" button for Failed and Unsupported.

## 10. Conditions

- **Forced colors** (`@media (forced-colors: active)`, system colors only): `.tp-list-state`, stacked cards, the table region, `.draft-review-card`, `.draft-review-status`, count pills, status badges, and `.favorites-tabs .nav-link[aria-current="page"]` get `border: 1px solid CanvasText` (or `border-bottom: 3px solid Highlight` for the tab); the selected stacked row gets `border-color: Highlight` and a selected table row an inset `2px solid Highlight` outline; the focus ring is the global `Highlight` ring from `base.css`. Chromium forces the border color of a link, so the active tab edge computes to `LinkText` rather than `Highlight`; it stays 3px, solid, and visible (the browser tests assert width, style, and a difference from the page background).
- **Reduced motion**: nothing is animated; the existing `.trip-card` lift is the only motion and stays inside `prefers-reduced-motion: no-preference`.
- **Print**: all new rules are `@media screen`; new icons are `d-print-none`; no new element prints.
- **200% text and 320px**: no page scrolls sideways in any state; tables from 768px fit by auto layout and wrapping; the tab strip, scope switch, toolbars, and group headings wrap.
- **Reconnect and enhanced navigation**: global and scoped styles survive as today; no script.

## 11. Contrast and tests (summary)

- No new color token. Pairs and thresholds are in research D14 (all tested at 4.5:1 or 3:1 in Day and Night). New computed-mix pairs: `--tp-text`, `--tp-muted`, `--tp-link` on the `--tp-hover` mix at 4.5:1.
- Static, bUnit, and browser tests, and the 20 axe combinations, are listed in the plan's test plan. Rule values here are the source those tests read.
