# Implementation Plan: Trip Surfaces in the Trailhead Look

**Feature**: `049-trip-surfaces-trailhead` | **Date**: 2026-12-20 | **Spec**: [spec.md](spec.md) | **Depends on**: `007`, `009`, `014`, `019`, `027`, `033`, `035`, `038`, `039`, `045`, `046`, `047`

**Working branch**: `049-trip-surfaces-trailhead`, cut from `main` (which contains 046 and 047). Features are not stacked: this branch merges to `main` on completion. The open 048 branch (PR #23) is not an ancestor and nothing here depends on it.

## Summary

Restyle the four things a family opens a trip for (the Overview, the itinerary table, the timeline, and the map) and fix the Trips list sideways scroll. It is presentation only: no route, API, data, authorization, or behavior change. Almost all of it is CSS in `trip-surfaces.css` and, where a rule already lives there, in place in `app.css`; no token, no dependency, no vendored file changes. Five small markup or script touches carry the parts CSS cannot: an optional wrapping-title modifier on `EntryPageHeading`, a counts chip list and an access-chip icon on the trip page, a Today marker and one shared "today" helper in `TripTimeline`, a `tp-trip-map` class on the map canvas, and a token-drawn Leaflet marker in `tripMap.js`.

The itinerary table keeps its real table, six columns, and explicit roles. Below 768px it is presented as one labelled card per item by CSS only, and the stacked captions are made silent for screen readers with `content: attr(data-label) / ""`, so the column headers are the only announcement (research D1). From 768px the table's minimum width drops from 64rem to 43rem with retuned column widths, which removes the inner scroll at 768px, 1100px, and 1280px (measured on the fixture trip; research D2). Timeline chips get a 1px `--tp-muted` border, which clears 3:1 against the lane and the leg band for all 16 swatches in both themes, with no new token and no change to any swatch value (research D3 and [`contracts/contrast-evidence.md`](contracts/contrast-evidence.md)). The map gets an isolated stacking context, phone and desktop heights, 44px controls, and a token-drawn marker with the same tip coordinate and the same popup behavior (research D5). The Trips list overflow has two measured causes, the scope switch's fixed padding and unwrappable badges in the card footer, and a pinned fix for each (research D6).

Decisions, measurements, and rejected alternatives are in [`research.md`](research.md). Markup, CSS hooks, breakpoints, roles, map, and Trips list rules are in [`contracts/trip-surfaces.md`](contracts/trip-surfaces.md); the measured contrast tables are in [`contracts/contrast-evidence.md`](contracts/contrast-evidence.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (Razor components); CSS (custom properties, `light-dark()`, container queries, `:focus-visible`, `isolation`, `forced-colors`); JavaScript ES module (`tripMap.js`).

**Primary Dependencies**: Existing Blazor Web App (interactive server), Bootstrap 5.3.3 (vendored, unedited), vendored Leaflet 1.9.4 (unedited), the 035 tokens, the existing `ActionIcon` set. No package, no font, no icon, no tile provider, no CSS preprocessor.

**Storage**: None. No schema, API, or contract change.

**Testing**: xUnit and bUnit (`TripPlanner.Web.Tests`; static CSS checks in the `Theme` namespace so `ui-quality.yml` runs them), Playwright and axe (`TripPlanner.E2E.Tests`, opt-in through `TRIPPLANNER_E2E_BASEURL`; signed-in cases skip without `TRIPPLANNER_E2E_STORAGESTATE` and `TRIPPLANNER_E2E_TRIP_ID`), and the manual matrix in the quickstart.

**Target Platform**: Evergreen browsers; 320px and up; Azure Container Apps (static files ship in the existing publish output). `content: ... / ""` alt text is Chromium 77+, Safari 17.4+, Firefox 128+; older browsers ignore it and fall back to the plain caption (research D1).

**Project Type**: Web application, Web project and its tests only.

**Performance Goals**: No new request, script, or asset. The marker swaps a 1.5 KB PNG for CSS. One layout pass per section as today.

**Constraints**: Constitution VI-IX; no raw color outside `tokens.css`; no `!important` added; geometry computed by the timeline (item left, width, lane, row height, slot width, track width) does not change; every existing id, `data-testid`, `data-tp-*`, accessible name, and visible text stays; stylesheet order unchanged; `trip-surfaces.css` keeps exactly one `filter:` declaration (the tile pane, pinned by `MapTileFilter_IsDefinedPerResolvedTheme_AndAppliedOnlyToTheTilePane`).

**Scale/Scope**: 3 stylesheets edited (`trip-surfaces.css`, `app.css`, `components.css`), 2 scoped stylesheets edited (`TripDetails`, `TripsIndex`) and 1 extended (`EntryPageHeading`), 4 Razor files edited (small), 1 script edited, 1 design doc, 1 workflow path, 1 instruction block; 2 existing tests edited, 7 test files added.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Domain, stack, Minimal API, PostgreSQL, containers | PASS | PASS | No API, SQL, or container change; Razor, CSS, and one static script only |
| VI Design tokens | PASS | PASS | No token is added or changed, so `tokens.css`, the palette contract, and the sync tests are untouched. Every new color is an existing token (system color keywords appear only inside `forced-colors`). The marker is drawn with `--tp-primary`, `--tp-surface-raised`, `--tp-on-primary`, `--tp-shadow-1`. `NoRawColorLiteralsTests` keeps guarding the new CSS |
| VII Accessibility | PASS | PASS | Per-swatch, per-theme chip contrast computed and enforced (evidence file); forced-colors and reduced-motion blocks for every new surface; 44px phone targets via `--tp-target-min`; table semantics kept exposed with no double announcement; state never color alone (Today marker and outside-leg state carry text and a shape); axe at 360 and 1280 in both themes for Overview, Itinerary Table, Itinerary Timeline, Map, and `/trips` with no new exclusion |
| VIII Bootstrap usage | PASS | PASS | Bootstrap components and utilities kept (nav tabs, button groups, cards, badges, dropdowns); scoped CSS holds layout, global files hold color through tokens; no vendor edit, no `!important`, no jQuery. Leaflet overrides sit after `leaflet.css` in `trip-surfaces.css` and out-rank it by order or one extra class |
| IX Visual language | PASS | PASS | Border-first, one elevation, radius scale, 4/8 spacing, display face for the title, tabular numerals for dates, times, and money, marigold untouched (not used), icons from `ActionIcon`, no emoji; both themes at parity (no theme-only component); print unchanged |
| X Task flow and feedback | n/a | n/a | No save, discard, confirm, or delete flow changes; every action keeps its feedback. Icon-only controls (`+`, toggle) keep their accessible names |
| Design System Constraints (new UI dependencies) | PASS | PASS | None added |
| Development Workflow (independent vertical slice) | PASS | PASS | Presentation only; `main` stays shippable with this feature alone |
| Project instructions (`.github/copilot-instructions.md`) | PASS | PASS | No endpoint, SQL, or identity change; owner scoping untouched; popups render text with `textContent`; markup additions carry no user input; tests added for every observable change; follows `docs/design/design-system.md` (updated here, FR-044) |

No violation, so no amendment. Four additions are listed under Complexity Tracking.

## Design decisions

1. **Keep the markup, change the presentation.** The table, timeline, and map components keep every hook. The only structural additions are one inline marker in the timeline day label, one `ul` of count chips in the existing first card column, one icon inside the access badge, and CSS classes. The existing `TripDetailsTableViewTests` summary-card test passes unedited because the chips sit inside the dates column (research D7).
2. **Stack by CSS, announce once.** Stacked captions are generated content with empty alt text; roles stay explicit; the hidden `thead` stays in the accessibility tree (research D1).
3. **Retune before you scroll.** A lower table minimum, tuned column shares, and a container-query padding step shrink the inner-scroll range to a sliver (research D2). The region stays focusable and named for the sliver that remains (FR-016).
4. **One border token for every chip.** `--tp-muted` clears 3:1 against both the lane and the band in Day and Night for all 16 swatches; the 4px swatch edge stays as identity, not as the boundary (research D3).
5. **One "today".** `TripTimeline` gets one private `Today` read used by `TodayInRange`, `GoToTodayAsync`, and the new marker, so the marker and the Jump to date shortcut cannot disagree (research D4).
6. **Isolate the map.** `isolation: isolate` on every Leaflet container keeps Leaflet's 200 to 1000 pane and control layers inside the map, below the sticky header, the 047 bar, dropdowns, and notices, with no new fixed offset (research D5).
7. **Draw the marker from tokens.** `L.divIcon` with a CSS teardrop replaces the PNG; the tip stays on the coordinate; Leaflet's own marker behavior (focusable, `role="button"`, Enter opens the popup) is unchanged (research D5).
8. **Scope the map sizing.** The Favorites place modal shares `.tp-map-canvas`, so the trip-page heights hang off a new `.tp-trip-map` modifier; the base class only moves to tokens (research D5).
9. **Fix the cause, then pin it.** The Trips list has two causes; each gets a CSS rule and a static test, plus a signed-in browser check at 320px and 200% text (research D6).
10. **Tests prove behavior and measure presentation.** Hooks are inventoried, contrast is computed in tests (token math) and re-measured in the browser from computed styles (cascade), and the stacked tree is read from the browser's accessibility tree (research D13).

## Project Structure

### Documentation (this feature)

```text
specs/049-trip-surfaces-trailhead/
├── spec.md
├── plan.md
├── research.md
├── quickstart.md
├── checklists/requirements.md
└── contracts/
    ├── trip-surfaces.md        # surfaces, markup, CSS hooks, breakpoints, roles, timeline rules, map contract, Trips list fix
    └── contrast-evidence.md    # measured tables per swatch and theme, and the other changed pairs
```

No `data-model.md`: nothing persisted or loaded differently; the counts are read from the trip the page already holds. No API contract: no HTTP interface changes. `tasks.md` is produced by `/speckit.tasks`.

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Components/Shared/EntryPageHeading.razor           # + optional WrapTitle parameter -> class entry-page-heading-wrap (no DOM shape change)
  Components/Shared/EntryPageHeading.razor.css       # wrap/clamp rules for the modifier; breadcrumb under the title below 768px
  Components/Pages/Trips/TripDetails.razor           # WrapTitle on the trip heading; counts chips; icon in the access chip; d-print-none on new chips
  Components/Pages/Trips/TripDetails.razor.css       # layout only: counts row, tab and toolbar targets, card spacing
  Components/Pages/Trips/TripsIndex.razor.css        # scope switch wraps and shrinks (root cause 1)
  Components/Timeline/TripTimeline.razor             # Today helper, Today marker, aria-current on the day; inline --ttl-label-w removed (research D10)
  Components/Trips/TripMap.razor                     # canvas gains class tp-trip-map
  Components/Trips/TripItineraryTable.razor          # no change (all hooks and data-label cells already exist)
  wwwroot/css/trip-surfaces.css                      # stacked cards, chips, Today marker, count chips, map frame, controls, popup, marker, stacking
  wwwroot/css/app.css                                # in place: table desktop rules, timeline grid and headers, .tp-map-canvas, no zebra
  wwwroot/css/components.css                         # .trip-card .badge wraps (root cause 2)
  wwwroot/js/tripMap.js                              # divIcon marker, aria-label "Marker"; popup content code unchanged
docs/design/design-system.md                         # trip-surface rules (FR-044)
.github/workflows/ui-quality.yml                     # path filter adds the 049 contracts
.github/copilot-instructions.md                      # SPECKIT block -> 049 plan (done in the planning step)
tests/
  TripPlanner.Web.Tests/Theme/
    TripSurfacesTrailheadStylesTests.cs              # new: table, timeline, map, Trips list, forced colors, reduced motion, print scope
    TimelineChipContrastTests.cs                     # new: 16 swatches x 2 themes, lane and band, icon, focus, attribution, Today
    TripSurfaceStylesTests.cs                        # updated: 64rem assertion, one 767.98px block lookup
    PaletteContrastTests.cs                          # updated: + link and muted on surface-overlay (popup)
  TripPlanner.Web.Tests/Timeline/
    TripTimelineTodayMarkerTests.cs                  # new: present, absent, aria-current, helper agreement, label width
  TripPlanner.Web.Tests/Trips/
    TripOverviewCountsTests.cs                       # new: counts text, icon, singular and plural, zero, access chip icon, summary card shape
    TripSurfaceHooksTests.cs                         # new: inventory of every hook that must survive
  TripPlanner.E2E.Tests/
    TripSurfacesHarnessTests.cs                      # new, visitor-safe: chips (16 x 2 themes), stacked table tree, map frame, controls, popup, marker, stacking
    TripSurfacesFlowTests.cs                         # new, signed-in: sections at 360/768/1280, scans, reflow at 320 and 200%, Trips list, bar layering, print
```

**Structure Decision**: Web project and its tests only; dependency direction unchanged. No new folder. New CSS goes in `trip-surfaces.css` with a labelled section per surface, except where a selector already lives in `app.css`, which is edited in place because `app.css` loads after `trip-surfaces.css` and would otherwise override a rule added earlier at equal specificity.

## Requirement coverage

| Requirements | Delivered by | Checked by |
|---|---|---|
| FR-001, FR-002, FR-003, FR-043 | No behavior code touched; hooks kept; new elements `d-print-none`; stacked and card rules scoped to `.tp-itinerary-grouped`, `.ttl`, `.leaflet-container`, none of which the print route renders | `TripSurfaceHooksTests`, all existing suites unedited except the two listed, `PrintTripFlowTests`, print assertions in `TripSurfacesFlowTests` |
| FR-004, FR-005, FR-009 | `WrapTitle` modifier; display face; wrap and clamp; counts after dates; card spacing | `TripOverviewCountsTests`, `TripSurfacesTrailheadStylesTests`, E2E reflow at 320px with a 150-character name |
| FR-006 | Counts `ul` from `_trip.Legs.Count` and `_trip.TrackedItems.Count` | `TripOverviewCountsTests` |
| FR-007, FR-042 | Tab, toggle, step, jump, Add, More targets and wrapping in scoped CSS | `TripSurfacesTrailheadStylesTests`, E2E target sizes at 360px and 200% text |
| FR-008 | Card tokens, chips with icon and text | Static tests, axe |
| FR-010, FR-011, FR-012, FR-016 | Table rules and container-query padding in `app.css`, retuned columns | `TripSurfacesTrailheadStylesTests`, E2E region versus table width at 768, 1100, 1280 |
| FR-013, FR-014, FR-015, FR-017 | Stacked card block in `trip-surfaces.css`; `/ ""` captions; roles unchanged | Harness tree check, axe at 360px, E2E role counts and target sizes on a 40-item trip |
| FR-018 to FR-025 | Timeline rules, Today marker, label width fix | `TimelineChipContrastTests`, browser-computed contrast over 16 swatches, `TripTimelineTodayMarkerTests`, geometry assertions |
| FR-026 to FR-035 | Map section of `trip-surfaces.css`, `app.css`, `tripMap.js` | `TripSurfacesHarnessTests` (both themes), `TripSurfacesFlowTests` (heights, bar layering, Tab pass-through) |
| FR-036 | Scope switch and card badge fixes | Static tests, E2E `/trips` at 320px and 200% in both scopes |
| FR-037, FR-038, FR-039 | Tokens only; forced-colors and reduced-motion blocks | `NoRawColorLiteralsTests`, `ImportantUsageTests`, forced-colors and reduced-motion cases |
| FR-040, FR-041 | `min-width: 0` wrapping chain, existing content bottom space, sidebar-state viewports | Reflow cases at 320, 360, 768, 992, 1280 |
| FR-044 | `design-system.md` section | Review; links resolve |
| FR-045, FR-046, FR-047 | The test plan below | n/a |
| FR-048 | [`quickstart.md`](quickstart.md) manual record | Filled in at implementation |

## Implementation outline (input to `/speckit.tasks`)

Order matters where noted.

1. **Baselines**: with the app running, record the "before" numbers in the quickstart (table region widths, chip and map sizes, Trips list overflow, timeline chip left/width/top for the fixture trip) so the pull request can show before and after and the geometry check has a reference.
2. **Trips list fix** (smallest, independent): scope switch rules in `TripsIndex.razor.css`, `.trip-card .badge` in `components.css`, static tests, E2E reflow case.
3. **Table**: `app.css` in-place desktop rules (columns, padding, header, tabular numerals, no zebra, hover and focus-within); `trip-surfaces.css` stacked card block with `/ ""` captions and 44px targets; update `TripSurfaceStylesTests`; harness tree and axe checks.
4. **Timeline**: `app.css` in-place grid, header, label, and line rules; `trip-surfaces.css` chip, Today, and forced-colors rules; `TripTimeline.razor` Today helper, marker, `aria-current`, label-width inline removal; chip contrast tests and the 16-swatch browser check.
5. **Map**: `app.css` `.tp-map-canvas`; `TripMap.razor` class; `trip-surfaces.css` frame, heights, controls, popup, stacking, marker; `tripMap.js` `divIcon` and `aria-label`; harness checks in both themes and the bar-layering check.
6. **Overview and page frame**: `EntryPageHeading` modifier and CSS; `TripDetails` counts chips, access icon, toolbar targets, tab marker; hooks and counts tests.
7. **Docs and workflow**: `design-system.md`; `ui-quality.yml` path.
8. **Verify and hand off**: `dotnet build TripPlanner.slnx`; Theme, Timeline, and Trips tests; full Web tests; the opt-in E2E set with the storage state and fixture trip; the manual matrix including a real phone at 200% text; fill the quickstart record; list every edited test with its reason in the pull request.

## Test plan

### Existing tests that change

| Test | Change | Why it is not a loosening |
|---|---|---|
| `TripSurfaceStylesTests.StackedTable_OnlyAppliesBelowTheTabletBreakpoint_AndKeepsHeadersAccessible` | `min-width: 64rem;` becomes `min-width: 43rem;`; the stacked block is read with a regex for the first `@media screen and (max-width: 767.98px)` block instead of `Split(...)[1]` so a second block cannot shift the index; add `attr(data-label) / ""`; the `:empty` assertion changes from `display: none` to the keep-in-tree rule (`display: block; padding: 0;` plus `::before { content: none; }`, still after the grid rule) | The 64rem value is the presentation value the spec lets change. `display: none` on an empty cell removes it from the accessibility tree, so later cells in that row would be read under the wrong column header; the new rule still shows no lone caption and still omits the cell visually (spec scenario 3.6), and the test now also guards the tree. `attr(data-label)` and `clip-path: inset(50%)` stay |
| `PaletteContrastTests` | Add `{ "link", "surface-overlay", 4.5 }` and `{ "muted", "surface-overlay", 4.5 }` | New coverage for popup text; no pair removed |

These stay unedited and green, which is the evidence that behavior did not change (SC-002): `TripSurfaceStylesTests.TimelineChip_UsesBorderAndTextTokens_WithNoBrightnessFilter`, `MapTileFilter_IsDefinedPerResolvedTheme_AndAppliedOnlyToTheTilePane`, `LeafletPopupsAndControls_UseThemeTokens`, `OldChipRules_AreGoneFromAppCss`, `TripTimelineCssTests`, `TripDetailsTableViewTests.DescriptionAndTravelDatesAppearAboveTabsWithActionsInSecondCardColumn`, `TripTimelineChipTests`, `TripMapTests`, `TripItineraryTableStackedTests`, `TripMapRenderingTests`, and `TripPageNavigationFlowTests`. Two constraints they impose: `app.css` must not contain `.ttl-item {`, and `trip-surfaces.css` must contain exactly one `filter:` declaration. `--ttl-item-h` is kept so `TripTimelineCssTests.ItemBar_IsNotFullRowHeight` does not change. The spec's list names `TripTimelineCssTests` (item height tokens) as a possible edit; it is not needed.

### New unit and rendering tests (xUnit, bUnit)

| Test class | Cases |
|---|---|
| `TripOverviewCountsTests` | Chips render for legs and items with `ActionIcon` `leg` and `item`; text "0 legs", "1 leg", "3 legs", "0 items", "1 item", "12 items"; shown on the Overview, Itinerary, and Map tabs; the dates column still holds `.trip-travel-dates` with its exact text and the card row still has two children; the access chip for a Viewer and a Collaborator has an icon and its text; the heading carries `entry-page-heading-wrap`; counts chips are `d-print-none` |
| `TripTimelineTodayMarkerTests` | A trip whose range includes `DateOnly.FromDateTime(DateTime.Now)` shows exactly one `.ttl-today` inside today's `.ttl-day-label` with text "Today" and `aria-current="date"` on that `.ttl-day`; a trip in the past shows none and no `aria-current`; `TodayInRange` and the marker agree; the marker is `d-print-none`; `.ttl-day-label` stays the first child of `.ttl-day` (the script relies on it); the rendered `.ttl` has no inline `--ttl-label-w` and keeps `--ttl-slot-w:26px` |
| `TripSurfaceHooksTests` | One render each of Overview, Itinerary (Table), Itinerary (Timeline), and Map for the representative trip; asserts every id (`item-*`, `leg-*`, `tp-table-edit-*`, `tp-table-add-*`, `unassigned-items`), `data-testid` (`trip-add-menu`, `trip-more-menu`, `unassigned-list`, `unassigned-item`, `unassigned-leg-select`, `unassigned-assign`, `leg-mode`, `leg-confirmation`, `leg-travel-cost`, `trip-scope-switch`), `data-tp-edit` and `data-tp-leg` values, and accessible names (`Trip sections`, `Itinerary view`, `Step timeline by day`, `Jump to date in the trip`, `Itinerary table`, `Trip details`, `Trip map`, `Map of trip locations`, `Refresh map`) listed in the contract are still rendered; the map canvas carries `tp-map-canvas tp-trip-map`; the Favorites modal canvas does not carry `tp-trip-map`; focusable elements appear in the same document order as the baseline list |

### Static CSS and script tests (`Theme` namespace, run by `ui-quality.yml`)

`TripSurfacesTrailheadStylesTests` follows `BottomNavStylesTests` and `TripSurfaceStylesTests` (read the files, assert structure):

- **Table**: `app.css` has no `nth-child(odd)` row background for `.tp-itinerary-item`; header rule has `--tp-text-sm`, `--tp-weight-semibold`, no `text-transform: uppercase` and no `letter-spacing` for `.tp-itinerary-grouped thead th`; `font-variant-numeric: tabular-nums` covers the Start, End, and Cost cells; column shares sum to 100; vertical padding uses `--tp-space-3`; hover and `:focus-within` use `--tp-hover`; the wide rule is `min-width: 43rem` inside `@media (min-width: 768px)`.
- **Stacked**: the stacked block is inside `@media screen and (max-width: 767.98px)`, uses `display: block` on table, `tbody`, `tr`, `td`; `::before` has `content: attr(data-label)` then `content: attr(data-label) / ""`; `thead` is clipped not `display: none`; empty cells are not `display: none`; the title cell has no caption; 44px rules for the title link, row add, toggle, and assign controls.
- **Timeline**: `.ttl-item` border is `1px solid var(--tp-muted)`; hover and `:focus-visible` use a `var(--tp-text)` border and a focus outline with negative offset; no `filter`; `--ttl-item-h` and the other geometry variables are not redeclared in `trip-surfaces.css`; `.ttl-today` exists with print hiding and a forced-colors block; hour lines use `--ttl-line`, day lines `--ttl-line-day`; `app.css` declares `--ttl-label-w: 168px` at `max-width: 576px`.
- **Map**: `.leaflet-container` has `isolation: isolate`; `.tp-map-canvas` border and radius use tokens (no `--bs-border-color`); `.tp-trip-map` heights as in the contract (`clamp(20rem, 65dvh, ...)` with `--tp-bottom-nav-offset` below 768px, `clamp(30rem, 70vh, 60rem)` from 768px); control and close-button 44px rules inside the phone media query; the marker block uses `--tp-primary`, `--tp-surface-raised`, `--tp-on-primary`, `--tp-shadow-1`; `trip-surfaces.css` still has exactly one `filter:`.
- **Trips list**: `TripsIndex.razor.css` scope switch has `flex-wrap: wrap`, `min-width: 0` on the links, and no `padding-inline: 1.25rem` outside a `min-width: 576px` query; `components.css` has `.trip-card .badge` with `white-space: normal`.
- **Conditions**: every new surface has a `forced-colors: active` rule; every new transition is inside `prefers-reduced-motion: no-preference`; new rules are scoped to selectors the print route does not render.
- **Script**: `tripMap.js` uses `L.divIcon`, passes only constant strings in `html`, never uses `innerHTML` with data, and sets `aria-label` to "Marker".

`TimelineChipContrastTests` (the existing `Wcag` helper, parsing percentages from `tokens.css` and the rules from `trip-surfaces.css`):

- For each of the 16 swatches and both themes, with chip fill `Mix(swatch, surface-raised, 18% Day / 22% Night)`: `--tp-text` on fill at least 4.5; `--tp-warning` on fill at least 3; `--tp-focus` on fill at least 3.
- Boundary: the chip border token resolved from the `.ttl-item` rule (`--tp-muted`) at least 3 against the lane (`--tp-surface-raised`) and the band (`Mix(--tp-primary, --tp-surface-raised, 22% Day / 40% Night)`, percentages parsed from the `--tp-timeline-band` declaration); hover border (`--tp-text`) at least 3 against both.
- Marker: `--tp-primary` on `--tp-surface-raised` at least 3 (already in `PaletteContrastTests`), `--tp-on-primary` on `--tp-primary` at least 4.5.
- Attribution: `--tp-muted` and `--tp-link` on `Mix(--tp-surface-raised, tile, 85%)` for tile `#000000`, `#808080`, and `#FFFFFF`, at least 4.5, in both themes.
- Today pill: `--tp-on-primary` on `--tp-primary` at least 4.5; `--tp-text` on `--tp-primary-soft` at least 4.5.

### E2E tests (`TripSurfacesHarnessTests`, visitor-safe; `TripSurfacesFlowTests`, signed in)

Convention as in `InboxReviewFlowTests` and `BottomNavigationTests`: signed-in cases use `[SignedInAppUnderTestFact]` and `[SignedInAppUnderTestTheory]` with `NewSignedInPageAsync`; the harness cases use `[AppUnderTestFact]` and inject a minimal skeleton into the app's `/` page, as `TripMapRenderingTests` does, so the real stylesheets apply and no sign-in is needed. Theme by cookie plus `EmulateMediaAsync`, as `AccessibilityScanner` does. 200% text by `html { font-size: 200%; }`, as `BottomNavigationTests` does.

| Case | Viewports | Auth |
|---|---|---|
| Timeline chip for each of 16 colors in a skeleton `.ttl` lane and band: computed title text 4.5, computed border 3 against lane and band, outside-leg icon 3, all from `getComputedStyle` | 1280 (and 360) | out |
| Stacked table skeleton at 360: `table`, `rowgroup`, 6 `columnheader`, `row`, 6 `cell` per row by role; a CDP `Accessibility.getFullAXTree` read shows no cell name that starts with its own column label; no horizontal scroll at 320; axe clean; at 768 the same skeleton is a real table (`display: table`) | 320, 360, 768 | out |
| Map: frame, canvas, controls (44px below 768, at least 24px above), popup (token colors, fits at 320, close 44px, Open item 44px), attribution visible, marker 44px box, tip on the coordinate, Enter and click open the popup, tile filter only on the tile pane, Day and Night | 320, 360, 1280 | out |
| Map stacking: a fixed probe element at `var(--tp-z-bottom-nav)` placed over the map controls wins `document.elementFromPoint`; same for a sticky element at `var(--tp-z-topbar)` | 360 | out |
| Reduced motion and forced colors for the harness chips, table, map | 360 | out |
| Trip page Overview, Itinerary Table, Itinerary Timeline, Map at 360, 768, 1280: no sideways page scroll; at 320 and at 200% text the same; a long title renders within its container | 320, 360, 768, 1280 | in |
| Table at 768, 1100, 1280: region client width at least table width (no inner scroll) except the documented 992px expanded-sidebar range; six columns in order; at 1280 the Cost column is visible without scrolling | 768, 1100, 1280 | in |
| Table at 360 on a trip with 40 or more items: every row action at least 44px (icon-only 44 by 44); roles and counts; Assign control and button 44px for an unassigned item | 360 | in |
| Timeline at 360 and 1280: chip geometry (left, width, top) identical to the baseline recorded before the change; label column 168px at 360; Today marker present only when today is in range; day header stronger than hour labels | 360, 1280 | in |
| Map section at 360x640 and 1280x800: canvas 320 to viewport minus bar at 360, at least 480 at 1280; Tab from Refresh through the map to the next control in a finite number of presses; with the map under the 047 bar, a tap on a bar tab hits the bar | 360, 1280 | in |
| axe scans of Overview, Itinerary Table, Itinerary Timeline, Map, and `/trips` in both themes with no new exclusion | 360, 1280 | in |
| `/trips` at 320, and at 320 with 200% text, in My trips and Shared with me: scroll width not above client width; scope links at least 44px and share the width | 320 | in |
| Print route of the fixture trip: no `.tp-itinerary-grouped`, no `.ttl-today`, no count chips; `PrintTripFlowTests` unchanged | 1280 | in |
| Forced colors: table dividers, stacked cards, chips, Today marker, map frame, controls, popup, marker keep a boundary; reduced motion: zero new transition time | 360 | in |
| Behavior parity: existing `TripPageNavigationFlowTests`, `InPlaceEditFlowTests`, `TripUpdatesOverviewFlowTests`, `TripMapRenderingTests`, `TripTableViewFlowTests`, `Timeline*FlowTests`, `TripLocationMapFlowTests` run unchanged | as written | as written |

Signed-in cases read the fixture trip from `TRIPPLANNER_E2E_TRIP_ID`. Two cases need data the fixture may not hold (a 40-item leg, a 150-character name): they create it through the API the existing flow tests use inside the test and delete it afterwards, or skip with a stated reason when it cannot be created. The fixture is "E2E Fixture (safe to delete)" with 10 items, so the stacked-card target check can also run on it for the first assertions.

## Risks

- **Stacked-caption alt text is not universal.** Firefox before 128 and Safari before 17.4 ignore `content: ... / ""`, so the caption is also read there. The fallback declaration keeps the cards correct and sighted; the double announcement is the only cost, and those versions are old (research D1).
- **Tight Night boundary.** `--tp-muted` against the Night leg band is 3.08:1. It passes, but a palette retune can break it; the contrast test fails first and names the pair (research D3). The fallback is `light-dark(var(--tp-muted), var(--tp-text))` for the chip border (5.61:1 in Night).
- **Timeline label width changes at phone widths (approved).** The documented 168px rule never applied because an inline custom property beat it; removing the inline value makes 168px real at 576px and below (research D10, open question 2, owner-approved). Chip positions are unaffected (they are track-relative); the script reads the computed value.
- **Marker keyboard behavior (approved).** Space does not open a popup today, whatever the spec says; Enter and click do. The plan preserves that and pins it (open question 1, owner-approved).
- **The marker and controls are shared with the Favorites place map.** Marker and control styling is global (`.leaflet-container`), so the Favorites map changes with it; its canvas size does not (research D5).
- **Server-local "today".** The existing Today shortcut and the new marker both use the server's local date. The marker cannot disagree with the shortcut, but both can differ from a traveler's date near midnight. Not changed here.
- **Merge with 048.** 048 adds `dashboard.css` and touches `docs/design/design-system.md` and `TripCard`'s heading id; 049 touches `design-system.md`, `components.css`, and `trip-surfaces.css`. A textual merge in `design-system.md` is likely; there is no functional dependency. 049 adds no token, so `tokens.css` cannot conflict. `.trip-card .badge` wrapping also improves the dashboard's card use.
- **Fixture coverage.** The fixture trip has no 150-character name and not 40 items; those checks create their own data or skip with a reason (see test plan).
- **Measurements came from a running build.** The "before" numbers in research were measured on the locally running app (main plus 047). Re-record them at step 1 of the outline on the branch under test.

## Complexity Tracking

| Addition | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| Optional `WrapTitle` parameter on the shared `EntryPageHeading` | FR-004 needs a wrapping title on the trip page only; the shared heading is one line with an ellipsis for every other page, and at 360px the trip title is clipped to one letter beside the breadcrumb today (measured) | Changing the shared rule restyles every page; a second title in the summary card duplicates the `h1` |
| `L.divIcon` marker in `tripMap.js` | Leaflet's default marker is a PNG that cannot take tokens, cannot be 44px, and cannot flip with the theme (FR-031) | A CSS-only restyle of the `img` cannot recolor a bitmap; a data-URI SVG would carry raw colors, against Principle VI |
| Today helper and marker in `TripTimeline.razor`; inline `--ttl-label-w` removed | FR-024 asks for the marker with the shortcut's check; FR-025 asks for a 168px label column that is dead today | A marker computed in script could disagree with the shortcut; leaving the inline width keeps 220px on a 360px screen (114px of track) |
| `.tp-trip-map` class on the trip canvas | The Favorites place modal shares `.tp-map-canvas`; trip heights must not change its map | Scoping by ancestor needs a wrapper element and a markup restructure |

## Open questions (resolved, owner-approved 2026-12-20)

1. **Space on a map marker**: preserve exactly. Click and Enter open the popup as today; Space is not added and a harness test pins that it does not open it (research D11).
2. **Timeline label column at phone widths**: make 168px real below 577px by removing the inline `--ttl-label-w` (research D10). Chip positions are unchanged.
