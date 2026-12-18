# Tasks: Design Tokens and Theme Engine

**Input**: Design documents in `specs/035-design-tokens-theme-engine/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`, `.specify/memory/constitution.md` (v1.1.0)

**Tests**: Included. The constitution (Principle VII) requires automated contrast enforcement, and project rules require tests for every observable behavior change and real PostgreSQL where SQL matters.

**Organization**: Grouped by user story. Each task names its files and can be implemented and verified on its own once its phase prerequisites are met.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency)
- **[Story]**: US1 system follows device, US2 choose and remember, US3 re-tune from one place, US4 documented and verified palette

## Phase 1: Setup

- [ ] T001 Run `dotnet build TripPlanner.slnx` and the Web, Api, and Database test projects on a clean tree and record the green baseline plus the literal counts from `specs/035-design-tokens-theme-engine/research.md` (verify: results noted in the PR description)

## Phase 2: Foundational (blocks all stories)

**Purpose**: Create the token system and stop relying on the starter stylesheet.

- [ ] T002 [P] Create `src/TripPlanner.Web/wwwroot/css/tokens.css` with every role in `contracts/color-palettes.md` as `light-dark(day, night)`, derived tokens, item swatch/chip tokens, non-color tokens, RGB companions, print tokens, nav tokens, and legacy aliases per `contracts/design-tokens.md` (verify: file opens with no syntax errors; values match the contract)
- [ ] T003 [P] Create `src/TripPlanner.Web/wwwroot/css/bootstrap-bridge.css` mapping tokens to the documented `--bs-*` and component variables in `contracts/design-tokens.md` §4 (verify: a primary button, card, modal, dropdown, alert, and form control render from tokens in both themes)
- [ ] T004 [P] Create `src/TripPlanner.Web/wwwroot/css/base.css` with body, headings, link, selection, the two-ring focus indicator, `.tp-num`, `prefers-reduced-motion`, and `forced-colors` rules using tokens only
- [ ] T005 Update `src/TripPlanner.Web/Components/App.razor` to load stylesheets in the order from `contracts/design-tokens.md` §1 and remove the `app.css` starter link; delete `src/TripPlanner.Web/wwwroot/app.css`; keep `.valid.modified`, `.invalid`, `.validation-message`, and `.blazor-error-boundary` behavior by moving them into `base.css` with token colors
- [ ] T006 Remove the dead first `:root` block and duplicate `body`, `.card`, `.border-dashed`, and dropdown rules from `src/TripPlanner.Web/wwwroot/css/app.css` without changing rendered behavior (depends on T002-T005)
- [ ] T007 Rewrite `tests/TripPlanner.Web.Tests/Theme/BrandingPaletteCssTests.cs` to read `tokens.css`, assert the Atlas Day/Night primary, page, and secondary values, keep the legacy-palette-removed assertions, and assert both `color-scheme` declarations (depends on T002)

**Checkpoint**: The site renders from tokens; legacy names resolve through aliases.

## Phase 3: User Story 1 - The site follows my device (Priority: P1) 🎯 MVP

**Goal**: Default System mode that follows `prefers-color-scheme` live with no flash.

**Independent Test**: Emulate light, load; emulate dark without reload; the page changes both times and no cookie is written.

### Tests for User Story 1

- [ ] T008 [P] [US1] Add unit tests for the three-value `ThemeMode` names and the cookie resolver (light, dark, system, missing, unknown all map correctly) in `tests/TripPlanner.Web.Tests/Theme/ThemeModeNamesTests.cs`
- [ ] T009 [P] [US1] Add a Playwright test using `ColorSchemeEmulation` that asserts first-paint dark, live light-to-dark switching, and that the control shows System selected in `tests/TripPlanner.E2E.Tests/ThemeSystemModeFlowTests.cs`

### Implementation for User Story 1

- [ ] T010 [US1] Extend `src/TripPlanner.Web/Features/Theme/ThemeMode.cs` with `System`, a cookie resolver, and chosen-versus-resolved properties on `src/TripPlanner.Web/Features/Theme/ThemeStateService.cs` (unknown values resolve to System)
- [ ] T011 [US1] Rewrite `src/TripPlanner.Web/wwwroot/js/themeMode.js` per `contracts/theme-mode.md`: resolve System with `matchMedia`, live listener, re-apply on `enhancedload`, `theme-color` from the computed `--tp-page`, and the `getChosenMode`/`getResolvedMode` surface
- [ ] T012 [US1] Render `data-theme-mode` and `data-bs-theme` server-side from the cookie per `contracts/theme-mode.md` §3 in `src/TripPlanner.Web/Components/App.razor` and drop the hard-coded `theme-color` literals

**Checkpoint**: A first-time visitor sees the device appearance and it tracks device changes.

## Phase 4: User Story 2 - Choose Light, Dark, or System and have it remembered (Priority: P1)

**Goal**: A three-option control that applies immediately and persists on the device and the account.

**Independent Test**: Sign in, choose Dark, reload, open a second browser profile; both are dark. Choose System; both follow the device.

### Tests for User Story 2

- [ ] T013 [P] [US2] Extend `tests/TripPlanner.Database.Tests/ThemePreferences/ThemePreferenceRepositoryTests.cs` (real PostgreSQL) to cover storing `system`, preserving existing `light`/`dark` rows, round-tripping, and rejecting an undefined value
- [ ] T014 [P] [US2] Extend `tests/TripPlanner.Api.Tests/ThemePreferences/ThemePreferenceEndpointTests.cs` for PUT/GET `system`, null and undefined rejection with `ProblemDetails`, `204` when nothing is saved, and owner isolation from claims
- [ ] T015 [P] [US2] Rewrite the selector cases in `tests/TripPlanner.Web.Tests/Theme/ThemeSelectorTests.cs` for the radiogroup: accessible name, three options, `aria-checked`, arrow-key navigation, System description showing the resolved appearance, and the polite save-failure message
- [ ] T016 [P] [US2] Update `tests/TripPlanner.E2E.Tests/ThemePreferenceFlowTests.cs` for persistence across reload and navigation, a second browser context, visitor cookie-only memory, and returning to System
- [ ] T017 [P] [US2] Add a test in `tests/TripPlanner.Web.Tests/Theme/` that the account value overrides a stale cookie and rewrites it, and that an unknown account value falls back to System

### Implementation for User Story 2

- [ ] T018 [US2] Add `System` with JSON name `"system"` to `src/TripPlanner.Contracts/Theme/ThemeMode.cs` (additive; keep existing names)
- [ ] T019 [US2] Add forward-only migration `src/TripPlanner.Database/Scripts/Schema/029_theme_preference_system.sql` that replaces the `theme_mode` CHECK constraint per `data-model.md`
- [ ] T020 [US2] Map `system` in both directions in `src/TripPlanner.Database/ThemePreferences/ThemePreferenceRepository.cs` (`ToDatabaseValue` and `ToRecord`); confirm `ThemePreferenceValidator` accepts it through `Enum.IsDefined`
- [ ] T021 [US2] Update `src/TripPlanner.Web/Features/Theme/ThemeStateService.cs`, `AccountThemeInitializer.cs`, and `ThemePreferenceApiClient.cs` to carry the three-value mode, apply the precedence in `contracts/theme-mode.md` §2, and broadcast changes with `BroadcastChannel`
- [ ] T022 [US2] Rebuild `src/TripPlanner.Web/Components/Layout/ThemeSelector.razor` as the three-option radiogroup with icon plus visually-hidden text, keyboard support, and a polite live region; add `ThemeSelector.razor.css` (layout and token colors only) and remove the old `.theme-selector` rules from `wwwroot/css/app.css`

**Checkpoint**: Choice persists per device and per account; older accounts keep their saved choice.

## Phase 5: User Story 3 - Re-tune from one place (Priority: P1)

**Goal**: No raw color literal outside `tokens.css`.

**Independent Test**: Edit the Day primary token only; all primary UI in light mode changes and nothing else. The literal scan passes.

### Tests for User Story 3

- [ ] T023 [P] [US3] Add `tests/TripPlanner.Web.Tests/Theme/NoRawColorLiteralsTests.cs` scanning `wwwroot/css/**` (except `tokens.css`), `Components/**/*.css`, `Components/**/*.razor` (style attributes and inline SVG fills), and `wwwroot/js/**` for hex, `rgb()`, `rgba()`, `hsl()`, and named colors, excluding `lib/**`; fail with file and line
- [ ] T024 [P] [US3] Add `tests/TripPlanner.Web.Tests/Theme/BootstrapBridgeTests.cs` asserting every variable listed in `contracts/design-tokens.md` §4 is set in `bootstrap-bridge.css` and every `--tp-*-rgb` triplet equals its hex role

### Implementation for User Story 3

- [ ] T025 [US3] Replace literals in `src/TripPlanner.Web/wwwroot/css/app.css` (brand, hero, cards, buttons, modals, notification badge, timeline, itinerary, state messages) with tokens and bridge rules; delete rules the bridge now covers; remove `!important` used against Bootstrap
- [ ] T026 [US3] Convert the print rules in `src/TripPlanner.Web/wwwroot/css/app.css` to `--tp-print-*` tokens so printed output stays light (depends on T025)
- [ ] T027 [P] [US3] Replace literals in `src/TripPlanner.Web/Components/Layout/NavMenu.razor.css` with `--tp-nav-*` tokens (colors only; layout and final styling are in 036)
- [ ] T028 [P] [US3] Replace literals in `Components/Layout/ReconnectModal.razor.css`, `Components/Layout/TripDataChat.razor.css`, `Components/Layout/MainLayout.razor.css` (including `#blazor-error-ui`), and `Components/Trips/TripUpdatesCard.razor.css`
- [ ] T029 [P] [US3] Replace the duplicated `SwatchColor` hex switches in `Components/Shared/ItemColorSelect.razor` and `Components/Timeline/TripTimeline.razor` with `tp-item-<name>` classes backed by the item tokens; remove color `style=` attributes while keeping dynamic width/position styles
- [ ] T030 [P] [US3] Remove remaining color literals found by T023 in other `.razor` files and `wwwroot/js/*.js`

**Checkpoint**: T023 and T024 pass.

## Phase 6: User Story 4 - Palette documented and verified (Priority: P2)

**Goal**: The palette document, token file, and contrast thresholds cannot drift apart.

**Independent Test**: Lower a muted text value; the contrast test fails and names the pair.

- [ ] T031 [P] [US4] Add `tests/TripPlanner.Web.Tests/Theme/PaletteContrastTests.cs` with every documented pair from `contracts/color-palettes.md` §2-§3 as data (including the 16 item chips), parse `light-dark()` values from `tokens.css`, compute WCAG 2.2 ratios, and assert 4.5:1 text and 3:1 UI in both themes
- [ ] T032 [P] [US4] Add `tests/TripPlanner.Web.Tests/Theme/PaletteDocumentSyncTests.cs` that parses the role table in `contracts/color-palettes.md` and asserts each token's Day and Night values equal `tokens.css`
- [ ] T033 [US4] Resolve any drift the new tests expose by correcting `tokens.css` or the palette document (single decision recorded in the PR)

## Phase 7: Polish and cross-cutting

- [ ] T034 [P] Update existing tests that pin old colors or the two-state toggle: `tests/TripPlanner.E2E.Tests/SidebarChromeRegressionTests.cs`, `SidebarNavigationTests.cs`, `TripUpdatesOverviewFlowTests.cs`, `TimelineFlowTests.cs`, and `tests/TripPlanner.Web.Tests/Navigation/SidebarInventoryTests.cs`
- [ ] T035 Run the full Web, Api, Database, and E2E suites; run E2E under both emulated color schemes (depends on all above)
- [ ] T036 Run `quickstart.md`, complete the before/after record, and attach before/after screenshots of Home, Trips, and Trip details in both themes to the PR
- [ ] T037 [P] Update documentation that describes theme behavior (`README.md` and `docs/` where present)

## Dependencies and execution order

- Phase 1 → Phase 2 → stories. US1, US2, and US3 may then proceed in parallel; US2 needs US1's `themeMode.js` only for its end-to-end test (T016).
- T019 (migration) and T018 (contract) precede T020 and T021. Deploy migration and API before Web.
- US4 depends on T002 and benefits from US3 finishing first (T033).
- Polish depends on all stories.

## MVP

Phase 1, Phase 2, and US1: tokenized site that follows the device with no flash. Add US2 for the manual control, US3 for full literal removal, US4 for enforcement.
