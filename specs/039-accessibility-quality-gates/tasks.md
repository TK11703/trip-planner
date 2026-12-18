# Tasks: Accessibility and Quality Gates

**Input**: `specs/039-accessibility-quality-gates/`

**Prerequisites**: 035-038 complete

**Tests**: This feature is the tests.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Rebase on 038; run Web tests and (with an app URL configured) the E2E suite to record the baseline
- [x] T002 Add `Deque.AxeCore.Playwright` as a test-only central package in `Directory.Packages.props` and reference it from `tests/TripPlanner.E2E.Tests/TripPlanner.E2E.Tests.csproj`; record the justification in the PR

## Phase 2: Foundational

- [x] T003 [P] Create `tests/TripPlanner.E2E.Tests/Infrastructure/KeyScreens.cs` listing the key routes (Home, Trips, Trip Overview/Details/Map, New Trip, Item entry, Profile, Notifications, Favorites, FAQ, About) with their authentication needs
- [x] T004 [P] Create `tests/TripPlanner.E2E.Tests/Infrastructure/AccessibilityExclusions.cs` (rule, selector scope, reason; initially Leaflet-owned selectors only)
- [x] T005 Create `tests/TripPlanner.E2E.Tests/Infrastructure/AccessibilityScanner.cs` that applies the theme (using `ColorSchemeEmulation` plus the `tp-theme` cookie), sets the viewport, runs axe, filters exclusions, retries once, and formats results with page, theme, viewport, rule, and element (depends on T002-T004)

## Phase 3: User Story 1 - Violations fail the build (Priority: P1) 🎯 MVP

**Independent Test**: Break a contrast token or remove an icon button's name; the scan fails and names it.

- [x] T006 [US1] Add `tests/TripPlanner.E2E.Tests/AccessibilityScanTests.cs` running the scan over `KeyScreens` for light and dark at 1280px and 360px, failing on serious or critical violations
- [x] T007 [US1] Fix every violation the first run reports in the files named by the output (presentation and ARIA only), or add a justified entry to `AccessibilityExclusions` for third-party DOM; list fixes in the PR
- [x] T008 [US1] Add a negative-control test that injects a known violation (an unnamed button) into a page and asserts the scanner reports it, proving the gate detects failures

## Phase 4: User Story 2 - Motion, forced colors, zoom, keyboard (Priority: P1)

- [x] T009 [P] [US2] Add `tests/TripPlanner.E2E.Tests/ReducedMotionTests.cs` asserting transition and animation durations are at most 1ms on interactive cards, the sidebar, the drawer, and the timeline under emulated reduced motion
- [x] T010 [P] [US2] Add `tests/TripPlanner.E2E.Tests/ForcedColorsTests.cs` asserting visible borders or outlines on controls, a focus ring, the active nav indicator, and timeline chip edges under forced colors
- [x] T011 [P] [US2] Add `tests/TripPlanner.E2E.Tests/ReflowAndTargetSizeTests.cs` for no horizontal overflow at 320px on key pages (timeline grid exempt), 44px primary touch controls, and 24px minimum for other targets
- [x] T012 [P] [US2] Add `tests/TripPlanner.E2E.Tests/KeyboardFlowTests.cs` completing create trip, add item, and change theme by keyboard only, asserting a visible focus indicator at each step and no keyboard trap (modals and the drawer included)
- [x] T013 [US2] Fix any failures found by T009-T012 in the relevant stylesheets or components, with the fix noted per test in the PR

## Phase 5: User Story 3 - Theming rules enforced (Priority: P2)

- [x] T014 [P] [US3] Add `tests/TripPlanner.Web.Tests/Theme/ImportantUsageTests.cs` failing on any non-vendor `!important` without a same-line vendor-override comment
- [x] T015 [P] [US3] Add `tests/TripPlanner.Web.Tests/Theme/LegacyAliasTests.cs` failing on any `var(--tp-brand*)`, `--tp-error`, `--tp-selected`, `--tp-secondary-strong`, `--tp-supporting`, or `--tp-sky` outside `tokens.css`, then remove the alias block from `src/TripPlanner.Web/wwwroot/css/tokens.css` once no usage remains
- [x] T016 [P] [US3] Add `tests/TripPlanner.Web.Tests/Theme/DesignScaleAuditTests.cs` (static parse) failing on `border-radius` values outside the radius tokens (excluding `0`, `50%`, `inherit`, and tokens) and `box-shadow` values outside the elevation tokens and `none`
- [ ] T017 [US3] Extend the browser style audit in `tests/TripPlanner.E2E.Tests/BrandConsistencyTests.cs` to compare computed radii and shadows on key screens with the token sets
- [x] T018 [US3] Fix violations found by T014-T017 in the named files

## Phase 6: User Story 4 - Documentation and CI (Priority: P2)

- [x] T019 [P] [US4] Write `docs/design/design-system.md` covering tokens, both palettes (linking the 035 palette contract as the source of truth), mode selection and persistence, Bootstrap rules, component rules, the re-tuning procedure, and the verification commands
- [x] T020 [P] [US4] Add `.github/workflows/ui-quality.yml` triggering on pull requests that touch `src/TripPlanner.Web/**`, `tests/TripPlanner.Web.Tests/**`, or `specs/035-design-tokens-theme-engine/contracts/**`, restoring and running `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"` with the repository's pinned SDK; browser checks are not run and the job summary says so
- [x] T021 [US4] Document in `docs/design/design-system.md` how to run the browser accessibility suite locally against the Aspire app (environment variable for the app URL per `E2EEnvironment`), and note that those tests report skipped without it
- [x] T022 [US4] Open the guide from `README.md` and `.github/copilot-instructions.md` (UI Standards section) with a one-line link

## Phase 7: Polish

- [ ] T023 Run all Web tests and, with an app configured, the full E2E suite in light, dark, and System; confirm 0 violations (SC-001)
- [ ] T024 Perform the deliberate-regression checks for SC-002 (contrast token, unnamed button, raw color, stray `!important`, off-scale radius), confirm each fails a check, then revert; record results in the PR

## Dependencies and order

- T002 before T005. T003 and T004 before T005. US1 (MVP) before US2 fixes that share files; US3 and US4 are independent after Phase 2.
- T015 alias removal only after a green scan; T020 depends on T014-T016 existing.

## MVP

Phases 1, 2, and US1: an accessibility gate that fails on violations. Then US2, US3, US4.

## Implementation notes

Results: the legacy aliases are removed; every `!important` carries a reason or is gone (the chat bubble now wins on specificity); chat shadows use the shared tokens. Against the Web app running standalone on `http://localhost:5199`, the 26 new browser tests pass (axe over Home, FAQ and About in both themes at 1280px and 360px, the negative control, and the reduced-motion, forced-colors, 320px reflow, target-size and keyboard checks). Web tests: 880 passed, 3 skipped.

Deviations and open items:

- `Deque.AxeCore.Playwright` 4.14.0 is the only new dependency (test-only). Justification is in `plan.md`; repeat it in the PR.
- Only public screens are scanned. Trips, New trip, Profile, Notifications and Favorites are listed in `KeyScreens` but need an authenticated test account, which does not exist. The scan is therefore not proof that signed-in pages are clean.
- T009-T012 are one class (`ConditionEmulationTests`), not four. Create trip and add item by keyboard need sign-in, so the keyboard test covers changing the theme only.
- T014-T016 live in `ImportantUsageTests.cs` with their helpers, not three files. T015 also removed `--tp-selected` from the alias list's token set.
- T001, T017, T023, T024: no baseline E2E run on `main`, no computed radius/shadow browser audit (the static audit covers the stylesheets), and no full signed-in E2E run. SC-002 was exercised only by the static audit, which failed on the first run (chat shadows) and passes after the fix, and by the axe negative control.
- Browser checks are not in CI; `ui-quality.yml` runs the theme checks only and its job summary says so.
