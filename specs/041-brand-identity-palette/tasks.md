# Tasks: Brand Identity and Coastline Palette

**Input**: `specs/041-brand-identity-palette/` plus `docs/design/palette-options.md`

**Prerequisites**: 035 and 039 complete (tokens, bridge, Theme tests, axe scans)

**Tests**: Included. The contrast, document-sync, asset, and emoji checks are the acceptance gates.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [X] T001 Run `dotnet build TripPlanner.slnx` and `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme|FullyQualifiedName~Brand"` and record the green baseline
- [X] T002 Search `src`, `tests`, `docs`, and `.github` for references to `trip-planner-mark`, `trip-planner-globe`, `home-welcome`, and `about-illustration`; record the result in `research.md` D3 and keep any file that is referenced

## Phase 2: Foundational (tests first)

- [X] T003 Point `PaletteDocumentSyncTests` at `specs/041-brand-identity-palette/contracts/color-palettes.md` and rename "Atlas Day/Night" to "Coastline Day/Night" in `PaletteContrastTests` messages and `tokens.css` header comment; expect the sync test to fail until T005
- [X] T004 [P] Add `tests/TripPlanner.Web.Tests/Theme/BrandAssetColorTests.cs`: every hex in `wwwroot/img/brand/*.svg` equals a value in the contract; `BrandMark.razor` contains no raw hex and uses `currentColor`; the favicon has a `prefers-color-scheme: dark` block whose values match the contract table in `brand-assets.md`
- [X] T005 [P] Add `tests/TripPlanner.Web.Tests/Theme/NoEmojiInUiTests.cs`: no emoji or pictograph code point (including `U+2726`, `U+1F5D9`, variation selector `U+FE0F`) in `.razor` files under `Components/`, and none in `StateMessage` parameter defaults

## Phase 3: User Story 1 - One new color identity (Priority: P1) MVP

**Goal**: Every color in both themes comes from the Coastline contract.

**Independent Test**: `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"` is green and Home, Trips, a trip, and the Inbox render with blue primaries in both themes.

- [X] T006 [US1] Replace the role values in `src/TripPlanner.Web/wwwroot/css/tokens.css` with the Coastline Day and Night values from `contracts/color-palettes.md` section 1; keep every token name; update derived tokens (`--tp-scrim`, `--tp-shadow-1`, `--tp-shadow-overlay`, `--tp-shadow-color`) per the contract
- [X] T007 [US1] Update the `--tp-*-rgb` companions under `[data-bs-theme]` in `tokens.css` to the new primary, secondary, danger, success, warning, and info values; keep `BootstrapBridgeTests` green
- [X] T008 [US1] Recompute the Night chip fills in `contracts/color-palettes.md` section 3 if any item swatch or raised surface differs from this plan, and confirm `EveryItemColor_HasReadableTitleText_OnItsTintedChip_InBothThemes` passes
- [X] T009 [US1] Retint `--tp-hero-bg` and the six `--tp-hero-scrim-*` tokens in `tokens.css` to `#08141E` with their current alpha values, and confirm the hero text contrast assertion in `BrandingPaletteCssTests`
- [X] T010 [US1] Update `BrandingPaletteCssTests` (expected primary, secondary, and accent values), the comment in `tests/TripPlanner.E2E.Tests/SidebarChromeRegressionTests.cs` line 259, and any E2E assertion that pins an old computed color
- [X] T011 [US1] Review every use of `--tp-accent` and `--tp-accent-text` in `wwwroot/css/*.css` and scoped CSS; replace any use that signals state (selected, unread, warning) with the matching state token, and record the review in the PR
- [X] T012 [US1] Run the Theme tests and the 039 axe scans in light and dark at 1280px and 360px; fix any violation by adjusting the call site, not by adding exclusions

**Checkpoint**: The site is visually Coastline in both themes with passing contrast evidence.

## Phase 4: User Story 2 - Matching logo, favicon, illustrations (Priority: P1)

**Goal**: Brand assets agree with the interface and follow the theme.

**Independent Test**: `BrandAssetColorTests` is green; the sidebar mark and a primary button show the same blue per theme.

- [X] T013 [P] [US2] Redraw `src/TripPlanner.Web/Components/Shared/BrandMark.razor` as the route-and-pin mark in `contracts/brand-assets.md` section 2, and update `BrandMark.razor.css` so the mark sits on the primary disc using `--tp-on-primary` and `--tp-accent`
- [X] T014 [P] [US2] Redraw `src/TripPlanner.Web/wwwroot/img/brand/trip-planner-favicon.svg` with the light and dark values in `contracts/brand-assets.md` section 3
- [X] T015 [US2] Delete the four unreferenced SVGs confirmed in T002, and remove any matching row from `wwwroot/img/brand/ATTRIBUTION.md`
- [X] T016 [US2] Update `BrandSystemContractTests` and `BrandingRefreshContractTests` if they assert the globe markup or deleted files; keep `BrandCopyContractTests` unchanged

## Phase 5: User Story 3 - No emoji icons (Priority: P2)

**Goal**: Every interface icon comes from the icon set.

**Independent Test**: `NoEmojiInUiTests` is green and Home, FAQ, Inbox, and a state message show consistent line icons.

- [X] T017 [US3] Add `clock`, `folder`, `pin`, `globe`, `lock`, `sparkle`, and `close` to `src/TripPlanner.Web/Components/Shared/ActionIcon.razor` (24px, `currentColor`, existing stroke width), and add a bUnit test that each name renders an `svg` with `aria-hidden`
- [X] T018 [US3] Change `StateMessage.Icon` to an icon name with tone defaults (info, warning, success, danger), render it through `ActionIcon`, and migrate `RecentTripsList.razor` and `TripAccessState.razor`
- [X] T019 [P] [US3] Replace emoji in `Home.razor` (transport cues and tip badges), `Faq.razor`, `InboxDrafts.razor` (location and time), `TripDataChat.razor`, and the dismiss control in `MainLayout.razor` with `ActionIcon`, keeping accessible names
- [X] T020 [US3] Update existing bUnit and E2E assertions that matched emoji text (search for the old glyphs in `tests/`)

## Phase 6: User Story 4 - Re-tunable and verified (Priority: P2)

- [X] T021 [US4] Add a one-line pointer at the top of `specs/035-design-tokens-theme-engine/contracts/color-palettes.md` that Coastline in 041 supersedes it; update the path filter in `.github/workflows/ui-quality.yml` to include `specs/041-brand-identity-palette/contracts/**`
- [X] T022 [US4] Update `docs/design/design-system.md`: Coastline palette names, the contract path, the accent rule, the brand-asset rule, and the re-tuning steps
- [X] T023 [P] [US4] Update `docs/design/palette-options.md` so Option C shows Day secondary `#17726C` and a note that it was selected

## Phase 7: Polish

- [X] T024 Run the full Web and E2E suites in light, dark, and System emulation; run `quickstart.md`; attach before and after screenshots of Home, Trips, a trip, the Inbox, the sidebar (expanded and collapsed), and the favicon to the PR
- [X] T025 Update `.specify/feature.json` and the context pointer in `.github/copilot-instructions.md` once 041 implementation starts

## Dependencies and order

- T003 to T005 first; they fail until T006 and the asset tasks land.
- T006 to T012 are sequential inside US1; T013 and T014 can run in parallel after T006.
- T017 precedes T018 and T019. T015 depends on T002.
- Polish last.

## MVP

Phase 1, Phase 2, and US1: the new colors everywhere with enforced contrast. Add US2 so the brand matches, then US3 and US4.

## Implementation notes (2026-12-18)

Signed-in pass (Aspire app, real data): a script measured text contrast on every visible text node (skipping photo backgrounds) across Home, Trips, Shared, Favorites, Currency converter, Inbox and History, Notifications, Profile, FAQ, About, New trip, and a trip's Overview, Table, Timeline, and Map views, in light and dark. The only results below the threshold were disabled controls (pagination, bulk Delete), which WCAG exempts. Visual review of Home and the timeline in both themes found one defect: the Home hero heading used the theme text color, so it was near-invisible on the photo in light mode. Bootstrap's `--bs-heading-color` now maps to `--tp-on-image` inside `.hero-welcome` (in `bootstrap-bridge.css`), with a regression test. The axe E2E scans only run against public pages, so this pass is what covers the signed-in screens.

Verification run: Web tests 902 passed, 3 skipped. `AccessibilityScanTests` and `ConditionEmulationTests` ran against the Web project served standalone (26 passed, 0 skipped) in both themes at 1280px and 360px on the public pages.

Known unrelated failure: `SidebarChromeRegressionTests.PageHeaderIsReadableFlushFullWidthAndScrollsAway` failed because it assumed every page has a breadcrumb and two equal columns at every width, but Home has no breadcrumb and the heading grid is auto-sized below 992px (both changed before 041). The test now checks breadcrumb alignment only when a breadcrumb exists, applies the equal-column check from 992px, and reports which condition failed; it passes at 1200px and 360px.

Remaining E2E failures against the standalone app, none caused by 041: `TripUpdatesOverviewFlowTests` needs `TRIPPLANNER_E2E_STORAGESTATE` (an authenticated session), and `SidebarNavigationTests.NarrowDrawerSupportsEscapeFocusRestorationAndDoesNotOverflowTheViewport`, `SidebarNavigationTests.ShortDrawerScrollsToEveryDestinationAtPhoneAndTabletWidths`, and `PublicNavigationTests.Landing_FAQ_About_Navigate_OnMobileAndDesktop(phone)` fail identically when run against the 040 branch.

What landed beyond or differently from the plan:

- **Warning mapping**: with a coral accent, Bootstrap's `--bs-warning` and `.btn-warning` would have turned coral. They now map to `--tp-warning`, and `--tp-on-warning` (plus `--tp-warning-rgb`) was added to the contract, tokens, and tests.
- **Brand mark**: the destination stop has an on-primary outline because coral alone is nearly invisible on the blue disc; the disc is a flat primary fill (the old blue-to-green gradient is gone); forced-colors uses system colors.
- **Home transport cues** use the on-image color, not the secondary color, because they sit on the photo overlay.
- **`StateMessage.Icon`** now takes an `ActionIcon` name and defaults from the tone.
