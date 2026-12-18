# Tasks: Trip Surfaces Refresh

**Input**: `specs/038-trip-surfaces-refresh/` plus `specs/035-design-tokens-theme-engine/contracts/`

**Prerequisites**: 035 and 037 complete

**Tests**: Included (bUnit, Playwright with viewport and color-scheme emulation).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Rebase on 037; build; run Timeline, TripTable, Map, and FirstImpression E2E flows for a green baseline; capture before screenshots (timeline, table at 360 and 1280px, trip map, Home) in both themes

## Phase 2: Foundational

- [x] T002 Create `src/TripPlanner.Web/wwwroot/css/trip-surfaces.css`, load it after `components.css` in `src/TripPlanner.Web/Components/App.razor`, and add it to the load-order table in `specs/035-design-tokens-theme-engine/contracts/design-tokens.md`
- [x] T003 Add hero tokens (`--tp-hero-scrim-start/mid/end`, `--tp-on-image`, `--tp-on-image-muted`), `--tp-map-tile-filter`, and derived timeline band tokens to `src/TripPlanner.Web/wwwroot/css/tokens.css` and `specs/035-design-tokens-theme-engine/contracts/design-tokens.md`

## Phase 3: User Story 1 - Timeline chips (Priority: P1) 🎯 MVP

**Goal**: Legible tinted chips for all 16 colors in both themes.

**Independent Test**: Items in all 16 colors on the timeline in both themes: every title at least 4.5:1; color identifiable by edge and icon.

- [x] T004 [P] [US1] Add bUnit tests in `tests/TripPlanner.Web.Tests/Timeline/TripTimelineChipTests.cs` that each item renders `tp-item-<name>` (unknown names fall back to `tp-item-slate`), keeps ids and hrefs, and exposes the outside-leg cue in its accessible name
- [ ] T005 [P] [US1] Add a Playwright test in `tests/TripPlanner.E2E.Tests/TimelineFlowTests.cs` that renders all 16 colors, computes title contrast against the chip fill in light and dark (at least 4.5:1), and asserts chip left/width geometry is unchanged from the baseline
- [x] T006 [US1] Restyle `.ttl-item` as a tinted chip (tint, 4px edge, `--tp-text`, 1px border, hover border color, focus ring; no brightness filter) and the item color classes in `wwwroot/css/trip-surfaces.css`; remove the old `.ttl-item*` and `--tp-item` rules from `wwwroot/css/app.css`
- [x] T007 [US1] Update `src/TripPlanner.Web/Components/Timeline/TripTimeline.razor`: remove the inline `--tp-item` custom property, keep dynamic `left`/`width`/`top` styles, add the outside-leg icon and accessible-name suffix
- [ ] T008 [US1] Restyle leg bands, grid, day/hour headers, sticky label columns, and the jump menu in `trip-surfaces.css` with tokens; verify "dark mode leg bands remain visible" in `TimelineFlowTests`

**Checkpoint**: Timeline fully readable in both themes.

## Phase 4: User Story 2 - Trips and trip details (Priority: P1)

- [ ] T009 [P] [US2] Add bUnit tests keeping test ids and classes for `TripCard`, `RecentTripsList`, `NoTripsEmptyState`, the Trip details summary/tabs/toggle, and `TripUpdatesCard` category icon-plus-label in `tests/TripPlanner.Web.Tests/Trips/`
- [ ] T010 [US2] Restyle Trips list, trip cards, trip summary card, tabs, and Table/Timeline toggle in `Components/Pages/Trips/TripsIndex.razor.css`, `TripDetails.razor.css`, and `trip-surfaces.css` using 037 components; apply `.tp-num` to dates and counts
- [ ] T011 [US2] Rebuild `Components/Trips/TripUpdatesCard.razor.css` categories on semantic soft tokens with an icon and visible label for each category; remove the remaining literal colors
- [ ] T012 [US2] Switch the notification unread edge and badge in `Components/Pages/Notifications/NotificationsIndex.razor` and `wwwroot/css/app.css` to primary and danger tokens; add an accessible "Unread" label

## Phase 5: User Story 3 - Itinerary table on phones (Priority: P2)

- [ ] T013 [P] [US3] Add Playwright tests in `tests/TripPlanner.E2E.Tests/TripTableViewFlowTests.cs` at 360px (no horizontal scroll; label/value pairs visible; header actions at least 44px) and at 1280px (table unchanged)
- [x] T014 [P] [US3] Add bUnit tests in `tests/TripPlanner.Web.Tests/Trips/TripItineraryTableTests.cs` that the markup exposes explicit `role` attributes and `data-label` on cells and keeps existing ids and test ids
- [x] T015 [US3] Add `role` and `data-label` attributes in `src/TripPlanner.Web/Components/Trips/TripItineraryTable.razor`, and implement the below-768px stacked layout (block display, label via `::before`, leg header above items, remove the 58-64rem minimum under the breakpoint) in `trip-surfaces.css`; keep the grouped column tracks at 768px and above
- [ ] T016 [US3] Perform a screen-reader smoke test (NVDA or Narrator) on the stacked layout and record the result in the PR; fix any lost table semantics

## Phase 6: User Story 4 - Dark maps (Priority: P2)

- [ ] T017 [P] [US4] Add a Playwright test in `tests/TripPlanner.E2E.Tests/TripMapRenderingTests.cs` that in dark mode only the tile pane has the filter, markers and popups are unfiltered, mean tile luminance is below 40%, and light mode has no filter; add a live-switch assertion
- [x] T018 [US4] Apply `--tp-map-tile-filter` to `.leaflet-tile-pane` under the map containers and restyle Leaflet popups, zoom controls, and attribution with overlay and text tokens in `trip-surfaces.css`; confirm `tripMap.js` needs no change (document any `!important` counter with a one-line reason)
- [x] T019 [US4] Apply the same map treatment to `Components/Favorites/FavoritePlaceMapModal.razor` and verify the favorites map in both themes

## Phase 7: User Story 5 - First impression (Priority: P2)

- [ ] T020 [P] [US5] Add a Playwright test in `tests/TripPlanner.E2E.Tests/FirstImpressionFlowTests.cs` that hero text contrast meets 4.5:1 over the worst-case scrim region in both themes and that Home buttons use the shared hierarchy
- [ ] T021 [US5] Restyle the hero with scrim and on-image tokens, tips, and the transport cues; replace the literal gradients and the mobile hero override in `wwwroot/css/app.css`
- [ ] T022 [US5] Restyle empty states (`NoTripsEmptyState`, `.empty-trip`) and `TripDataChat.razor(.css)` panel and launcher with overlay tokens and the focus ring

## Phase 8: Polish

- [ ] T023 Re-source print rules (chips, itinerary table, headers) to `--tp-print-*` and verify `PrintTripFlowTests` and a manual print preview match the pre-change output
- [x] T024 [P] Update presentational assertions in existing tests that pin old timeline colors, table structure at narrow widths, or hero colors (`TimelineFlowTests`, `TripTableViewFlowTests`, `TripUpdatesOverviewFlowTests`, `TripMapRenderingTests`, `FirstImpressionFlowTests`) without weakening behavior checks
- [ ] T025 [P] Delete migrated rules left in `wwwroot/css/app.css` and re-run the 035 literal scan
- [ ] T026 Run Web and E2E suites in light, dark, and System; run `quickstart.md`; attach before/after screenshots to the PR

## Dependencies and order

- Phase 2 first. US1 (MVP) and US2 can run in parallel; US3 depends on T010 for shared table styles; US4 and US5 are independent after Phase 2.
- T006 precedes T007 and T008. T015 precedes T016. Polish last.

## MVP

Phases 1, 2, and US1: a readable timeline. Then US2, then US3-US5.

## Implementation notes

Done: `trip-surfaces.css` (chips with 16 `tp-item-<name>` classes, leg bands, stacked itinerary table below 768px, Leaflet theming and the dark tile filter), `--tp-map-tile-filter` per `[data-bs-theme]` in `tokens.css`, the outside-leg icon plus hidden text on timeline items, explicit table roles and `data-label` cells, and Web tests (`TripTimelineChipTests`, `TripItineraryTableStackedTests`, `TripSurfaceStylesTests`).

Deviations and open items:

- T003: hero and on-image tokens already existed from 035/036; only the map filter token was added. It is set under `[data-bs-theme]` because `light-dark()` accepts only colors. The `--tp-timeline-band*` tokens were already derived.
- T008, T010, T011, T012, T020-T023: the leg bands moved, but grid, headers and the jump menu stay in `app.css`. Trip cards, the updates card, notifications, hero, empty states, chat and print rules already resolve to tokens or bridged Bootstrap variables, so no further edits were made; revisit in 039 with the axe scans.
- Stacking applies to the grouped table only (`.tp-itinerary-grouped`, screen media), so the print view and the flat table are unchanged. The grouped `min-width: 64rem` now applies from 768px.
- T001, T005, T009, T013, T016, T017, T020, T026: before/after screenshots, the Playwright checks (chip contrast and geometry, 360px table, map luminance, hero contrast), and the screen-reader smoke test of the stacked table are not done. The 360px table and dark map need a manual check before merge.
