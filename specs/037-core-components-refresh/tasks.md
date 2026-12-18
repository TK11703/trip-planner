# Tasks: Core Components Refresh

**Input**: `specs/037-core-components-refresh/` plus `specs/035-design-tokens-theme-engine/contracts/`

**Prerequisites**: 035 complete

**Tests**: Included (markup/ARIA with bUnit, computed styles and focus with Playwright).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Rebase on 035 and 036; build and run the Web tests to record the baseline; capture before screenshots of the item form, profile, trips filter, and a modal in both themes

## Phase 2: Foundational

- [x] T002 Create `src/TripPlanner.Web/wwwroot/css/components.css`, add it after `bootstrap-bridge.css` in `src/TripPlanner.Web/Components/App.razor`, and add it to the load-order table in `specs/035-design-tokens-theme-engine/contracts/design-tokens.md`
- [x] T003 Extend `src/TripPlanner.Web/wwwroot/css/bootstrap-bridge.css` with any component variables still missing from the 035 contract §4 (nav-tabs, pagination, progress, alert subtle, table, toast) using tokens only

## Phase 3: User Story 1 - Forms (Priority: P1) 🎯 MVP

**Goal**: One consistent, accessible form system.

**Independent Test**: New trip, item, and profile forms in both themes: 3:1 boundaries, visible focus, icon-plus-text errors wired with `aria-describedby`.

- [ ] T004 [P] [US1] Add bUnit tests in `tests/TripPlanner.Web.Tests/Shared/ValidationMessageIconTests.cs` for the new component (icon, text, `role`, id wiring) and in the existing form tests for TripForm, TrackedItemForm, TripLegForm, and Profile that invalid fields expose `aria-invalid` and an associated message
- [ ] T005 [P] [US1] Add Playwright computed-style checks in `tests/TripPlanner.E2E.Tests/AccessibilityAndResponsiveTests.cs` that control borders, placeholders, and focus rings meet their thresholds in both themes
- [ ] T006 [US1] Create `src/TripPlanner.Web/Components/Shared/ValidationMessageIcon.razor` (icon plus message, polite live region where the existing pattern uses one) and use it in the forms listed in T004
- [x] T007 [US1] Style form controls, input groups, floating labels, check and radio inputs, and valid/invalid states in `wwwroot/css/components.css` from tokens; map Blazor's `.valid.modified`/`.invalid` field classes to the same states
- [x] T008 [US1] Remove the per-page control overrides (`.profile-page .form-*`, `.entry-form-card .form-*`) and trips filter date/placeholder color rules from `wwwroot/css/app.css` and `Components/Pages/Trips/TripsIndex.razor.css`, keeping layout rules
- [ ] T009 [US1] Verify the trip filter "From/To date" placeholder overlay and native date pickers render themed in dark mode; fix in `TripsIndex.razor.css` using tokens only

## Phase 4: User Story 2 - Buttons (Priority: P1)

- [ ] T010 [P] [US2] Add tests asserting every icon-only button in Trips, Trip details, Notifications, Inbox, and Favorites has an accessible name and a minimum 44px target in `tests/TripPlanner.Web.Tests/Shared/IconButtonAccessibilityTests.cs` and a Playwright size check in the E2E accessibility file
- [x] T011 [US2] Define button hierarchy states (primary, secondary/outline, danger, link, disabled) and the 44px minimum for icon-only buttons in `wwwroot/css/components.css`; keep `.tp-delete-action` behavior with token colors
- [x] T012 [US2] Replace remaining `btn-light`/`btn-outline-light` hero buttons and other one-off button styles in `Components/Pages/Home.razor` and `wwwroot/css/app.css` with the shared hierarchy (hero-specific on-image variants use tokens defined for the hero in 038)

## Phase 5: User Story 3 - Surfaces (Priority: P1)

- [ ] T013 [P] [US3] Add Playwright style-audit test in `tests/TripPlanner.E2E.Tests/BrandConsistencyTests.cs` that cards on Trips, Favorites, Notifications, FAQ, and Profile share radius, border, and shadow tokens and that no box-shadow outside the two elevation tokens is computed on cards
- [x] T014 [US3] Define card, interactive-card, table-card, list-group, and accordion styles in `components.css`; reduce `.tp-table-card`, `.entry-form-card`, `.brand-surface`, and `.modern-card` in `app.css` to the shared rule plus layout modifiers (keep class names)
- [ ] T015 [US3] Apply `.tp-num` (tabular numerals) to cost, date, and time cells in `Components/Trips/TripItineraryTable.razor`, `Components/Pages/Currencies`, and summary cards; header cells use the sunken surface token
- [x] T016 [US3] Guard the interactive-card lift (`.card.shadow-sm:hover`, `.trip-card:hover`) behind `prefers-reduced-motion: no-preference` and `--tp-duration-*`

## Phase 6: User Story 4 - Feedback and overlays (Priority: P2)

- [ ] T017 [P] [US4] Add bUnit tests in `tests/TripPlanner.Web.Tests/Shared/StateMessageTests.cs` (and update existing) that each tone keeps its `role`, `aria-live`, and icon; add tests that Owner/access badges use the tokenized badge classes in `TripDetails` and `TripSharingForm`
- [x] T018 [US4] Define `tp-badge-*` variants, alert/state-message variants from the semantic tokens, and tab, pagination, and progress selected states in `components.css`
- [x] T019 [US4] Swap `text-bg-dark`/`text-bg-light` in `Components/Pages/Trips/TripDetails.razor`, `Components/Trips/TripSharingForm.razor`, and `Components/EmailIngestion/DraftEditForm.razor` for the new badge classes; keep text content
- [x] T020 [US4] Restyle modals, dropdowns, and option lists (`.tp-option-list`, `.tp-place-suggestions`, `.item-color-options`, `.tp-jump-menu`) with overlay tokens and the focus ring; keep `.tp-modal-*` layout classes; verify keyboard operation of `ItemColorSelect`

## Phase 7: Polish

- [x] T021 [P] Delete unused rules left in `wwwroot/css/app.css` and scoped CSS after T008, T014, and T020; confirm the 035 literal scan still passes
- [x] T022 [P] Update existing tests that pin removed styles (`BrandingPaletteCssTests` helper blocks for `.tp-table-card`, `FavoritesPageTests.List_UsesSharedThemedTableCardStyles`, `InboxReviewPageTests`, `NotificationsPageTests`) to the new rule locations without weakening them
- [ ] T023 Run the Web and E2E suites in light, dark, and System; run `quickstart.md`; attach before/after screenshots for forms, a modal, and a table card in both themes to the PR

## Dependencies and order

- Phase 2 first. US1 (MVP), US2, and US3 can then run in parallel since they edit different rule groups in `components.css` (coordinate merge order T007, T011, T014, T018).
- T008 follows T007; T021 follows T008, T014, T020.
- US4 after US3 for shared surface tokens.

## MVP

Phases 1, 2, and US1: accessible, consistent forms. Then US2, US3, US4.

## Implementation notes

Done: `components.css` (forms, buttons, surfaces, badges, overlay lists), bridge variables for `btn-success|warning|danger|outline-danger`, nav, alert, card, modal, dropdown, the `--tp-on-success` role, `tp-badge-*` replacing every `text-bg-*`, radius/shadow tokens across `app.css` and scoped CSS, and `ComponentStylesTests` (badge contrast, validation icon, 44px icon buttons, radius audit, no `text-bg-*` or `shadow-sm` on overlay lists).

Deviations:

- T006: the validation icon is CSS-only (`.validation-message::before` mask) instead of a new `ValidationMessageIcon` component, so no form markup changed. Gap: messages are not tied to fields with `aria-describedby`; carried to 039.
- T015: tabular numerals apply to every table cell (`.table th, .table td`) rather than a `.tp-num` class.
- T009: the trips filter placeholder rules already resolve through bridged `--bs-secondary-color`; left as is, needs a manual dark-mode check.
- T001, T005, T010, T013, T017, T023: before/after screenshots, the Playwright computed-style audits, and a per-icon-button accessible-name test are not done; the CSS-level tests above stand in for them. Follow up in 039 with the axe scans.
