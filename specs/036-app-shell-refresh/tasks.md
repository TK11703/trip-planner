# Tasks: App Shell Refresh

**Input**: `specs/036-app-shell-refresh/` plus `specs/035-design-tokens-theme-engine/contracts/`

**Prerequisites**: 035 complete (tokens, bridge, base, theme control)

**Tests**: Included for observable behavior and accessibility.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [X] T001 Confirm 035 is merged or this branch is rebased on it; run `dotnet build TripPlanner.slnx` and the Web and E2E Sidebar tests to record the green baseline

## Phase 2: Foundational

- [X] T002 Verify `--tp-nav-*`, `--tp-hover`, `--tp-scrim`, and shell z-index tokens exist in `src/TripPlanner.Web/wwwroot/css/tokens.css`; add any missing ones to the 035 token contract and file (no literals)

## Phase 3: User Story 1 - Calm shell that matches my theme (Priority: P1) 🎯 MVP

**Goal**: Sidebar, topbar, and header strip on tokens in both themes.

**Independent Test**: Load a signed-in page in both themes; sidebar is the sunken surface, active item is primary-soft with a primary edge, no foreign colors.

- [X] T003 [P] [US1] Add Playwright assertions in `tests/TripPlanner.E2E.Tests/SidebarChromeRegressionTests.cs` that computed sidebar, topbar, active-item, and badge colors resolve to the 035 tokens in light and dark, and that no navy or purple remains
- [X] T004 [P] [US1] Add bUnit tests in `tests/TripPlanner.Web.Tests/Navigation/SidebarInventoryTests.cs` that the active destination carries `aria-current="page"` and a visible active class in expanded and collapsed states
- [X] T005 [US1] Rewrite `src/TripPlanner.Web/Components/Layout/NavMenu.razor.css` to consume `--tp-nav-*`, surface, border, and primary tokens: sunken sidebar with a 1px divider, soft-fill plus 3px edge active state, plain identity panel, token focus ring, badge on danger tokens; layout and responsive rules unchanged
- [X] T006 [P] [US1] Update `src/TripPlanner.Web/Components/Shared/BrandMark.razor` and the `.brand-mark*` rules so the globe uses `--tp-on-primary` on the primary disc in both themes (move rules out of `wwwroot/css/app.css` into scoped CSS)
- [X] T007 [P] [US1] Restyle `src/TripPlanner.Web/Components/Shared/EntryPageHeading.razor(.css)` and `EntryBreadcrumb.razor.css`: sentence-case title at `--tp-text-lg`, `min-height` 3rem, breadcrumbs right-aligned and order unchanged, token colors only, forced-colors and print rules retained
- [X] T008 [US1] In `src/TripPlanner.Web/Components/Layout/MainLayout.razor.css` and `wwwroot/css/base.css`, make the page background the flat `--tp-page` and delete the radial gradient and obsolete shell rules from `wwwroot/css/app.css`

**Checkpoint**: Shell is visually unified in both themes.

## Phase 4: User Story 2 - Keyboard and screen-reader access (Priority: P1)

**Goal**: Skip link, landmarks, visible focus.

**Independent Test**: Tab once from page load: skip link appears and moves focus to the main heading; landmarks are named.

- [X] T009 [P] [US2] Add bUnit tests in `tests/TripPlanner.Web.Tests/Navigation/ShellLandmarksTests.cs` for the skip link being first and targeting `#main-content`, one banner, two named navigations, and one main region
- [X] T010 [P] [US2] Add a Playwright test in `tests/TripPlanner.E2E.Tests/AccessibilityAndResponsiveTests.cs` that one Tab reveals the skip link, Enter moves focus to the `h1`, and every shell control shows a focus indicator with at least 3:1 contrast in both themes
- [X] T011 [US2] Add the skip link as the first child in `src/TripPlanner.Web/Components/Layout/MainLayout.razor` (visually hidden until focused, styled with primary tokens in `MainLayout.razor.css`), add `id="main-content"` to `<main>`, and confirm `EntryPageHeading` `h1` is the focus target
- [X] T012 [US2] Confirm landmark names in `src/TripPlanner.Web/Components/Layout/NavMenu.razor` stay distinct ("Application navigation", "Primary navigation", "Quick actions", "Application toolbar") and keep the drawer `role="dialog"` and focus-return behavior untouched

## Phase 5: User Story 3 - Only working controls in the topbar (Priority: P2)

- [X] T013 [P] [US3] Update `tests/TripPlanner.Web.Tests/Navigation/SidebarInventoryTests.cs` and `FooterlessLayoutTests.cs` to assert no `input[type=search]`, no disabled control in the topbar, and the theme control appears exactly once for signed-in users and once for visitors per 035
- [X] T014 [US3] Remove the disabled search input and its `.topbar-search` rules from `src/TripPlanner.Web/Components/Layout/NavMenu.razor(.css)`, rebalance `.topbar-start`, and render the 035 theme control in the quick actions for signed-in and signed-out states

## Phase 6: User Story 4 - Phones and narrow windows (Priority: P2)

- [X] T015 [P] [US4] Add Playwright checks at 320, 360, 768, and 1280px in both themes (Home, Trips, a trip, New Trip) that chrome causes no horizontal overflow and shell controls are at least 44px, in `tests/TripPlanner.E2E.Tests/SidebarNavigationTests.cs`
- [X] T016 [US4] Style the drawer backdrop with `--tp-scrim`, move shell motion to `--tp-duration-*` with a `prefers-reduced-motion` guard in `NavMenu.razor.css`, and verify 200% text zoom does not clip topbar actions (compact rendering of the theme control in the rail and narrow layouts)

## Phase 7: Polish

- [X] T017 [P] Update tests pinning the old 40px strip, old colors, or the search placeholder in `tests/TripPlanner.E2E.Tests/` and `tests/TripPlanner.Web.Tests/Navigation/` (depends on T005-T014)
- [ ] T018 Run the full Web and E2E suites in light, dark, and System emulation; run `quickstart.md`; attach before/after screenshots of the shell (expanded, collapsed, drawer) in both themes to the PR
- [X] T019 [P] Mark the superseded presentation notes in `specs/032-left-sidebar-navigation/plan.md` with a one-line pointer to this feature

## Dependencies and order

- Phase 2 before all stories. US1 first (MVP); US2 and US3 may run in parallel after T005; US4 after US1.
- T014 (search removal) edits the same file as T005 and T012; sequence them in one PR commit order T005, T012, T014.
- Polish last.

## MVP

Phases 1, 2, and US1: a unified shell. Add US2 for accessibility, US3 and US4 for polish.

## Implementation notes (2026-12-18)

Open items (T018): run the manual `quickstart.md` pass and attach before/after screenshots; confirm the 200% text-zoom and forced-colors checks by hand; check the signed-in shell (profile panel, notification badge, New Trip) against a fully running app, since only the public pages were exercised in a standalone run.

What landed beyond or differently from the plan:

- Most sidebar/topbar recoloring already shipped in 035 (`--tp-nav-*` tokens), so this feature added the skip link, landmark names, search removal, the visitor theme control, the page-heading strip, the flat background, and the scoped brand mark.
- **Skip link**: a delegated click handler in `wwwroot/js/tripFocus.js` moves focus to the page `h1` (falling back to `main`). Blazor's `FocusOnNavigate` already focuses the heading after load, so the skip link is the first stop in DOM order and is reached by moving backwards from the heading rather than by the first Tab; the E2E test checks exactly that.
- **Phones**: Inbox and Sign out get a `topbar-secondary` class and are hidden below 576px (both stay in the drawer) so the three-option theme control keeps 44px targets at 320px.
- **Brand mark** styles moved from `app.css` to `BrandMark.razor.css`; no `!important` is needed there or in `NavMenu.razor.css` any more.
- Reduced motion keeps the `no-preference` guard on shell transitions so the existing `transitionDuration == 0s` check still holds.
- Existing tests were updated for the removed search box, the visitor theme control, and the 18px sentence-case heading with a 48px minimum height. The E2E tests `NarrowDrawer…`, `ShortDrawer…`, `PageHeader…` (both sizes), `PublicNavigation…phone`, and `TripUpdatesOverview…` fail the same way on `main` against a standalone app (they need the interactive/authenticated environment), so they are not evidence either way.

Verification run: Web 850 passed / 3 skipped; E2E public-page tests including the new `ShellAccessibilityTests` pass against a local standalone Web app.
