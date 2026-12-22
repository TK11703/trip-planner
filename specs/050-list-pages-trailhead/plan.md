# Implementation Plan: List Pages in the Trailhead Look

**Feature**: `050-list-pages-trailhead` | **Date**: 2026-12-21 | **Spec**: [spec.md](spec.md) | **Depends on**: `016`, `021`, `030`, `035`, `037`, `039`, `044`, `045`, `046`, `047`, `048`, `049`

**Working branch**: `050-list-pages-trailhead`, cut from `main` (which contains 046 to 049). Features are not stacked: this branch merges to `main` on completion. The open pull requests for docs (#27), the trip header size (#28), and the E2E seeds and skip-link fix (#29) are independent; nothing here depends on them, and the `Seed/` scripts they add are neither needed nor included.

## Summary

Give the four pages a family opens to find and manage things (the Trips list with My trips and Shared with me, Favorites, the Inbox draft review, and the Inbox history) the same calm, airy Trailhead presentation as Home and the trip page, phone first. It is presentation only: no route, API, data, authorization, query value, or behavior change.

Almost all of it is CSS in one new global stylesheet, `list-pages.css` (research D1), plus small edits to three scoped stylesheets. The structure of each page is kept:

- **Trips** keeps its Bootstrap grid (already 1, 2, and 3 columns at the dashboard's breakpoints with equal heights). The gap becomes the dashboard's `--tp-space-3`, the name clamps at two lines, the dates take tabular numerals, the pager and every filter field reach 44px, and the date columns get a minimum width from 992px so a date value no longer clips. `TripCard` is not touched (research D4 to D6).
- **Favorites and History** stay real tables with the same five columns from 768px, made airy (semibold sentence-case header, 12px cell padding, soft dividers, no stripes, hover tint). Below 768px they become one card per row by CSS only, reusing 049's technique: explicit roles, `data-label` captions with empty alternative text (`content: attr(data-label) / ""`), a clipped header that stays in the accessibility tree, empty cells kept in the tree, and "Select all" kept visible as a real labelled span. The tables are never given a focusable scroll region: auto layout with wrapping fits them at 768, 992, and 1280 at 100% and 200% text (measured), so the feature adds no focus stop (research D8 to D10, D13).
- **Favorites toolbar** becomes sticky from 768px at `top: 0` on the `--tp-z-sticky` layer (the old literal `3.5rem` and `1010` left a 56px strip of scrolling rows above it and tied the bottom bar), with a 3.75rem start inset from 768px to 991px to clear the fixed hamburger. Below 768px it scrolls with the page (research D11).
- **Inbox drafts** loses its framing card by CSS (the draft cards become the only raised surfaces), gets display-face group headings with pill counts, a soft-tint status sentence from the existing success, info, and warning pairs, a leg chooser and actions at 44px, and an action layout that sits beside the details from 576px and drops beneath them when 14rem would not fit (research D3, D12).
- **All four pages** share one state pattern, `tp-list-state` (a raised surface, an icon, the dashboard's spacing), for empty, no-match, loading, and failure states (research D7).

The measured findings and rejected alternatives are in [`research.md`](research.md); the markup deltas, CSS hooks, values, and hook inventory are in [`contracts/list-pages.md`](contracts/list-pages.md); the manual and before-and-after record is [`quickstart.md`](quickstart.md). No token, dependency, font, vendored file, route, or API changes.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (Razor components, markup-only edits); CSS (custom properties, `light-dark()`, `:has()`, media queries, `forced-colors`).

**Primary Dependencies**: Existing Blazor Web App (interactive server), Bootstrap 5.3.3 (vendored, unedited), the 035 tokens, the existing `ActionIcon` set. No package, no font, no icon, no CSS preprocessor, no script.

**Storage**: None. No schema, API, or contract change; no new request on any page.

**Testing**: xUnit and bUnit (`TripPlanner.Web.Tests`; static CSS checks in the `Theme` namespace so `ui-quality.yml` runs them), Playwright and axe (`TripPlanner.E2E.Tests`, opt-in through `TRIPPLANNER_E2E_BASEURL`; signed-in cases skip without `TRIPPLANNER_E2E_STORAGESTATE`), and the manual matrix in the quickstart.

**Target Platform**: Evergreen browsers; 320px and up; Azure Container Apps (the new file ships in the existing publish output). `content: ... / ""` alternative text is Chromium 77+, Safari 17.4+, Firefox 128+; older browsers ignore it and fall back to the plain caption (research D10).

**Project Type**: Web application, Web project and its tests only.

**Performance Goals**: One extra stylesheet request on first load (about 10 KB, cached). No new script or asset. Stacking is CSS only: 100 trips, several hundred favorites, and 50 drafts render with no script.

**Constraints**: Constitution VI to X; no raw color outside `tokens.css`; no new color token; at most one `!important`, with a same-line reason; every existing id, `data-testid`, `data-tp-*`, `data-*`, accessible name, class name that tests read, and visible text stays; document order of focusable elements unchanged; all new rules `@media screen`.

**Scale/Scope**: 1 stylesheet added (`list-pages.css`), 3 scoped stylesheets edited (`TripsIndex`, `Favorites`, `DraftReviewCard`), 4 Razor pages edited (small, markup only), `App.razor` (one link), 1 design doc, 1 workflow path, 1 instruction block; 6 test files added, 2 existing tests edited (listed below).

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I to V Domain, stack, Minimal API, PostgreSQL, containers | PASS | PASS | No API, SQL, or container change; Razor markup and CSS only |
| VI Design tokens | PASS | PASS | No token added or changed, so `tokens.css`, the palette contract, and the sync tests are untouched; every color is an existing token (system color keywords only inside `forced-colors`); `NoRawColorLiteralsTests` globs the new file |
| VII Accessibility | PASS | PASS | 44px targets via `--tp-target-min`; table semantics kept with explicit roles and silent captions, verified by the browser accessibility tree and axe; no new focus stop; status lines, badges, and states carry an icon and text (not color alone); forced-colors and reduced-motion handled; pairs enforced by tests, including the new hover mixes; 20 axe combinations with no new exclusion |
| VIII Bootstrap usage | PASS | PASS | Bootstrap grid, tables, buttons, badges, and alerts stay; customization is by documented `--bs-*` variables (`--bs-gutter-*`, `--bs-table-*`, `--bs-btn-disabled-*`); one `!important`, to beat Bootstrap's own `!important` `.p-3`, with a same-line reason (research D2); scoped CSS holds layout only (the color rule moves out of `DraftReviewCard.razor.css`) |
| IX Visual language | PASS | PASS | Border-first raised surfaces, one elevation, the radius scale, 4/8 spacing, display face for headings, tabular numerals for dates and times, marigold unused, icons from `ActionIcon`, no emoji; both themes at parity; print unchanged (screen-only rules, `d-print-none` icons) |
| X Task flow and feedback | n/a | n/a | No save, discard, confirm, or delete flow changes; every confirmation, notice, and per-draft message keeps its place and text; icon-only controls keep their accessible names |
| Design System Constraints (new UI dependencies) | PASS | PASS | None added |
| Development Workflow (independent vertical slice) | PASS | PASS | Presentation only; `main` stays shippable with this feature alone |
| Project instructions (`.github/copilot-instructions.md`) | PASS | PASS | No endpoint, SQL, identity, or ownership change; no user input reaches markup beyond what Razor already encodes; tests added for every observable change; follows `docs/design/design-system.md` (updated here, FR-045) |

No violation, so no amendment. Four additions are listed under Complexity Tracking.

## Design decisions

1. **One new stylesheet, screen only.** Shared color, surface, table, stacked-card, and state rules live in `list-pages.css` after `dashboard.css` (research D1); every top-level rule is inside `@media screen`, so print is unchanged (D15).
2. **Flatten frames, do not remove them.** The `tp-table-card` frame on Favorites, History, and Drafts is neutralized by page-scoped selectors, so the markup, classes, and pinned tests stay and the blocks inside become the surfaces (D3).
3. **Keep the Trips structure; change the rules.** The grid, `TripCard`, the scope switch, and the filter form keep their markup; the card rules are scoped under `.trips-grid` so the dashboard rail and every other card are unaffected (D4, D5).
4. **One state pattern.** `tp-list-state` plus a decorative `ActionIcon`, added next to the existing Bootstrap classes, with a host `div` for the shared `PublicContentFallback` (D7).
5. **Tables that never scroll.** Auto layout and `overflow-wrap: anywhere` fit both tables at every width from 768px and at 200% text, so no focusable region is needed (D8).
6. **Stack by CSS, announce once.** Explicit roles, `data-label` captions with empty alternative text, a clipped header that stays in the tree, empty cells kept, and a visible "Select all" span (a real element, D9, D10).
7. **A sticky toolbar that fits the real chrome.** `top: 0`, `--tp-z-sticky`, hamburger clearance, scrolling with the page below 768px (D11).
8. **Status by icon, text, and tint.** The draft status sentence and the history status badge use the existing soft-tint pairs with an icon (D12, D13).
9. **Tests measure the presentation.** Static rule tests, a hooks inventory, contrast math including hover mixes, a CDP accessibility-tree check, injected-DOM harness cases for data the account lacks, and signed-in flows with before and after numbers (test plan).

## Project Structure

### Documentation (this feature)

```text
specs/050-list-pages-trailhead/
├── spec.md
├── plan.md
├── research.md
├── quickstart.md
├── checklists/requirements.md
└── contracts/
    └── list-pages.md      # markup deltas, CSS hooks and values, breakpoints, stacked-table ARIA, sticky toolbar, Inbox cards, filter sizing, hook inventory
```

No `data-model.md`: nothing persisted or loaded differently. No API contract: no HTTP interface changes. `tasks.md` is produced by `/speckit.tasks`.

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Components/App.razor                                 # + <link rel="stylesheet" href="@Assets["css/list-pages.css"]" /> after dashboard.css
  wwwroot/css/list-pages.css                           # new: state pattern, Trips grid and pager, tabs, airy tables, stacked cards, Inbox groups, status tints, forced colors; all @media screen
  Components/Pages/Trips/TripsIndex.razor              # + trips-grid, trips-pager, tp-list-state classes and decorative icons; host div for PublicContentFallback
  Components/Pages/Trips/TripsIndex.razor.css          # filter fields 44px at every width (token), date columns min width from 992px
  Components/Pages/Favorites.razor                     # roles, data-label, label wrappers, state classes and icons
  Components/Pages/Favorites.razor.css                 # sticky toolbar on tokens (top 0, --tp-z-sticky, hamburger inset), section spacing, select column width
  Components/Pages/EmailIngestion/InboxDrafts.razor    # state classes and icons only
  Components/Pages/EmailIngestion/InboxHistory.razor   # roles, data-label, status icon, inbox-history-table, inbox-history-action, state classes and icons
  Components/EmailIngestion/DraftReviewCard.razor.css  # wrap/flex layout for details and actions; the status color rule is deleted (moves to list-pages.css)
docs/design/design-system.md                           # list-page rules (FR-045); consistent with "Review cards and bulk actions" and "Page actions and navigation"
.github/workflows/ui-quality.yml                       # path filter adds specs/050-list-pages-trailhead/contracts/**
.github/copilot-instructions.md                        # SPECKIT block -> 050 plan (done in the planning step)
tests/
  TripPlanner.Web.Tests/Theme/
    ListPagesStylesTests.cs                            # new: static rules (grid gap, clamps, 44px, tables, stacked blocks, frames, status tints, screen-only, one !important, scoping, forced colors, reduced motion, wiring)
    ListPagesContrastTests.cs                          # new: hover mixes, tone-on-soft, icon on raised, disabled, tab edge, placeholder
  TripPlanner.Web.Tests/Trips/
    TripsIndexListStatesTests.cs                       # new: classes, icons, host div, roles unchanged, pager class
  TripPlanner.Web.Tests/FavoriteDestinations/
    FavoritesStackedMarkupTests.cs                     # new: roles, data-label, label wrappers, document order, texts unchanged
  TripPlanner.Web.Tests/EmailIngestion/
    InboxHistoryStackedMarkupTests.cs                  # new: roles, data-label, status icons per status, action cell class
    ListPagesHooksTests.cs                             # new: the hook inventory of contract section 9 for all four pages
  TripPlanner.E2E.Tests/
    ListPagesHarnessTests.cs                           # new, visitor-safe: injected-DOM stacked tables with every state and long strings, tree via CDP, axe, forced colors, reduced motion, print emulation, sticky stacking
    ListPagesFlowTests.cs                              # new, signed-in: the four pages at 360, 768, 1280 in both themes, Trips columns and heights, targets, sticky toolbar, seeded Inbox cards, overflow at 320 and 200%, 20 axe combinations, request counts
```

**Structure Decision**: Web project and its tests only; dependency direction unchanged. No new folder. The new stylesheet follows the `dashboard.css` precedent for a feature stylesheet; layout-only rules for one component stay in its scoped file.

## Requirement coverage

| Requirements | Delivered by | Checked by |
|---|---|---|
| FR-001 to FR-004 | No behavior code touched; hooks kept; new rules scoped to page hooks and screen-only; `TripCard`, `DraftReviewCard`, `components.css`, `app.css` untouched | `ListPagesHooksTests`, all existing suites unedited, request-count assertions, SC-013 before and after measurements of Home, trip page, and Notifications |
| FR-005, FR-006, FR-010 | Header untouched; spacing tokens; bottom space inherited | header measurements (18px, 64px) before and after, `.app-content` bottom clearance at 360 |
| FR-007, FR-030 | Frame flattening (D3) | `ListPagesStylesTests` (frame rules), browser computed-style check that the only raised surfaces on Drafts are the cards |
| FR-008 | `tp-list-state` (D7) | `TripsIndexListStatesTests`, hooks test, harness states |
| FR-009 | 44px rules (D5, D6, D9, D12) and label wrappers; Favorites table links 24px from 768px (option B) | `ListPagesStylesTests`, target-size cases at 360 and 1280 |
| FR-011, FR-043 | Wrapping chain, auto table layout, `overflow-wrap: anywhere` | overflow cases at 320 and 200% in every reachable state |
| FR-012, FR-040, FR-041 | Tokens, `ActionIcon`, no new color | `NoRawColorLiteralsTests`, `ImportantUsageTests`, `ListPagesContrastTests`, hue test |
| FR-013 to FR-022 | Trips (D4 to D7, contract section 5) | `ListPagesStylesTests`, `ListPagesFlowTests` (columns, equal heights, clamps, filter heights, pager), existing `TripSurfacesFlowTests` overflow cases |
| FR-023 to FR-029 | Favorites (D8 to D11, contract section 6) | `FavoritesStackedMarkupTests`, harness tree check, flow cases, axe |
| FR-031 to FR-036 | Drafts (D12, contract section 7) | seeded Inbox cases at 320 to 1280, bUnit hooks, status-tone contrast tests |
| FR-037 to FR-039 | History (D13, contract section 8) | `InboxHistoryStackedMarkupTests`, harness with every status and long strings |
| FR-042, FR-044 | Forced-colors and reduced-motion blocks; screen-only; `d-print-none` icons | static tests, forced-colors and print-emulation harness cases |
| FR-045 | `design-system.md` section | review; links resolve |
| FR-046 to FR-048 | The test plan below | n/a |
| FR-049 | [`quickstart.md`](quickstart.md) manual record | filled in at implementation (the baseline and prototype are recorded now) |

## Implementation outline (input to `/speckit.tasks`)

Order matters where noted.

1. **Baselines**: re-run the recorded probes on the branch under test and keep the numbers in the quickstart "Before" column (they are in `%TEMP%\050-baseline` and in research). Measure the dashboard, the trip page, and Notifications at 360 and 1280 for SC-013.
2. **Wiring and the state pattern** (smallest, independent): add `list-pages.css` with the `@media screen` shell and the `tp-list-state` rules, the `App.razor` link, the `TripsIndex` state classes and icons, and the static and bUnit tests.
3. **Trips**: `trips-grid` and `trips-pager` hooks; gap, name clamp, dates, pager rules; `TripsIndex.razor.css` field height and date width; flow and static tests.
4. **Frames**: frame flattening for Favorites, History, and Drafts; the one `!important`; Drafts group, card, status, chooser, and disabled-button rules; `DraftReviewCard.razor.css` layout edit (remove the color rule); seeded Inbox cases.
5. **Tables**: Favorites markup (roles, `data-label`, label wrappers); History markup (roles, `data-label`, status icon, hooks); airy rules from 768px and stacked rules below 768px for both; tabs; sticky toolbar in `Favorites.razor.css`; hooks, markup, harness tree, and axe tests.
6. **Docs and workflow**: `design-system.md`; `ui-quality.yml` path.
7. **Verify and hand off**: `dotnet build TripPlanner.slnx`; Theme, Trips, FavoriteDestinations, and EmailIngestion tests; the full Web tests; the opt-in E2E set with the storage state; the manual matrix in the quickstart; fill the "After" column; list every edited test, if any, with its reason in the pull request.

## Test plan

### Existing tests that change

None beyond two deliberate edits (owner-approved), each with its reason for the pull request:

- `FavoritesPageTests.SavedFavorites_RenderAsTable_AndNameOpensEditModalWithNotes`: the header texts change from `""` to `"Select all"` because the select header cell now holds the visible, `aria-hidden` "Select all" span (FR-027).
- `BrandingPaletteCssTests.StylesheetsLoadInTheDocumentedOrder`: the pinned order gains `css/dashboard.css` and `css/list-pages.css` between `trip-surfaces.css` and `app.css`.

The audit (research D16) found no other assertion on the Favorites sticky offset, the filter field size, the old table header style, or the draft status color. These must stay unedited and green (the evidence that behavior did not change, SC-002): `FavoritesPageTests` (header texts, cell texts, `table-striped` and `favorites-table`), `FavoriteDestinationMaintenanceTests`, `InboxReviewPageTests` (wrapper structure including `.card-body.p-3`, `table.table-striped…`), `InboxBulkConfirmTests`, `DraftLegOutcomeTests`, `TripsIndexMotivationTests` and `TripsIndexOwnershipTests` (`form-control-sm`, `trips-filter-placeholder`), `TripsRailTests`, `HomePageTests`, `DashboardStylesTests` (including the `trip-card-name` rail rule), `TripSurfacesTrailheadStylesTests` (scope switch and the `app.css` name rule), `NotificationsPageTests`, the E2E `InboxReviewFlowTests`, `TripSurfacesFlowTests`, `BottomNavigationTests`, and the Favorites E2E flows.

Watch list (edited only if a run shows one fails, each with its reason in the pull request): a Favorites E2E selector that clicks a checkbox through its cell instead of its `data-testid` (the label wrapper is compatible with `Check` and `Click` on the input); any test that reads `thead th` inner HTML instead of text.

### New unit and rendering tests (xUnit, bUnit)

| Test class | Cases |
|---|---|
| `TripsIndexListStatesTests` | Each state (loading, failure with host div, invalid filter, Shared empty, no match, first run) keeps its text and role and gains `tp-list-state` and an `ActionIcon` with `d-print-none`; the first-run state is `NoTripsEmptyState` unchanged; the row has `trips-grid` with `row g-3 mb-3`; the pager has `trips-pager`; `TripCard` markup (heading id link, badges, `title`) is unchanged |
| `FavoritesStackedMarkupTests` | Table, rowgroups, rows, five header cells, rowheader, cells carry the explicit roles; City and Country cells carry `data-label`; empty City or Country renders an empty `td`; each checkbox sits in `label.favorites-check` with its `aria-label` and `data-testid` kept; header texts are `["Select all", "Name", "Address", "City", "Country"]` with the span `.favorites-select-all-label[aria-hidden=true]` in the header label; focusable elements appear in the same order as the baseline list; state classes and icons for loading, failure, empty, and no match |
| `InboxHistoryStackedMarkupTests` | Roles and `data-label` (From, Received, Status); the status badge keeps its text and `aria-label` and gains the right icon for Parsed, Failed, and Unsupported; the action cell has `inbox-history-action` and holds the Re-process button only for Failed and Unsupported; table keeps `table-striped table-hover align-middle tp-card-table` and `aria-label` |
| `ListPagesHooksTests` | One render of each page with drafts of every kind, favorites, trips, and history rows of every status; asserts every id, `data-testid`, `data-*`, role, accessible name, and class named in contract section 9 is still rendered |

### Static CSS tests (`Theme` namespace, run by `ui-quality.yml`)

`ListPagesStylesTests` follows `DashboardStylesTests` and `TripSurfacesTrailheadStylesTests` (read the files, parse rules, assert structure):

- **Wiring**: `list-pages.css` is linked after `dashboard.css` and before `app.css`; the existing order tests still pass; every top-level rule is inside `@media screen`; the file has at most one `!important` and it carries a same-line reason; no raw color literal; every `var(--tp-*)` it names is declared in `tokens.css`.
- **Trips**: `.trips-grid` sets `--bs-gutter-x` and `--bs-gutter-y` to `var(--tp-space-3)`; the name clamp is `-webkit-line-clamp: 2` with `white-space: normal` scoped under `.trips-grid`; the dates rule has `tabular-nums`; the pager rule has `min-height: var(--tp-target-min)` and the disabled dashed border; `TripsIndex.razor.css` has `min-height: var(--tp-target-min)` for the fields outside any `max-width` block and the `col-lg-2` width rule at `min-width: 992px`; no `.trip-card` rule is added outside `.trips-grid` or the page hooks.
- **Tables**: the variable block (`--bs-table-striped-bg: transparent` and friends); header `--tp-text-sm`, semibold, `text-transform: none`, `letter-spacing: normal`; body `padding-block: var(--tp-space-3)`; `table-layout: auto`; the row `3rem` minimum; hover and `:focus-within` use `--bs-table-hover-bg`; no `nth-child` alternate fill; `table-striped` remains in the Razor markup.
- **Stacked**: the stacked block is inside `@media screen and (max-width: 767.98px)` (the same string as 049's); `display: block` on table, `tbody`, `tr`, `td`; `thead` clipped (not `display: none`); `content: attr(data-label)` followed by `content: attr(data-label) / ""`; empty cells `display: block; padding: 0;` with `::before { content: none; }` after the grid rule; Select-all label is a real visible span (not generated text); 44px rules for the checkbox label, name link, and address control apply in the stacked block only (24px from 768px); `.inbox-history-action:not(:has(.btn))`.
- **Frames and states**: the three flattening rules; the `.table-responsive` card rule from 768px; `.tp-list-state` surface, radius, shadow, gap, and tone modifiers; the host `> .alert` reset.
- **Drafts**: group heading size, weight, and pill; status tint rules for the three tones; the disabled-button variables; the scoped `DraftReviewCard.razor.css` has `flex-wrap`, `flex: 1 1 14rem`, `min-width: 0`, the 576px `flex: 1 1 100%` rule, and no `color:` for `.draft-review-status`.
- **Sticky toolbar**: `Favorites.razor.css` uses `top: 0` and `z-index: var(--tp-z-sticky)` inside `@media screen and (min-width: 768px)`, has no `3.5rem` and no literal `z-index`, has the 768 to 991.98px `padding-inline-start: 3.75rem` rule, and is `position: static` (default) below 768px.
- **Conditions**: every new surface has a `forced-colors: active` rule using system colors; no new `transition` or `animation`; the scoping rule (every selector starts with a page hook or is a `.tp-list-state` form).

`ListPagesContrastTests` (the `Wcag` helper and `MixPercents`, as in `TimelineChipContrastTests`): `--tp-text`, `--tp-muted`, and `--tp-link` on the `--tp-hover` mix at 4.5:1 in Day and Night; the three status tone pairs on their soft backgrounds; each tone icon on `--tp-surface-raised` at 3:1; `--tp-muted` on `--tp-surface` at 4.5:1 and `--tp-border-strong` on `--tp-surface` at 3:1 for the disabled button; `--tp-primary` on `--tp-page` at 3:1 for the tab edge; the date placeholder pair; the tone pairs parsed from the rule bodies in `list-pages.css` so a changed rule fails the test.

### E2E tests

Convention as in `InboxReviewFlowTests` and `TripSurfacesFlowTests`: signed-in cases use `[SignedInAppUnderTestFact]` and `[SignedInAppUnderTestTheory]` with `NewSignedInPageAsync` (skipped without `TRIPPLANNER_E2E_STORAGESTATE`); the harness cases use `[AppUnderTestFact]` and inject a minimal skeleton into the app's `/` page, as `TripSurfacesHarnessTests` does, so the real stylesheets apply without signing in; theme by cookie plus `EmulateMediaAsync`; 200% text through `TripSurfaceProbes.ScaleTextAsync`; overflow through `TripSurfaceProbes.MeasureOverflowAsync` (scoped to `#probe-skeleton` in the harness); the accessibility tree through `Accessibility.getFullAXTree` over CDP.

| Case | Viewports | Auth |
|---|---|---|
| Harness stacked Favorites: a favorite with every field, a 150-character name, an unbroken 80-character name, a web-link address, an empty address, no city and country, a selected row; roles and counts by `GetByRole`; CDP tree has no cell name that starts with its own `data-label`; "Select all" visible (a real span) with a 44px target; no overflow at 320 and 200%; axe clean in both themes; at 768 the same skeleton is a real table with the airy rules (rows at least 3rem, no alternate fill, header 14px semibold) | 320, 360, 768 | out |
| Harness stacked History: Parsed, Failed, Unsupported rows, a 150-character subject, an unbroken 80-character sender, an empty action cell; Re-process 44x44 inside the card; status icon plus text; tree check; axe; forced colors, reduced motion, and print emulation (rows stay `table-row`, no card chrome) | 320, 360, 768 | out |
| Harness states: each `tp-list-state` form (loading, failure with host div, empty, no match) measures surface, radius, icon, and padding; an unbroken 100-character message wraps; contrast of icon and text from computed styles in both themes | 320, 1280 | out |
| Harness sticky: a tall list under a fixed probe at `var(--tp-z-bottom-nav)` and one at `var(--tp-z-drawer)`; the toolbar at `top: 0` never paints above them (`elementFromPoint`); the toolbar clears the 44px hamburger at 800 | 800, 1280 | out |
| Trips Mine and Shared at 360, 768, 1280: columns 1, 2, 3 (also at 767, 900, 992); every card in a row has one height; gap 12px; clamp at 2 lines with a long name injected; filter fields, Apply, Clear, scope links, and pager links at least 44px high (also 1280); no sideways scroll at 320 and 200% in both scopes and after a no-match search; second page through `?pageSize=2`; the same requests as before | 320, 360, 767, 768, 900, 992, 1280 | in |
| Favorites at 360 and 1280: stacked cards below 768 and a real table from 768; every value visible; checkboxes 44x44; selecting two rows and deleting through the dialog behaves as before (create two disposable favorites first and delete them; the owner's 31 are never modified); toolbar sticky from 768 at `top: 0` with no row visible above it; static below 768; no inner scroll at 768, 992, 1280 at 100% and 200% | 360, 768, 992, 1280 | in |
| Inbox drafts at 320, 360, 768, 1280: the seeded four cards (two ready, one needs a choice, one needs details); the only raised surfaces are the cards; group count equals card count; status tones; actions at least 44px and full card width below 576; leg select within its card; the bulk and discard dialogs open and cancel as before; no overflow including 200% | 320, 360, 576, 768, 1280 | in |
| Inbox history at 360 and 1280 with the 27 parsed emails: stacked and table forms, no overflow | 360, 768, 1280 | in |
| axe scans: `/trips` (My trips and Shared with me), `/favorites`, `/inbox/drafts`, `/inbox/history` in both themes at 360 and 1280 (**20 combinations**, no new exclusion) | 360, 1280 | in |
| Behavior parity: existing `InboxReviewFlowTests`, `TripSurfacesFlowTests` (Trips list overflow), `BottomNavigationTests`, `FavoriteDestination*FlowTests`, `TripPageNavigationFlowTests`, `DashboardTests` run unchanged | as written | as written |
| Regression guard for out of scope pages: the dashboard, the trip page, and Notifications measure identically to the baseline at 360 and 1280 | 360, 1280 | in |

Cases that need data the account lacks (a Failed or Unsupported email, a trip shared with the user, a 150-character name) use the injected-DOM harness; cases that need favorites create disposable ones through the existing create flow and delete them afterward, or skip with a stated reason. The fixture trip (`TRIPPLANNER_E2E_TRIP_ID`) is never modified.

## Risks

- **Auto table layout changes column proportions with content.** Columns size by their content instead of fixed percentages; this is what makes the tables fit without a scroll (research D8). One table per page keeps it predictable; a long subject can take most of the History width, as measured (516px of 945px).
- **`content: ... / ""` is not universal.** Firefox before 128 and Safari before 17.4 read the caption twice; the visible result is unchanged (research D10).
- **Favorites rows stay about 50px (option B).** From 768px the name link and address button are 24px inline links; only the stacked state (below 768px) uses 32px targets (owner decision 2026-12-22; the checkbox stays 44px). The 69 to 75px prototype values came from 44px targets and are superseded.
- **Scoped-CSS specificity.** Scoped rules carry an attribute selector and out-rank global rules of the same class count; the Drafts action layout and the Favorites toolbar are therefore edited in their scoped files, and the plan keeps them layout-only (research D12 and the prototype note).
- **Sticky corner sliver.** When the Favorites toolbar is stuck a pixel of a row can show at the table card's rounded corners, in the page color (research D11).
- **Account data gaps.** The measured account has no Shared trips and no Failed or Unsupported emails, so those paths are proven by the injected-DOM harness rather than live data.
- **Real-device pass.** Emulation cannot prove the 047 bar, safe areas, or large system text; the quickstart lists a real-phone pass.
- **Merge with open PRs.** #27 touches docs and #28 and #29 touch the trip header and E2E seeds; this feature edits `design-system.md` and `ui-quality.yml`, so a textual merge there is possible; there is no functional dependency.

## Complexity Tracking

| Addition | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| New `list-pages.css` linked after `dashboard.css` | The four pages share color, surface, table, stacked-card, and state rules that cannot live in `components.css` (shared with every page) or `trip-surfaces.css` (trip surfaces, no `!important`) | Scoped CSS cannot hold color (Principle VIII); editing the shared sheets would change out-of-scope pages (FR-004) |
| One `!important` (Drafts frame body padding) | The `p-3` class is pinned by tests and Bootstrap's utility is `!important` | A negative margin hack overflows the card box; editing the pinned tests violates FR-003 |
| Presentation-only markup (roles, `data-label`, label wrappers, decorative icons, hook classes) on four pages | Stacked tables need roles and captions; 44px checkboxes need a label; the state pattern needs an icon (FR-002 allows it) | CSS cannot add a 44px checkbox target or an icon from the icon set without markup |
| Decorative status icon inside the History badge | FR-039 requires text plus an icon | Color alone would fail FR-039 and Principle VII |

## Open questions (resolved, owner-approved 2026-12-21)

1. **Adding a stylesheet.** Resolved: `list-pages.css` is added directly after `dashboard.css` (research D1). FR-040, the stylesheet-order test (`BrandingPaletteCssTests`), and the design doc name the real order.
2. **Favorites row targets on desktop.** Resolved (option B): from 768px the place-name link and address button are small inline links with a 24px minimum target, so rows stay about 50px; below 768px, in the stacked-card state, those targets are 44px. Checkboxes keep a 44px area below 768px and 24px from 768px.
3. **"Select all" on phones.** Resolved (option B): a real visible `<span class="favorites-select-all-label" aria-hidden="true">Select all</span>` inside the header checkbox label, visible below 768px and hidden from 768px; no CSS-generated text. One deliberate edit to `FavoritesPageTests`.
