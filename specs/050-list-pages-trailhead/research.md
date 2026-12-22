# Research: List Pages in the Trailhead Look

**Feature**: `050-list-pages-trailhead` | Source: audit on 2026-12-21 of `src/TripPlanner.Web` (`TripsIndex`, `TripCard`, `NoTripsEmptyState`, `PublicContentFallback`, `Favorites`, `InboxDrafts`, `InboxHistory`, `DraftReviewCard`, `EntryPageHeading`, `ActionIcon`, `components.css`, `app.css`, `dashboard.css`, `trip-surfaces.css`, `bootstrap-bridge.css`, `tokens.css`, the scoped CSS of these pages), `tests/TripPlanner.Web.Tests` and `tests/TripPlanner.E2E.Tests`, and measurements taken in headless Chromium against the locally running app (`main` at `44d5206`, Aspire AppHost, the owner's development account). No image was opened: every number below is DOM and computed-style data. The scratch probes live in `%TEMP%` (`050-baseline.ps1` with `050-measure.js`, `050-widths.ps1`, `050-sticky.ps1`, `050-datew.ps1`, `050-ax.ps1`, `050-proto.ps1` with `050-proto.css` and `050-patch.js`); the numbers are recorded here and as JSON in `%TEMP%\050-baseline` (one file per page, width, and theme, plus `summary.json`).

**Data on the measured account**: 6 trips (Mine; Shared with me is empty), 31 favorites, 4 pending drafts (2 ready, 1 needs a choice, 1 needs details), 27 history emails (all Parsed; no Failed or Unsupported). Cases that need data the account lacks are covered by injected-DOM harness checks (plan, test plan).

## Baseline (before)

Measured at 100% text unless noted; Day and Night measure the same sizes (only colors differ).

| Page | Measure | Value |
|---|---|---|
| All four | Header | `h1` 18px display face on one line, band 64px at 360 and 1280, `.app-content` bottom space 81px at 360 and 20px at 1280. Unchanged by this feature. The breadcrumb link ("Home") is 14px high: it belongs to the shared header, which this feature freezes (SC-012) |
| `/trips` | Grid | `.row.g-3` of `.col-md-6.col-lg-4` around `a.card.trip-card.h-100`: 1 column at 320 to 767, 2 at 768 to 991, 3 at 992 and up; gutter 16px; cards in a row identical height (187px); card 336x187 at 360 and 305x187 at 1280 (208px high at 992 with the expanded sidebar); at 200% text 480px high at 360 |
| `/trips` | Card | radius 12px, 1px `--tp-border`, `--tp-shadow-1`, raised fill, body padding 16px, name `h3.h5` display face 20px **one line** (`white-space: nowrap`, ellipsis), dates `p.small` with **normal numerals**, badge 20px high, whole card is the link; hover tints the border and lifts 2px under `no-preference`; no overflow (card scroll width equals client width) |
| `/trips` | Scope switch | two links 44px high, 168.5px wide each at 360 (shared width), 88px high at 200% text: fixed in 049, stays |
| `/trips` | Filters | card 336x182 at 360 (three rows) and 947x78 at 1280 (one row). Search, From, To are **44px high below 768 and 31px from 768** (Bootstrap `form-control-sm`, 14px); Apply and Clear 44x44. Date field width: 147 at 360, 343 at 767, 98 at 992, 115 at 1100, 144 at 1280. A date value such as 12/28/2027 needs about 115px at 14px and 126px at 16px (text width 71 and 82px, padding 16px, picker about 28px), so **the value is clipped at 992 and below 1100 today** |
| `/trips` | Pager | text "Page 1 of 1 (6 trips)" plus Previous and Next, **38px high** (`btn-outline-secondary`, disabled by `.disabled` and `aria-disabled`) |
| `/trips` | States | loading `div.text-secondary` (no role); load failure `PublicContentFallback` (`alert-secondary`, no role, shared with the FAQ page); invalid filter `div.text-secondary role=status`; first run `NoTripsEmptyState` (dashed card, globe illustration, copy, 44px+ `btn-lg`, tips); Shared empty `div.alert.alert-info.d-flex role=status` with an icon; no match `div.alert.alert-info role=status` with no icon |
| `/trips` | Overflow | 0px at 320, 360, 576, 767, 768, 900, 992, 1100, 1280, 1440 at 100%, and at 200% text at 320, 360, 768, 1280, in Mine and Shared |
| `/favorites` | Frame | one `.card.tp-table-card` holds the sticky toolbar (`.card-header`), the saved notice, the empty states, and the table |
| `/favorites` | Toolbar | search input **38px**, New and Delete 44px (icon rule); `position: sticky; top: 3.5rem (56px); z-index: 1010`. There is **no sticky page chrome** on any width, so at `scrollY` 1200 the toolbar stops 56px below the viewport top **with table rows visible above it** (the element at that point is a `TH`, a `TD`, or an `INPUT`). 1010 equals `--tp-z-bottom-nav`, so it ties the bottom bar by DOM order. Height 115px (two rows) below 768, 69px from 768; at 200% 331px (360) and 137px (768, 1280) |
| `/favorites` | Tabs | `a.nav-link` 42px high (Favorites with count badge 141px, Import 103px); current tab is the Bootstrap active tab (bordered, semibold), `aria-current="page"` |
| `/favorites` | Table | native `table.table.table-striped.table-hover.align-middle.favorites-table.tp-card-table`, no roles, no `data-label`; header 16px bold (not 14px semibold); odd-row stripes (`rgba(…, .05)`); cell padding 8px; select col 40px; checkboxes 16x16; name link and address button `btn-link` **26px** high; row 43px at 1280, 67px at 767 and 768, 91px at 360. Width 468 inside a 334px region at 360 (**134px inner scroll**), 174px at 320, 662px at 360 with 200% text; no inner scroll from 576 at 100% |
| `/inbox/drafts` | Frame | one `.card.tp-table-card` (1px border, radius 12, shadow) holds the toolbar (`.card-header`) and `.card-body.p-3`, which holds `section.draft-group.mb-4` > `ul.list-unstyled` > `li.card.draft-review-card.mb-3`. Draft cards are 302px wide at 360 (a card in a card) and 913px at 1280 |
| `/inbox/drafts` | Groups and cards | group heading `h2.h6` 16px weight 500 display face with `.badge.tp-badge-neutral` count; group margin 24px, card margin 16px; card heights at 360: 395, 395, 416, 324; at 1280: 210, 210, 210, 182; title `h3.h6` 16px; actions column 3x44px (full width below 576 and 131px wide beside the details from 576); status sentence is **plain colored text** (success color, or ordinary text color for info and warning) with its icon; no overflow at 320, 360, 768, 1280 at 100% and 200% |
| `/inbox/history` | Table | `table.table-striped.table-hover.tp-card-table[aria-label="Inbox email history"]`, no roles, no `data-label`; 622px wide inside a 334px region at 360 (**288px inner scroll**), 328 at 320, 79 at 576, none from 767; 934px at 360 with 200% text; header 16px bold; stripes; padding 8px; row 65px (113px for a long subject at 360); status badge has **text and no icon** (`aria-label` set); no failed or unsupported rows on the account, so the 44x44 `btn:has(> svg)` re-process control could not be measured on real data |

## Prototype (after, measured by injecting the proposed rules into the live pages)

A throwaway stylesheet and a throwaway DOM patch (roles, `data-label`, label wrappers) were injected into the real pages; nothing in the repository was touched.

| Check | Result |
|---|---|
| Trips name clamp | A 150-character name, a repeated "Long name" string, and an unbroken 80-character string all clamp to **2 lines**, card overflow 0, page overflow 0, full text stays in `title`, at 320 and 768; cards in a row keep one height (211px with a 2-line name) |
| Favorites stacked (360, no inner scroll) | Region equals table width (336), page overflow 0; rows 194 to 278px; checkbox label 44x44; address control 302x44 full width; header cells 14px semibold; no stripes (row shadow `transparent`) |
| Favorites accessibility tree (Chromium CDP, 360) | `table` > `rowgroup` (1 `row`, 5 `columnheader`: "Select all favorites", Name, Address, City, Country) > `rowgroup` > per favorite `row` with `cell` ("Select <name>"), `rowheader` (name), `cell` (address), `cell` ("Paris"), `cell` ("France"). Captions are generated content with empty alternative text, so cell names are the values only. All five cells stay in the tree for every row |
| Tables from 768, auto layout | Region equals table width (no inner scroll) at 768, 992, and 1280, at 100% **and 200%** text, for both tables (12 of 12). Rows: Favorites 69 to 75px at 1280, History 73px at 1280 |
| Sticky toolbar candidate | `top: 0; z-index: var(--tp-z-sticky)` (900): at `scrollY` 1200 the toolbar sits at top 0 (nothing above it); at 800px the fixed hamburger is at 8,10 to 52,54 and the search field starts at 81px (clears it, with a 3.75rem start padding); at 1280 the toggle is inside the sidebar; the hamburger stays above the toolbar |
| Drafts flattened | Frame border 0, shadow none, transparent; cards 336px wide at 360 (was 302) and 947px at 1280 (was 913); card heights 414 and 435px at 360; group headings 18px semibold; tinted status lines measure `rgb(27,122,75)` on `rgb(223,243,232)` (success), info and warning pairs likewise |
| Drafts action layout | With the prototype's `flex: 1 1 14rem` details and `flex: 0 0 auto` actions: actions sit beside the details from 576 up and the details never shrink below 14rem. The scoped stylesheet must be edited (a global rule at lower specificity lost to the scoped `flex: 1 1 auto`, which wrapped the actions under a long select at 576px) |

## Decisions

### D1 - A new global stylesheet `list-pages.css`, after `dashboard.css` and before `app.css`

- **Decision**: all new list-page rules that carry color, surface, or shared pattern live in `src/TripPlanner.Web/wwwroot/css/list-pages.css`, linked in `App.razor` directly after `dashboard.css`. Layout-only rules that belong to one component stay in its scoped stylesheet (`TripsIndex.razor.css`, `Favorites.razor.css`, `DraftReviewCard.razor.css`).
- **Why not `trip-surfaces.css` or `components.css`**: `TripSurfacesTrailheadStylesTests` forbids `!important` in both, and `components.css` rules are shared by every page (Notifications uses `tp-table-card`), so a list-page change there would change out-of-scope pages (FR-004). `dashboard.css` set the precedent of a feature stylesheet between `trip-surfaces.css` and `app.css`; `DashboardStylesTests` pins that order and still passes.
- **Why before `app.css`**: `app.css` carries `.trip-card-name { white-space: nowrap }`; the new name rule is scoped (`.trips-grid .trip-card-name`, higher specificity) so order does not matter for it, and nothing in `app.css` needs to win over the new file.
- **Spec note (resolved, owner-approved 2026-12-21)**: FR-040 listed the stylesheet order without `dashboard.css`, which `main` already links. The order is now `bootstrap.min.css`, `leaflet.css`, `tokens.css`, `bootstrap-bridge.css`, `base.css`, `components.css`, `trip-surfaces.css`, `dashboard.css`, `list-pages.css`, `app.css`, scoped bundle; FR-040 is amended and the pinned order test (`BrandingPaletteCssTests.StylesheetsLoadInTheDocumentedOrder`) is updated.
- **Alternatives**: scoped CSS only (rejected: Principle VIII keeps color out of scoped CSS and the tone tints, surfaces, and stacked cards need color); extending `trip-surfaces.css` (rejected: the no-`!important` test and its trip-specific scope).

### D2 - One `!important`, to beat Bootstrap's `.p-3`

- **Decision**: `list-pages.css` carries exactly one `!important`: `.inbox-drafts-page > .card.tp-table-card > .card-body { padding: 0 !important; }` with the reason on the same line (it beats Bootstrap's `!important` `.p-3` utility). `ImportantUsageTests` already accepts a same-line reason; a new static test pins "at most this one, and it has a reason".
- **Why not avoid it**: the `p-3` class is pinned by existing tests (`.card-body.p-3 > section[data-testid='draft-group-ready'] > ul > li#draft-…`), so the class stays in the markup; a negative margin on the body would cancel the padding but extends its box past the card, which is a hack that can create scrollable overflow. Group spacing (`mb-4` is 1.5rem, `--tp-space-5`) and card spacing (`mb-3` is 1rem, above the required `--tp-space-3`) already satisfy FR-031 without any override.

### D3 - Frames are flattened by CSS on Favorites, History, and Drafts; the blocks inside become the surfaces

- **Decision**: on these three pages the `.card.tp-table-card` frame is neutralized by selectors scoped to the page hooks (`.favorites-card.tp-table-card`, `.inbox-history-page > .card.tp-table-card`, `.inbox-drafts-page > .card.tp-table-card`): no border, shadow, fill, or radius, `card-header` transparent with no border, `card-body` `overflow: visible`. The markup, classes, and tests are untouched.
  - **Drafts**: the draft cards become the only raised surfaces (FR-030).
  - **Favorites and History from 768px**: the `.table-responsive` region carries the raised surface (1px border, radius lg, shadow 1), so the table is one card and the toolbar sits above it on the page background.
  - **Below 768px**: each row is its own card, so a framing card would be a card in a card (FR-007); the frame is transparent there too.
- **Why**: FR-030 and FR-007, and the measured defect (302px draft cards inside a bordered frame). `components.css` `.tp-table-card` is shared with Notifications, so the override must be scoped, never edited at the source.
- **Alternatives**: removing the wrapper markup (rejected: pinned by `InboxReviewPageTests`, FR-002); keeping the frame on Favorites and History at 768px and up (rejected: empty and no-match states would then sit as a raised card inside a raised card, and the sticky toolbar would stay tied to the card's rounded corners).

### D4 - Trips list: keep the Bootstrap grid, set the gap, change `TripCard` by CSS only

- **Decision**: the structure `.row > .col-md-6.col-lg-4 > a.card.trip-card.h-100` already gives 1, 2, and 3 columns at the dashboard's breakpoints with equal heights, so it stays. Hooks and rules:
  - markup: the row gets the class `trips-grid` (a presentation-only hook; the row keeps `row g-3 mb-3`).
  - `.trips-grid { --bs-gutter-x: var(--tp-space-3); --bs-gutter-y: var(--tp-space-3); }` (documented Bootstrap variables, no `!important`). The gap becomes 12px, the dashboard's value (spec assumption).
  - `.trips-grid .trip-card-name`: two-line clamp (`-webkit-line-clamp: 2; line-clamp: 2; white-space: normal; overflow-wrap: anywhere`), measured above; `title` already holds the full name. The dashboard rail keeps its own rule (`dashboard.css`), and `app.css` keeps the single-line rule for every other user.
  - `.trips-grid .trip-card-name + p`: `font-variant-numeric: tabular-nums` for the dates (the card has no class on that `<p>`; the adjacent-sibling selector keeps `TripCard.razor` untouched).
  - the card's surface, border, radius, shadow, display-face name, badge text, whole-card link, hover tint, focus ring, and `no-preference`-only lift already meet FR-014 to FR-016 (measured), and the `.trip-card` rules in `components.css` are shared with the dashboard rail, so none is edited.
- **No state label** (spec clarification): `StartDate` and `EndDate` cannot give a correct "in progress" answer without the trip's zone; nothing is added.
- **Alternatives**: switching the row to CSS grid like the dashboard (rejected: it would need to override `.row` and `.col-*` widths for no visible gain); a new `TripCard` parameter for the list variant (rejected: FR-014 prefers CSS-only, the dashboard shares the component); a 3-line name clamp (rejected: the spec says two).

### D5 - Filter fields are 44px by CSS; the date columns get a minimum width from 992px

- **Decision**: in `TripsIndex.razor.css` the height rule moves out of the `max-width: 767.98px` block: `.trips-filter-card .form-control, .trips-filter-card .form-select { min-height: var(--tp-target-min); }` at every width, replacing the literal `2.75rem`. The 16px font bump stays below 768 (it avoids iOS zoom); from 768 the fields keep their 14px (`form-control-sm`, which the tests read). The two date columns (`.col-lg-2`) get `width: max(16.66666667%, 8.5rem)` from 992px so a date value no longer clips (needs 115px; the column was 98px at 992 and 115px at 1100). Apply and Clear keep their icon-only form and gain no new size (already 44x44).
- **Check**: at 992 the row width is about 600px, so search keeps about 208px beside two 136px dates and 96px of buttons.
- **Alternatives**: 16px fields everywhere (rejected: needs 126px per date, which would wrap the row at 992 to 1100); a markup change to the grid classes (rejected: "layout rules as today").

### D6 - Pager: 44px, disabled by shape as well as opacity

- **Decision**: markup adds `trips-pager` to the pager `nav`. `.trips-pager .btn { min-height: var(--tp-target-min); display: inline-flex; align-items: center; }`. A disabled link gets `opacity: 1; background: var(--tp-surface); color: var(--tp-disabled-text); border-style: dashed;` so the disabled state is a different border shape, not only dimmer (disabled controls are exempt from contrast; the dash is the non-color cue). The text "Page X of Y (N trips)" keeps its markup and gets `--tp-text-sm` through the existing `small`.

### D7 - A shared state pattern: `tp-list-state`

- **Decision**: one class on every empty, no-match, loading, failure, and notice-free state of the four pages, with an `ActionIcon` as its first child where one is missing.
  - `.tp-list-state { display: flex; align-items: flex-start; gap: var(--tp-space-3); padding: var(--tp-space-4); background: var(--tp-surface-raised); border: var(--tp-border-width) solid var(--tp-border); border-radius: var(--tp-radius-lg); box-shadow: var(--tp-shadow-1); color: var(--tp-text); margin: 0; }`, the same shape as the dashboard's `.dash-error`/`.dash-attention` (padding `--tp-space-4`, radius lg, 1px border) but with a neutral border.
  - Tone modifiers change only the icon color: `.tp-list-state-info` (`--tp-info`), `.tp-list-state-warning` (`--tp-warning`); both are tested at 4.5:1 on `--tp-surface-raised` (`PaletteContrastTests`), above the 3:1 the icon needs. The `.alert` Bootstrap classes stay on the elements (tests read them); the new rule is later and sets properties directly, so it wins without `!important`.
  - `.tp-list-state-stack` (first-run style, Favorites empty): `flex-direction: column; align-items: center; text-align: center`.
  - A host form for `PublicContentFallback` (Trips failure, shared with the FAQ page, which must not change): the page wraps it, `<div class="tp-list-state tp-list-state-warning"><ActionIcon …/><PublicContentFallback …/></div>`, and `.tp-list-state > .alert { flex: 1 1 auto; min-width: 0; margin: 0; padding: 0; border: 0; background: transparent; color: inherit; }` removes the inner alert's frame.
  - `NoTripsEmptyState` keeps its dashed illustrated card (FR-022); it already meets "raised surface, radius, icon, 44px action".
- **Roles are untouched**: the loading `div` and the failure fallback have none today and stay that way; `status` and `alert` roles stay where they are. Icons added to a state carry `d-print-none` (D15) and are decorative (`ActionIcon` renders `aria-hidden`).
- **Icons by state**: loading `refresh`, empty, no match, invalid filter, and notice-free info `info`, failures `warning`, Favorites first-run `favorite`.
- **Why markup icons, not CSS masks**: Principle IX says icons come from the application icon set, and bUnit can assert them. The `.validation-message::before` mask precedent is for a form message, not a page state.
- **Alternatives**: restyling only `.alert` in these pages (rejected: no icon, and the Favorites states are not alerts); a new shared component (rejected: four call sites need only a class and an icon).

### D8 - Airy tables from 768px: auto layout, wrapping everywhere, no inner scroll, no new focus stop

- **Decision** (`list-pages.css`, scoped to `.favorites-table` and `.inbox-history-table`; markup adds the `inbox-history-table` class, the stripe class stays):
  - Variables (documented Bootstrap ones): `--bs-table-striped-bg: transparent; --bs-table-hover-bg: var(--tp-hover); --bs-table-hover-color: var(--tp-text); --bs-table-active-bg: var(--tp-primary-soft); --bs-table-active-color: var(--tp-text);`. `table-striped` stays in the markup (tests read it) and its effect is gone.
  - Header cells: `--tp-text-sm`, `--tp-weight-semibold`, `--tp-text` on `--tp-surface`, `text-transform: none; letter-spacing: normal`. Body cells: `padding-block: var(--tp-space-3)`, `border-bottom: 1px solid var(--tp-border)`, `overflow-wrap: anywhere`, `vertical-align: middle`; the last row has no bottom border. Rows `min-height: 3rem`; hover and `:focus-within` use `--tp-hover`.
  - `table-layout: auto; width: 100%`, header cells also `overflow-wrap: anywhere`.
- **Measured**: with auto layout both tables fit (no inner scroll) at 768, 992, and 1280 at 100% and 200% text (12 of 12). A fixed layout with percentage columns overflowed at 200% text (Country got the leftover 17 to 24px, inner scroll 25 to 42px), and a fixed 3.75rem select column plus equal columns fit but made Country as wide as Address. Auto layout with `overflow-wrap: anywhere` (which lowers min-content) has no residual overflow.
- **No focusable scroll region**: FR-028 allows a table that cannot fit to scroll inside a named focusable region, but a focusable wrapper adds a focus stop, which FR-002 forbids. The measurements remove the need. Fallback if implementation finds one residual case: add `role="region"`, an accessible name, and `tabindex="0"` to that table's `.table-responsive` and record the added stop in the pull request.
- **Row height**: Favorites rows are about 50px from 768px (owner decision, option B: the name link and address button are small inline links with a 24px minimum target there; the 69 to 75px prototype value was measured with 44px targets and is superseded). History rows are 73px.

### D9 - Favorites: markup deltas and 44px controls

- **Decision** (presentation-only markup, no text, no hook lost):
  - `table` gets `role="table"`, `thead` and `tbody` get `role="rowgroup"`, every `tr` gets `role="row"`, header `th` get `role="columnheader"`, the body `th scope="row"` gets `role="rowheader"`, every `td` gets `role="cell"` (the same explicit-role approach as the 049 itinerary table).
  - City and Country cells get `data-label="City"` and `data-label="Country"` (Name and Address lead; the select cell has none). Empty values render a truly empty `<td></td>`, so `:empty` matches.
  - Each checkbox (header and rows) is wrapped in `<label class="favorites-check">` with the `aria-label` kept on the input: the label is the 44x44 activatable area. The wrapper has no text, so `FavoritesPageTests` (header texts `["", "Name", …]`, cell texts) stays unedited.
  - **Option B (owner-approved)**: from 768px the name link and the address button are small inline links with `min-height: 1.5rem` (24px minimum target) and the checkbox label is 24px by 24px; below 768px, in the stacked state, the name link, address button, and checkbox labels are 44px (`var(--tp-target-min)`). The 44px rules live only in the stacked block, so the desktop row stays about 50px.
  - Tabs: `.favorites-tabs .nav-link { display: inline-flex; align-items: center; min-height: var(--tp-target-min); gap: var(--tp-space-1); }` (the nav already wraps), plus the 049 edge `box-shadow: inset 0 -3px 0 var(--tp-primary)` on `[aria-current="page"]` (primary on page is a tested 3:1 pair) and a forced-colors border; badge text unchanged.
  - Toolbar: `#favorite-search` `min-height: var(--tp-target-min)`; `.favorites-card > .card-header` loses the raised bar and takes `background: var(--tp-page)` for the sticky state (D11).
  - Selected row: `tr.table-active` already toggles; tint is `--tp-primary-soft` (table) or `--tp-primary-soft` with a `--tp-primary` border (card), with the checked box as the non-color cue.
- **Alternatives**: wrapping the name and address in new cells or spans (rejected: edits pinned cell text and the `tbody tr > *` test); `aria-label` on each cell (rejected: restates the value); enlarging the native checkbox by `width`/`height` (rejected: a 44px native glyph is oversized, and `padding` does not enlarge a native checkbox's hit area).

### D10 - Favorites stacked cards below 768px (reuses 049's technique)

- **Decision**: in `@media screen and (max-width: 767.98px)` (the same query 049 uses, so the two never disagree):
  - `table, tbody, tr, td, th` `display: block`; `tbody` a flex column with `gap: var(--tp-space-3)`; `colgroup` hidden; the header row stays in the accessibility tree (`position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%)`) for the four non-select columns, never `display: none`.
  - Row card: 1px `--tp-border`, `--tp-radius-lg`, `--tp-surface-raised`, `--tp-shadow-1`, padding `--tp-space-3` by `--tp-space-4`; `tr` is a grid `var(--tp-target-min) minmax(0, 1fr)` so the checkbox label and the name lead; Address, City, and Country span both columns. Hover and `:focus-within`: `--tp-hover`; selected: `--tp-primary-soft` and a `--tp-primary` border.
  - Address control: `display: inline-flex; width: 100%; min-height: var(--tp-target-min); text-align: start; white-space: normal`.
  - City and Country: grid `minmax(5.5rem, 34%) minmax(0, 1fr)` with `::before { content: attr(data-label); content: attr(data-label) / ""; color: var(--tp-muted); font-size: var(--tp-text-sm); font-weight: var(--tp-weight-semibold); }` (the second declaration gives the caption empty alternative text; the first is the fallback). An empty cell: `display: block; padding: 0` and `::before { content: none; }`, after the grid rule, so it stays in the tree.
  - **Select all** stays visible: the first header cell is `display: block` (not clipped) holding the 44px label, which contains the input and a real `<span class="favorites-select-all-label" aria-hidden="true">Select all</span>` (visible below 768px, `display: none` from 768px). The accessible name stays `aria-label="Select all favorites"` on the input (it contains the visible text, WCAG 2.5.3); the span is `aria-hidden` so it is not announced twice. The `thead th` text for the select cell is therefore "Select all", so one assertion in `FavoritesPageTests` changes (owner decision 3).
- **Caveats** (as in 049 D1): Firefox before 128 and Safari before 17.4 ignore the alt-text syntax on the City and Country captions and read the caption twice; the visual result is the same.
- **Verified**: the Chromium tree in the prototype section above; the plan keeps the same check as a harness test and axe.

### D11 - Sticky toolbar: `top: 0`, `--tp-z-sticky`, from 768px; hamburger clearance 768 to 991

- **Decision** (`Favorites.razor.css`, layout only): from 768px `.favorites-card > .card-header { position: sticky; top: 0; z-index: var(--tp-z-sticky); }` with an opaque `--tp-page` fill (a solid band that rows scroll under); below 768px `position: static`. From 768 to 991.98px the header also gets `padding-inline-start: 3.75rem` (the same inset `EntryPageHeading` reserves for the fixed hamburger), so the search field never sits under it (measured: search starts at 81px, hamburger ends at 52px).
- **Why `top: 0`**: no page chrome is sticky at any width (measured), so `3.5rem` left a 56px strip of scrolling rows above the toolbar. The fixed hamburger is an overlay, not a bar; the inset keeps the field clear of it. Nothing else is above the toolbar.
- **Why `--tp-z-sticky` (900)**: below the top bar (990), sidebar (1000), bottom bar (1010), banner (1020), drawer (1200), and toast (1300) layers, and below modals and the chat button, so the toolbar never paints above chrome, notices, or dialogs (FR-024). The literal 1010 tied the bottom bar.
- **Below 768px** it scrolls with the page: two wrapped rows at large text would fill a quarter of the screen (spec assumption); no bottom-bar interaction exists to test then.
- **Known limit**: when stuck, a one-pixel sliver of a row can show at the rounded table-card corners under the band. The band is `--tp-page` (the page background) and the card corners are 12px; the sliver is page-colored through the corner, so it reads as the page. Accepted.

### D12 - Inbox drafts: flat groups, tinted status line, wrapping action layout

- **Decision**:
  - Flatten the frame (D3); `.inbox-drafts-page > .card.tp-table-card > .card-body { padding: 0 !important; }` (D2); toolbar on the page background, right-aligned, buttons 44px (already).
  - Group heading: `.draft-group h2 { font-size: var(--tp-text-lg); font-weight: var(--tp-weight-semibold); }` (display face already by `base.css`), count pill `.draft-group h2 .badge { border-radius: var(--tp-radius-pill); }`. Spacing already meets FR-031 (24px groups, 16px cards), so no override.
  - Card: `border-radius: var(--tp-radius-lg)` (Bootstrap `.card` radius already bridged), title `h3` `--tp-text-lg` semibold. Secondary lines already use `small text-secondary` (muted, 4.5:1).
  - Status sentence: `p.draft-review-status` becomes a soft tinted line, `padding: var(--tp-space-2) var(--tp-space-3); border-radius: var(--tp-radius-md); font-size: var(--tp-text-sm)`, with `data-tone` pairs `success` (`--tp-success` on `--tp-success-soft`), `info` (`--tp-info` on `--tp-info-soft`), `warning` (`--tp-warning` on `--tp-warning-soft`); all six pairs exist in `PaletteContrastTests` at 4.5:1 in both themes. The existing scoped `.draft-review-status[data-tone="success"] { color }` is removed from `DraftReviewCard.razor.css` (color does not belong in scoped CSS, Principle VIII) and replaced in `list-pages.css`. The icon and text stay, so the state is not color alone.
  - Leg chooser: `.draft-review-card .form-select { min-height: var(--tp-target-min); max-width: 100%; }`; option text longer than the card is clipped inside the control by the native select.
  - Actions (scoped CSS): `.draft-review-body { flex-wrap: wrap; }`, `.draft-review-details { flex: 1 1 14rem; min-width: 0; }`, `.draft-review-actions { flex: 0 0 auto; }`; below 576px `.draft-review-actions { flex: 1 1 100%; }`. Beside the details from 576px, beneath them when 14rem plus the actions does not fit (large text), as FR-035 asks. Spacing between buttons `--tp-space-2` (already `.5rem`).
  - Disabled Add: documented Bootstrap button variables on `.draft-review-actions .btn-primary`: `--bs-btn-disabled-bg: var(--tp-surface); --bs-btn-disabled-color: var(--tp-muted); --bs-btn-disabled-border-color: var(--tp-border-strong); --bs-btn-disabled-opacity: 1;`. Muted on surface is a tested 4.5:1 pair and the border is a tested 3:1 pair, so the disabled button reads and is shaped differently from the enabled fill.
- **Alternatives**: a new bold group header bar (rejected: more chrome, same information); coloring the whole card by readiness (rejected: color-only and noisy).

### D13 - Inbox history: stacked cards, status icon, action cell

- **Decision**: the History table follows D8 (from 768) and D10 (below 768) with these differences: markup adds the same roles, `data-label="From"`, `"Received"`, `"Status"` on the three cells, the class `inbox-history-table` on the table, and `inbox-history-action` on the last `td` (its header stays empty); the Subject cell leads (display face, `--tp-text-lg`, wraps in full) with no caption. The status badge gets a leading `ActionIcon` (`success` for Parsed, `cancel` for Failed, `warning` for Unsupported) inside the existing badge, which keeps its `tp-badge-success|danger|warning` classes and `aria-label`; the pairs are the existing soft-tint pairs. Received uses tabular numerals (already `tabular-nums` through `.table td`). The re-process button keeps `btn btn-sm btn-outline-secondary` and its icon, which already gives 44x44 through `.btn:has(> svg)`; in the card it sits last, start-aligned. An action cell with no button takes no space: `.inbox-history-action:not(:has(.btn)) { display: block; padding: 0; }` (a class plus `:has` is used instead of `:empty` because Razor can leave whitespace text nodes in a cell that holds an `@if`).
- **Why icons by markup**: `FR-039` requires text with an icon; adding a child `svg` leaves the badge text and name unchanged.
- **Shipped refinements (measured at implementation)**: the caption and value pairs are a wrapping flex (caption basis `max(5.5rem, 34%)`), not the Favorites grid, because the grid left a 16px value column at 320px with 200% text and the badge overflowed its card by 16px; the badge is `inline-flex` so the icon stays beside the word; the cell reset and the clipped header cells use the doubled `.inbox-history-table.tp-card-table` selector to beat `components.css`; any other status uses the `info` icon; the badge keeps a `CanvasText` border under forced colors.

### D14 - Tokens and contrast: no new token

- No color token is added, so `tokens.css`, the palette contract, and `PaletteDocumentSyncTests` are untouched. Every new pair is an existing documented pair or a hover mix:
  - text, muted, subtle on `--tp-surface-raised` and `--tp-surface`; link on raised and primary-soft; muted on primary-soft (already in `PaletteContrastTests`);
  - tone on tone-soft for success, info, warning, danger (status line, status badge, state icon: already tested at 4.5:1);
  - tone icon on `--tp-surface-raised` (3:1 needed; tested at 4.5:1);
  - disabled: `--tp-muted` on `--tp-surface` at 4.5:1, `--tp-border-strong` on `--tp-surface` at 3:1;
  - **new tests**: `--tp-text`, `--tp-muted`, `--tp-link` on the `--tp-hover` mix (row hover and stacked-card hover; computed with the same `MixPercents` helper as `TimelineChipContrastTests`), and `--tp-primary` on `--tp-page` for the tab edge (already in `PaletteContrastTests`).
- The date placeholder keeps `--tp-muted` on `--tp-surface-raised` (the field fill), which is a tested 4.5:1 pair; the measured computed color is `rgb(74, 90, 79)` in Day.

### D15 - Forced colors, reduced motion, print

- Forced colors: `.tp-list-state`, stacked row cards, the table region, group count pills, status lines, the selected row, and the tab edge get `border: 1px solid CanvasText` or a `Highlight` edge in `@media (forced-colors: active)` blocks; status lines add `border: 1px solid CanvasText` (their background tint is overridden). Reduced motion: no transition is added; the only motion is the existing `.trip-card` lift inside `prefers-reduced-motion: no-preference`.
- Print (FR-044): every rule in `list-pages.css` is inside `@media screen { … }` (one wrapper per section, so a paper-width print never matches the `max-width: 767.98px` stacked block), and every appearance-changing rule added to a scoped stylesheet is inside `@media screen` too. Every icon the feature adds to markup carries `d-print-none`, so a printed page gains no element. A static test asserts that no top-level rule in `list-pages.css` sits outside `@media screen`, and a Playwright print-emulation case asserts the new hooks keep their pre-existing computed values (table rows stay `table-row`, no tint, no sticky, no card frame change).

### D16 - Markup delta, tests, and the no-edit goal

- **Presentation-only markup** (the complete list, in the contract): `TripsIndex.razor` (`trips-grid` on the row, `trips-pager` on the pager, `tp-list-state` classes and icons on states, one host `div` for the failure fallback); `Favorites.razor` (roles, `data-label`, label wrappers, state classes and icons); `InboxDrafts.razor` (state classes, and the icon the empty state already has); `InboxHistory.razor` (roles, `data-label`, status icon, `inbox-history-table`, `inbox-history-action`, state classes and icons). `TripCard.razor` and `DraftReviewCard.razor` do not change.
- **Existing tests**: exactly two change (owner-approved), each with its reason: `FavoritesPageTests.SavedFavorites_RenderAsTable_AndNameOpensEditModalWithNotes` (header texts: the select cell now holds the visible "Select all" span) and `BrandingPaletteCssTests.StylesheetsLoadInTheDocumentedOrder` (the pinned order gains `dashboard.css` and `list-pages.css`). The audit found no assertion on the Favorites sticky offset, the filter field size, or the History header style. The class names tests read (`trip-card`, `trips-scope-switch`, `trips-filter-card`, `favorites-table`, `tp-card-table`, `table-striped`, `tp-table-card`, `draft-review-card`, `draft-group`, `card-body.p-3`) all stay. The plan lists a watch list and the one test that may need a selector edit if a wrapper's child index changes.

### D17 - Measurements for the spec's success criteria and what each "after" must show

| Criterion | Before | After target |
|---|---|---|
| SC-003 Trips columns at 320, 360, 767 / 768, 900 / 992, 1280 | 1 / 2 / 3, equal heights (187px), gap 16px | same columns and equal heights per row, gap 12px; dashboard rail unchanged |
| SC-004 targets at 360 | search/dates 44px; pager 38px; Favorites search 38, tabs 42, checkboxes 16, name and address 26; History re-process 44 (not measurable) | every control at least 44px high (icon-only 44 wide); checkboxes in a 44x44 label below 768px (24x24 from 768px); Favorites name and address 32px below 768px (owner decision 2026-12-22, was 44px) and 24px inline from 768px; at 1280 Trips fields 44px |
| SC-005 Favorites at 360 / 1280 | table 468 wide in a 334 region (134px inner scroll) / one-line row 43px, striped | stacked card, no scroll, all five values visible / same five columns, rows about 50px, no stripes |
| SC-005 History at 360 / 1280 | 622 in 334 (288px inner scroll) / row 65px, striped | stacked card, no scroll / same five columns, row 73px, no stripes |
| SC-006 Drafts at 320 | frame plus 302px cards at 360, actions 3x44 | flat 336px cards at 360, actions 44px and full card width, count equals card count |
| SC-012 header | 18px, band 64px at 360 and 1280 | identical |
| Sticky toolbar | top 56px with rows above it, z 1010 | top 0, z 900, nothing above it at 768 and up |
| Overflow SC-001 | 0 in every measured state | 0 in every state, including 200% text |
