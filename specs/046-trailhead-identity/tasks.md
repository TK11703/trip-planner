# Tasks: Trailhead Brand Identity

**Input**: `specs/046-trailhead-identity/` (`spec.md`, `plan.md`, `research.md`, `quickstart.md`, `contracts/color-palettes.md`, `contracts/typography-shape-assets.md`)

**Prerequisites**: 035, 039, and 041 complete on `main` (tokens, bridge, Theme tests, axe scans, route-and-pin mark). Work happens on branch `046-trailhead-identity`, cut from `main`; do not create other branches.

**Tests**: Included. The contrast, document-sync, hue-band, brand-asset, and typography checks are the acceptance gates (FR-025 to FR-027).

**Scope guard**: Values, fonts, radii, the Day map filter, and brand assets only. No C#, API, database, layout, route, copy, or package change (FR-022, FR-024). Never stage or edit `docs/design/direction-previews.html` (untracked scratch).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an incomplete task)
- **[Story]**: US1 palette, US2 focus ring, US3 typography, US4 behavior preserved (shape, map, regression), US5 logo and favicon, US6 maintainability and docs
- Setup, Foundational, and Polish tasks carry no story label

## Ordering rule (suite stays green per phase)

Tests that assert Coastline values change in the same phase as the values they assert. The suite may be red between the first and last task of Phase 3 (the contract, tokens, favicon, and tests move as one unit) and is green at each phase checkpoint.

Decisions already approved by the owner and built into these tasks: amend the constitution (Principle IX) to 1.3.0 naming Trailhead and the new font stack; use the original Atkinson Hyperlegible (not Next); OFL 1.1 licenses are acceptable; download fonts from `cdn.jsdelivr.net` (Fontsource files) as the contract describes; measure Atkinson tabular numerals first and add a system-font fix only if they fail; headings keep Bootstrap's weight (verify visually, do not override).

---

## Phase 1: Setup

**Purpose**: Confirm the starting point and external prerequisites.

- [X] T001 Confirm `git branch --show-current` is `046-trailhead-identity` and `git status --short` shows only the planning files plus the untracked `docs/design/direction-previews.html`; run `dotnet build TripPlanner.slnx` and `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"` and record the green baseline in the Implementation notes at the end of this file
- [X] T002 [P] Check network access to `cdn.jsdelivr.net`: request (HEAD or `Invoke-WebRequest`) every font and `LICENSE` URL in `contracts/typography-shape-assets.md` section 2 and compare `Content-Length` to the contract's byte counts; if any fails, record the blocker in Implementation notes and continue with every other phase (only T028 and T029 depend on it; the manual fallback is the Google Fonts or upstream-repository download of the same six files and two licenses, saved under the same names)
- [X] T003 [P] Record the pre-change count of Coastline hex values (`#0B5CAD`, `#6AB0FF`, `#E4572E`, `#FF8A66`, `#5B2FC2`, `#C9A8FF`, `#F8F6F1`, `#0B1520`) across `src`, `tests` (excluding `TestResults`), `docs`, and `.github` for the SC-003 comparison in T060

---

## Phase 2: Foundational (governance, pointers, test helper)

**Purpose**: Items that change no runtime value and keep the suite green; they must land before the palette swap so the repository never contradicts itself.

- [X] T004 Amend `.specify/memory/constitution.md` to 1.3.0 (research D14): rewrite Principle IX so the identity is Trailhead (pine green brand, lake-blue support, marigold decorative accent that never signals state, warm stone neutrals in Day and deep forest in Night), replace "the system-UI font stack" with Bricolage Grotesque for display and Atkinson Hyperlegible for text, both self-hosted with a system-font fallback and tabular numerals kept, keep the "three-step radius scale" wording; update the Sync Impact Report (version change 1.2.0 -> 1.3.0, modified principle IX, canonical palette contract now `specs/046-trailhead-identity/contracts/color-palettes.md`), the footer (`Version: 1.3.0`, `Last Amended: 2026-12-19`), and the Design System Constraints sentence so fonts reference the plan justification (research D1-D9)
- [X] T005 [P] Add a one-line "Superseded by `046-trailhead-identity/contracts/color-palettes.md` (Trailhead Day / Trailhead Night); kept as the Coastline record" pointer at the top of `specs/041-brand-identity-palette/contracts/color-palettes.md`, mirroring the pointer style at the top of `specs/035-design-tokens-theme-engine/contracts/color-palettes.md`
- [X] T006 [P] Add a one-line pointer at the top of `specs/041-brand-identity-palette/contracts/brand-assets.md` stating that sections 3 (Favicon) and 4 (Hero overlay tokens) are superseded by the 046 color and typography-shape-assets contracts, while the mark shape and icon set stay as built
- [X] T007 [P] Add `specs/046-trailhead-identity/contracts/**` to the `pull_request.paths` list in `.github/workflows/ui-quality.yml` (keep the existing entries)
- [X] T008 [P] Add an `Hsl(string hex)` helper returning hue (0-360), saturation (0-1), and lightness (0-1) to the test-only `Wcag` class in `tests/TripPlanner.Web.Tests/Theme/WebAssets.cs` (accept `#RRGGBB`; callers strip alpha)
- [X] T009 Run `dotnet build TripPlanner.slnx` and `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"`; expect green (nothing observable changed)

**Checkpoint**: Governance, pointers, and helper are in place; suite green on the old palette.

---

## Phase 3: User Story 1 - The whole app wears the Trailhead identity (Priority: P1) MVP

**Goal**: Every color in both themes comes from the Trailhead contract, with no pink or purple outside item swatches. The favicon and the tests that assert Coastline values move with the tokens so the checkpoint is green.

**Independent Test**: `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"` is green; Home, Trips, a trip, and the Inbox show pine-green primaries on warm stone (Day) and mint primaries on deep forest (Night).

### Tests and assertions that name old values (update with the values)

- [X] T010 [P] [US1] Point `ContractPath` in `tests/TripPlanner.Web.Tests/Theme/PaletteDocumentSyncTests.cs` at `specs/046-trailhead-identity/contracts/color-palettes.md` (expect the sync test to fail until T014 to T016)
- [X] T011 [P] [US1] Point `ContractPath` in `tests/TripPlanner.Web.Tests/Theme/BrandAssetColorTests.cs` at the 046 contract and change the class comment from "041 contract" to "046 contract" (expect `EveryBrandSvgColor_IsAPaletteValue` and `Favicon_SwitchesBetweenDayAndNightTokenValues` to fail until T014 and T017)
- [X] T012 [P] [US1] In `tests/TripPlanner.Web.Tests/Theme/PaletteContrastTests.cs` change the doc comment path to `specs/046-trailhead-identity/contracts/color-palettes.md` and the failure label from "Coastline Night"/"Coastline Day" to "Trailhead Night"/"Trailhead Day" (no pair is added or changed here; see T024)
- [X] T013 [P] [US1] In `tests/TripPlanner.Web.Tests/Theme/BrandingPaletteCssTests.cs`: rename `LightTheme_UsesCoastlinePalette` and `DarkTheme_UsesCoastlinePalette` to `..._UsesTrailheadPalette`; assert Day primary `#1F6B4F`, page `#F6F2E8`, secondary `#1F6F8B`, accent `#E3A21A`, focus `#0B57D0`, and Night primary `#6CCB9C`, page `#0F1A15`, secondary `#7CC4DC`, accent `#F2B544`, focus `#8AB4FF`; extend `LegacyPalettes_AreRemoved` with the removed Coastline values `#0B5CAD`, `#084A8C`, `#0A4F96`, `#6AB0FF`, `#94C8FF`, `#DDEAF8`, `#14304F`, `#E4572E`, `#FF8A66`, `#A3361A`, `#F8F6F1`, `#EFEBE3`, `#0B1520`, `#0F1C2A`, `#152638`, `#1C3148`, `#10202E`, `#EAF1F8`, `#17726C`, `#5CD1C7`, `#5B2FC2`, `#C9A8FF`, `#08141E` (research D13); do NOT list `#06192B` or any other retained status value. Leave `FontStack_IsSystemUi_WithNoWebFontDownload` for T031

### Token values (same file, sequential)

- [X] T014 [US1] In `src/TripPlanner.Web/wwwroot/css/tokens.css` replace every role value with the Trailhead Day and Night values from `contracts/color-palettes.md` section 1 (surfaces, text, borders, primary set, secondary set, `--tp-on-secondary` Day `#FFFFFF` / Night `#08231A`, accent set with `--tp-on-accent` Day `#1B2A22` / Night `#08231A`, `--tp-accent-text`, and `--tp-focus` `#0B57D0` / `#8AB4FF`); keep every token name; keep status values (success, warning, danger, info and their soft and on-* companions) unchanged, including Night `--tp-on-warning` `#06192B`; update the header comment to name Trailhead Day / Trailhead Night and the 046 contract path. The focus value moves here (not in Phase 4) because the document-sync test requires every role to match
- [X] T015 [US1] In `tokens.css` retint the derived tokens per contract section 1: `--tp-scrim` Day `#0F1A1599` (Night unchanged), `--tp-shadow-1`, `--tp-shadow-overlay`, `--tp-shadow-color` Day base `#1B2A22` with the same alpha suffixes, and `--tp-hero-bg` plus the five `--tp-hero-scrim-*` tokens from `#08141E` to `#0B1812` with their current alpha values; leave `--tp-hover` and the timeline-band formulas as they are
- [X] T016 [US1] In `tokens.css` update the eleven `--tp-*-rgb` companions under `[data-bs-theme="light"]` and `[data-bs-theme="dark"]` to the contract's RGB table (leave `--tp-map-tile-filter` untouched here; see T043)

### Brand asset and browser assertion that move with the tokens

- [X] T017 [P] [US5] Recolor `src/TripPlanner.Web/wwwroot/img/brand/trip-planner-favicon.svg` to the contract section 5 values (light disc `#1F6B4F`, strokes `#FFFFFF`, stop `#E3A21A`; dark disc `#6CCB9C`, strokes `#08231A`, stop `#F2B544`) and change the `<desc>` text "on a blue disc" to "on a green disc"; keep the structure and the `prefers-color-scheme: dark` block (done in this phase because `BrandAssetColorTests` compares the favicon to the live tokens)
- [X] T018 [P] [US1] In `tests/TripPlanner.E2E.Tests/SidebarChromeRegressionTests.cs` (around lines 259-269) change the Night expected primary-label color from `rgb(6, 25, 43)` to `rgb(8, 35, 26)` and the nearby comment from navy/blue to forest/pine

### Hue-band guard

- [X] T019 [P] [US1] Add `tests/TripPlanner.Web.Tests/Theme/PaletteHueTests.cs` (research D12): read `WebAssets.TokensCss`, collect every `#RRGGBB` or `#RRGGBBAA` literal (ignore alpha) except on the 16 `--tp-item-<name>` swatch lines, compute HSL with `Wcag.Hsl`, and fail on any value with saturation of 10% or more and hue from 255 to 345 degrees, naming the token and value (FR-004, FR-026); add a second test proving the scanner flags a known violet sample (for example `#5B2FC2`) so the guard cannot silently pass

### Verification

- [X] T020 [US1] Review every use of `--tp-accent`, `--tp-accent-text`, and `--tp-focus` in `src/TripPlanner.Web/wwwroot/css/*.css` and scoped `*.razor.css`: marigold appears only as decoration (route line, logo, illustration), nothing uses it for error, warning, selection, or unread state, and Bootstrap warning variables still map to `--tp-warning` in `bootstrap-bridge.css`; fix any state use with the matching state token and record the review in Implementation notes (FR-003)
- [X] T021 [US1] Run `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"`; the sync, contrast (40 pairs, both themes), hue, brand-asset, bridge RGB-parity, raw-color, legacy-palette, and item-chip tests must pass. If a pair fails, nudge only that value within its hue family (lightness first, then saturation), update the contract table, ratio, and RGB companion in the same change, and never lower a threshold (FR-009)
- [X] T022 [US1] Verify the contract's side checks and record the results in Implementation notes: success vs primary CIE76 color difference is at least 8 in both themes (contract section 3: 13.2 Day, 9.4 Night; success stays unchanged if it passes, otherwise apply the teal-shift rule and re-run T021), and white hero text over the retinted overlay stays at 4.5:1 or better (check the brightest part of `home-hero.jpg` at 360px and 1280px)
- [X] T023 [US1] Run the full `dotnet test tests/TripPlanner.Web.Tests` and confirm no component or bUnit test depended on a Coastline value; fix any that did by updating the assertion to the Trailhead value, never by weakening it

**Checkpoint**: The app is visually Trailhead in both themes with passing contrast evidence; no pink or purple outside swatches; favicon and tokens agree; suite green.

---

## Phase 4: User Story 2 - A keyboard user always sees where they are (Priority: P1)

**Goal**: The blue focus ring is measured at 3:1 or better on the page, raised, and sunken surfaces in both themes. The value itself landed in T014.

**Independent Test**: `PaletteContrastTests` is green with the added pairs, and tabbing through Home, Trips, a trip, and the Inbox shows a 2px blue ring with a 2px offset in Day and Night.

- [X] T024 [US2] Add `{ "border-strong", "surface", 3.0 }` and `{ "focus", "surface", 3.0 }` to the `Pairs` data in `tests/TripPlanner.Web.Tests/Theme/PaletteContrastTests.cs` (contract section 2 "added" pairs; 42 pairs in total) without changing any existing threshold
- [X] T025 [P] [US2] Statically review `src/TripPlanner.Web/wwwroot/css/base.css`, `bootstrap-bridge.css`, `components.css`, and scoped CSS: every focus indicator reads `--tp-focus` with `--tp-focus-width` and `--tp-focus-offset`, no raw color, no `outline: none` without a replacement, and forced-colors rules still use the system focus color; record the result in Implementation notes
- [X] T026 [US2] Run `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~PaletteContrastTests"`; expect 42 passing theory rows (each checks both themes) and the Day focus-on-surface ratio of 5.13 and Night 8.04 within rounding
- [X] T027 [US2] If the app can run locally (Aspire AppHost or the Web project; `TRIPPLANNER_E2E_BASEURL` set; Chromium installed with `playwright.ps1 install chromium`), run `dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~ShellAccessibilityTests|FullyQualifiedName~ConditionEmulationTests"`; `ShellControls_ShowAFocusIndicatorOfAtLeastThreeToOne_InBothThemes` and the forced-colors focus test must pass; if the app cannot run, record that it was skipped and why

**Checkpoint**: Focus ring is blue, measured, and covered by tests; suite green.

---

## Phase 5: User Story 3 - Trailhead typefaces with a system fallback (Priority: P1)

**Goal**: Bricolage Grotesque (display) and Atkinson Hyperlegible (text) are self-hosted, preloaded once, and fall back to the system stack with no layout break.

**Independent Test**: `TypographyAssetTests` is green; on the trip page every font request is same-origin, only the display file is preloaded and it is fetched once, headings use Bricolage and body text uses Atkinson, and with `*.woff2` blocked there is no horizontal scroll at 360px, 768px, or 1280px.

### Font files

- [X] T028 [US3] Create `src/TripPlanner.Web/wwwroot/fonts/` and download with `Invoke-WebRequest -OutFile` from `https://cdn.jsdelivr.net/npm/<package>@<version>/files/<file>`: from `@fontsource-variable/bricolage-grotesque@5.3.2` the files `bricolage-grotesque-latin-wght-normal.woff2` and `bricolage-grotesque-latin-ext-wght-normal.woff2`; from `@fontsource/atkinson-hyperlegible@5.3.1` the files `atkinson-hyperlegible-latin-400-normal.woff2`, `atkinson-hyperlegible-latin-700-normal.woff2`, `atkinson-hyperlegible-latin-ext-400-normal.woff2`, and `atkinson-hyperlegible-latin-ext-700-normal.woff2`; and each package's `https://cdn.jsdelivr.net/npm/<package>@<version>/LICENSE` saved as `OFL-Bricolage-Grotesque.txt` and `OFL-Atkinson-Hyperlegible.txt`. Use the original Atkinson Hyperlegible, not Next. If the network fails, note that the six files and two licenses can be downloaded manually from the Google Fonts distribution or the upstream repositories and saved under the same names, record the blocker in Implementation notes, and stop this story's font-dependent tasks until the files exist
- [X] T029 [US3] Verify each downloaded file's byte count against `contracts/typography-shape-assets.md` section 2 (41,248; 18,716; 17,208; 17,524; 9,384; 9,372; licenses about 4.4 KB and 4.6 KB); confirm the preloaded display file is 80 KB or less and the folder total is 250 KB or less; create `src/TripPlanner.Web/wwwroot/fonts/ATTRIBUTION.md` modeled on `wwwroot/img/brand/ATTRIBUTION.md` with one row per font file (package, version, source URL, bytes, SHA-256 from `Get-FileHash`, license file name)

### Wiring

- [X] T030 [US3] In `tokens.css` add `--tp-font-system` (the previous `--tp-font-sans` stack, exactly as in contract section 1), set `--tp-font-sans` to `"Atkinson Hyperlegible", var(--tp-font-system)`, add `--tp-font-display` as `"Bricolage Grotesque", var(--tp-font-system)`, and keep `--tp-font-mono`; `--bs-body-font-family` still maps from `--tp-font-sans` in `bootstrap-bridge.css` (no bridge edit)
- [X] T031 [US3] Remove `FontStack_IsSystemUi_WithNoWebFontDownload` from `tests/TripPlanner.Web.Tests/Theme/BrandingPaletteCssTests.cs` (both assertions invert now that the app ships `@font-face`; the replacement rules live in T034)
- [X] T032 [US3] In `src/TripPlanner.Web/wwwroot/css/base.css` add at the top the six `@font-face` rules per contract section 3 (Bricolage variable `200 800` with latin-ext declared before latin; Atkinson 400 and 700 each with latin-ext before latin; `font-style: normal`, `font-display: swap`, `src: url("../fonts/<file>") format("woff2")`, and the `unicode-range` values listed in the contract), and after the `html, body` rule add `h1, h2, h3, .h1, .h2, .h3, .tp-display, .display-1, .display-2, .display-3, .display-4, .display-5, .display-6 { font-family: var(--tp-font-display); }`; set no font weight and add no `!important` (research D7)
- [X] T033 [P] [US3] In `src/TripPlanner.Web/Components/App.razor` add exactly one `<link rel="preload" href="fonts/bricolage-grotesque-latin-wght-normal.woff2" as="font" type="font/woff2" crossorigin />` directly after `<ResourcePreloader />`; use the literal href, not `@Assets[...]` (research D5)

### Tests

- [X] T034 [US3] Add `tests/TripPlanner.Web.Tests/Theme/TypographyAssetTests.cs` covering: `--tp-font-sans` and `--tp-font-display` each end in `var(--tp-font-system)`; `--tp-font-system` is the system stack; `base.css` has exactly six `@font-face` rules, each `font-display: swap`; no `@font-face` URL is remote (`http`, `https`, `//`), each is `../fonts/...` and the file exists under `wwwroot/fonts`; no font URL in any web stylesheet points outside the Web project; the heading rule uses `--tp-font-display` and `h4` is not in it; every font file has a license file and an `ATTRIBUTION.md` row; the preloaded display file is at most 80 KB and all fonts at most 250 KB; `App.razor` has exactly one font preload with `crossorigin`, `as="font"`, no `@Assets`, and an href equal to the CSS URL for that file (FR-013, FR-014, FR-015, FR-027)
- [X] T035 [P] [US3] Add `tests/TripPlanner.E2E.Tests/FontLoadingTests.cs` (opt-in like the other E2E tests, skipped without `TRIPPLANNER_E2E_BASEURL`): on public pages every font request is same-origin, the display font is requested once, and with `**/*.woff2` aborted there is no horizontal scroll at 360px, 768px, and 1280px

### Verification and measurements

- [X] T036 [US3] Run `dotnet build TripPlanner.slnx` and `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"`; expect green
- [X] T037 [US3] Start the app and measure tabular numerals (research D8): in a `.tp-num` element and a table cell compare the rendered width of `1111` against `0000`; equal widths mean Atkinson honors `tabular-nums`; record the result in Implementation notes
- [X] T038 [US3] Only if T037 shows unequal widths: add `--tp-font-numeric: var(--tp-font-system);` to `tokens.css`, apply it to `.tp-num` and `.table td` in the stylesheet that defines them, add a `TypographyAssetTests` assertion for the token, and re-measure; if T037 passed, mark this task N/A in Implementation notes and add nothing (FR-016)
- [ ] T039 [US3] On the trip page with a throttled network, measure the cumulative layout shift from the font swap (quickstart section 5 step 4); it must be 0.1 or less (SC-007). Only if it exceeds the budget or a control leaves tap range at 360px, add per-family metric-override fallback faces (`size-adjust`, `ascent-override`, `descent-override`) in `base.css` and record the values in `contracts/typography-shape-assets.md` (research D10); otherwise add nothing
- [X] T040 [US3] Visual weight check at 360px and 1280px: headings and the Home hero use Bricolage at Bootstrap's own weight (500; `.display-*` 300); body text requests for 500 render with the 400 file and 600 with the 700 file and stay legible; do not add a weight override (owner decision); if Bricolage looks too light, record it in Implementation notes as an owner follow-up
- [X] T041 [US3] If the app can run locally, run `dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~FontLoadingTests"`; otherwise do quickstart section 5 steps 1, 3, and 6 in a browser (same-origin requests and one preload with no duplicate download, `*.woff2` blocked with no overflow or clipped control, and a Greek or Cyrillic place name falling back cleanly) and record the outcome

**Checkpoint**: Trailhead typefaces ship same-origin with a system fallback; font tests green.

---

## Phase 6: User Story 4 - The trip details experience works exactly as before (Priority: P1)

**Goal**: Shape and map-tile values change, and the whole suite proves nothing else moved.

**Independent Test**: The full Web test suite and the browser regression set pass with no assertion changed except those naming palette, font, radius, or map-filter values; the trip overview, table, timeline, and map behave as before.

- [X] T042 [US4] In `tokens.css` set `--tp-radius-md: .5rem;` and `--tp-radius-lg: .75rem;`; leave `--tp-radius-sm` (`.375rem`), `--tp-radius-pill` (`999px`), and every spacing, size, and layout value unchanged (FR-018)
- [X] T043 [US4] In `tokens.css` under `[data-bs-theme="light"]` set `--tp-map-tile-filter: sepia(.15) saturate(.9);`; leave the dark value (`invert(1) hue-rotate(180deg) brightness(.9) contrast(.9)`) unchanged (FR-008)
- [X] T044 [P] [US4] In `tests/TripPlanner.Web.Tests/Theme/TripSurfaceStylesTests.cs` (around line 53) change the Day expectation from `--tp-map-tile-filter:\s*none;` to the sepia filter regex, keeping the Night regex and the "applied only to `.leaflet-tile-pane`" assertion
- [X] T045 [US4] Add a radius test to `TypographyAssetTests.cs`: `--tp-radius-md` is `.5rem`, `--tp-radius-lg` is `.75rem`, `--tp-radius-sm` and `--tp-radius-pill` are unchanged (radii still come from tokens via the existing `ImportantUsageTests.BorderRadius_UsesTheRadiusScale`)
- [X] T046 [US4] Run the full `dotnet test tests/TripPlanner.Web.Tests`; expect green with `ImportantUsageTests`, `ComponentStylesTests`, `BootstrapBridgeTests`, `NoRawColorLiteralsTests`, `NoEmojiInUiTests`, and `StylesheetsLoadInTheDocumentedOrder` unchanged in intent
- [X] T047 [US4] Review `git diff --stat` against `main`: the only changed source files are `tokens.css`, `base.css`, `App.razor`, `BrandMark.razor.css` (comment), the favicon, and the new font files; no `.cs` under `src`, no `.csproj`, `Directory.Packages.props`, `infra`, or `scripts` change, and `wwwroot/js/themeMode.js` and the theme cookie handling are untouched (FR-022, FR-023, FR-024, SC-013)
- [X] T048 [US4] If the app can run locally, run the regression set `dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~TripMapRenderingTests|FullyQualifiedName~TripTableViewFlowTests|FullyQualifiedName~TimelineFlowTests|FullyQualifiedName~PrintTripFlowTests|FullyQualifiedName~ThemePreferenceFlowTests|FullyQualifiedName~ThemeSystemModeFlowTests"`; note that flows needing `TRIPPLANNER_E2E_STORAGESTATE` (an authenticated session) are skipped without it; record what ran and what was skipped

**Checkpoint**: Shape and map tiles updated; behavior unchanged; suite green.

---

## Phase 7: User Story 5 - Logo and favicon match the interface (Priority: P2)

**Goal**: The sidebar mark and favicon use the same pine green and marigold as the interface. The favicon recolor landed in T017 with the token swap.

**Independent Test**: `BrandAssetColorTests` is green; the sidebar mark disc, favicon disc, and a primary button resolve to the same primary value in each theme.

- [X] T049 [P] [US5] In `src/TripPlanner.Web/Components/Shared/BrandMark.razor.css` fix the comment that mentions coral on the blue disc to marigold on the green disc (comment only; research D16)
- [X] T050 [P] [US5] Confirm `src/TripPlanner.Web/Components/Shared/BrandMark.razor` needs no edit: inline SVG, `currentColor` strokes, destination dot `var(--tp-accent)`, on-primary outline so the dot stays visible on the primary disc in both themes (Night marigold on mint is 1.08:1 without the ring); record "no change" in Implementation notes (FR-020)
- [X] T051 [US5] Run `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~BrandAssetColorTests"`, then in a browser compare the sidebar mark disc, the favicon disc, and a primary button in Day and Night (SC-004); every brand SVG color is a Trailhead palette value and no Coastline blue remains (FR-021)

**Checkpoint**: Brand marks agree with the UI in both themes.

---

## Phase 8: User Story 6 - Maintainable palette and documentation (Priority: P2)

**Goal**: A maintainer retunes from one place, the docs name Trailhead, and the guard tests are proven by a retune drill.

**Independent Test**: The retune drill fails with a message naming the pair, token, or value, and a clean revert returns the suite to green.

- [X] T052 [P] [US6] Update `docs/design/design-system.md` (plan "Documentation changes"): first paragraph names Trailhead and links `specs/046-trailhead-identity/contracts/color-palettes.md` and `typography-shape-assets.md` (note the typography contract supersedes the 035 font and radius rows); the Palettes section describes pine green, lake blue, warm stone (Day), and deep forest (Night); the accent rule says marigold; the success note says 4.29:1; the focus ring is blue; add a Typography section (faces and roles, system fallback, weight mapping 500 to regular and 600 to bold, self-hosted files and OFL licenses, the single literal-URL preload and why, how to add a face); the scales bullet adds `--tp-font-*`; the verification section lists `PaletteHueTests` and `TypographyAssetTests`; keep the Re-tuning steps and point them at the 046 contract
- [X] T053 [P] [US6] Update `docs/design/palette-options.md`: top paragraph says Trailhead (046) is the selected and shipped palette; add a Trailhead row to the compare table; label Option C superseded and keep it as history (its Coastline hex values are the permitted exception in T060); add a compact Trailhead section listing role hex values from the 046 contract
- [X] T054 [US6] Retune drill (quickstart section 7), reverting each change afterwards: lower Day `--tp-muted` until it drops below 4.5:1 on the page (contrast test names the pair); change a primary hex without its `--tp-primary-rgb` companion (parity test fails); change a token without updating the contract (sync test fails); add a violet value to a non-item token (hue test names it); confirm `git diff` is clean after reverting

**Checkpoint**: Docs match the shipped identity and the guard tests are proven.

---

## Phase 9: Polish and final validation

**Purpose**: Whole-feature verification, evidence, and handoff.

- [X] T055 Run `dotnet build TripPlanner.slnx` and confirm zero errors and no new warnings from the changed projects
- [X] T056 Run `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"` and then the full `dotnet test tests/TripPlanner.Web.Tests`; all green. The other test projects (`tests/TripPlanner.Api.Tests`, `tests/TripPlanner.Database.Tests`, `tests/deployment`) are untouched by this feature; run them only if the branch carries other changes
- [X] T057 Start the app (Aspire AppHost via `dotnet run --project src/TripPlanner.AppHost` or the `watch (Aspire hot reload)` task, or the Web project), set `$env:TRIPPLANNER_E2E_BASEURL`, install Chromium once, and run `dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~AccessibilityScanTests|FullyQualifiedName~ConditionEmulationTests|FullyQualifiedName~ShellAccessibilityTests|FullyQualifiedName~SidebarChromeRegressionTests|FullyQualifiedName~FontLoadingTests"`; axe scans pass in both themes at 1280px and 360px with no new exclusions (SC-010). If the app cannot run locally, record E2E as not run, with the reason, and the commands for the owner (known unrelated failures from 041 are listed in `specs/041-brand-identity-palette/tasks.md` Implementation notes)
- [X] T058 Contrast measurement: confirm `PaletteContrastTests` covers 42 pairs in both themes and all pass (4.5:1 text, 3:1 UI and focus), record the five tightest margins (Day border-strong on surface 3.20, Night border-strong on raised 3.24, Day subtle on surface 4.60, Day success on success-soft 4.61, Day secondary on secondary-soft 4.65) with their measured values, and confirm the weakest item-chip text ratio is at least 4.5 (SC-001)
- [X] T059 No-pink/purple check: run `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~PaletteHueTests"`; zero non-item color literals fall in the 255-345 degree hue band at 10% saturation or more, and the violet-sample test still flags (SC-002); the 16 item swatches and chips keep their stored values
- [X] T060 SC-003 check: search `src`, `tests` (excluding `TestResults`), `docs`, `specs`, and `.github` for the removed Coastline hex values from T013 and compare with T003; the only remaining occurrences are the superseded 041 contracts (and their pointers), the historical Option C section of `docs/design/palette-options.md`, and this feature's own spec, research, and tasks that name the old values; `#06192B` in Night `--tp-on-warning` is retained by design (research D13)
- [X] T061 Confirm the font budget and hygiene: preloaded display file 41,248 B (at most 80 KB), all fonts 113,452 B (at most 250 KB), both OFL files and `ATTRIBUTION.md` committed in `wwwroot/fonts/`, no stray font downloads elsewhere in the repository (SC-008, SC-009)
- [ ] T062 Manual check (the owner performs): in Light and then Dark (Profile Settings > Appearance) at 360px, 768px, and 1280px, open Home, Trips, one trip with legs and items (overview, table, timeline, and map views), and the Inbox, and walk quickstart section 4 (Day stone, white cards, deep-forest text, pine primaries; Night forest page, lighter-forest cards, mint primaries; no pink, purple, sea blue, or coral outside item swatches; marigold only decorative; Bricolage headings and Atkinson body; slightly tighter radii; success still reads as success next to pine buttons by icon and text; Day map faintly warm and Night map unchanged; tab icon and sidebar mark in both themes; timeline, table, add and assign, leg adjusting, date navigation, print, and sharing behave as before); record any finding in Implementation notes
- [ ] T063 Manual check (the owner performs): quickstart section 6 conditions: keyboard tab-through of the sidebar, a form, the trip table, and a dialog shows a 2px blue ring with 2px offset in both themes; forced colors keeps text, borders, focus, icons, and the brand mark visible; reduced motion adds no transition longer than 1 ms; System mode switches live with no flash of the wrong palette, and a saved Light, Dark, or System choice is unchanged after release
- [X] T064 Git hygiene: `git status` shows only the files named in `plan.md` Project Structure plus the font files and this feature's specs; stage by explicit path only (never `git add -A` or `git add .`), leave `docs/design/direction-previews.html` untracked and unstaged; when the owner asks for a commit, use a Conventional Commit subject such as `feat(web): replace Coastline with the Trailhead identity`
- [X] T065 Fill in the Implementation notes below (baseline, measurements from T022, T037, T039, T040, the E2E outcome, anything skipped, and any value nudged under FR-009) and tick every completed task

---

## Dependencies and order

- Phase 1 first; T002 and T003 are independent of each other. Phase 2 follows; T004 to T008 are independent files, T009 closes the phase.
- Phase 3 is atomic for the suite: T010 to T013 (tests), T014 to T016 (tokens, same file, in order), T017 and T018 (favicon, E2E) can run in parallel with each other, and T019 needs T008. T021 runs after all of T010 to T019. T022 and T023 follow T021.
- Phase 4 needs Phase 3 (the focus value is already in `tokens.css`). T024 needs T014; T026 needs T024.
- Phase 5 is independent of Phases 3 and 4 in content but edits `tokens.css` and `BrandingPaletteCssTests.cs` again, so run it after Phase 3 to avoid merge conflicts. Order inside: T028 -> T029 (needs the files) -> T030 and T032 and T033 (T033 is [P]) -> T031 with T030 (same moment the font token changes) -> T034 (needs T029, T032, T033) and T035 -> T036 -> T037 -> T038 and T039 (only if needed) -> T040 -> T041.
- Phase 6 needs Phase 3 and Phase 5's `TypographyAssetTests.cs` (T045 appends to it). T042 and T043 edit `tokens.css` in order; T044 is [P]; T046 after T042 to T045.
- Phase 7 needs T017. T049 and T050 are [P].
- Phase 8: T052 and T053 are [P] and may start once Phase 5 values are final; T054 runs after Phases 3 to 6 so the drill sees the final test set.
- Phase 9 last. T062 and T063 are performed by the owner and gate sign-off, not the build.

### Parallel opportunities

- Phase 2: T005, T006, T007, T008 together.
- Phase 3: T010, T011, T012, T013 together; then T017, T018, T019 together while T014 to T016 proceed in `tokens.css`.
- Phase 5: T033 and T035 alongside the `base.css` and `tokens.css` edits.
- Phase 7: T049 with T050. Phase 8: T052 with T053.

## Implementation strategy

**MVP**: Phases 1 to 3. The new palette ships everywhere with enforced contrast and the hue guard; add Phase 4 so the focus ring evidence is complete, then Phase 5 (fonts), Phase 6 (shape, map, regression), Phase 7 (brand marks), and Phase 8 (docs and drill). Each phase ends green and leaves `main` shippable.

## Task counts

| Phase | Tasks | Count |
|---|---|---|
| 1 Setup | T001-T003 | 3 |
| 2 Foundational | T004-T009 | 6 |
| 3 US1 Palette (includes US5 favicon T017) | T010-T023 | 14 |
| 4 US2 Focus ring | T024-T027 | 4 |
| 5 US3 Typography | T028-T041 | 14 |
| 6 US4 Behavior preserved | T042-T048 | 7 |
| 7 US5 Logo and favicon | T049-T051 | 3 |
| 8 US6 Docs and maintainability | T052-T054 | 3 |
| 9 Polish and validation | T055-T065 | 11 |
| **Total** | | **65** |

## Implementation notes

**Baseline (T001)**: branch `046-trailhead-identity`; `dotnet build TripPlanner.slnx` 0 errors (45 pre-existing warnings); Theme tests 154 passed. **Network (T002)**: all eight jsDelivr URLs returned 200 and byte counts matched the contract. **Coastline hex count (T003)**: 28 lines across `src`, `tests`, `docs`, `.github` for the 8 listed hexes; after the change 17, all in the historical Option C section of `palette-options.md`, the legacy-hex and violet-sample tests, and nothing under `src` or `.github`.

**Values**: no color was nudged. Every Trailhead contract value passed the sync, contrast (42 pairs, both themes), RGB-parity, hue-band, and brand-asset tests as written (FR-009 not exercised). `--tp-focus` moved in T014 with the other roles because the document-sync test requires it.

**Accent review (T020)**: `--tp-accent` is used only by the BrandMark destination dot. `--tp-accent-text` is used once, for the `share` category icon in `TripUpdatesCard.razor.css` (a category cue, not state). Bootstrap warning still maps to `--tp-warning`. No fix needed.

**Focus review (T025)**: every focus indicator reads `--tp-focus` with `--tp-focus-width` and `--tp-focus-offset`; the `outline: none` rules (`h1:focus`, `.app-main:focus`, editor header `h2:focus`) are programmatic-focus targets with a visible `:focus-visible` replacement or heading cue. No change.

**Side checks (T022)**: CIE76 success vs primary 13.2 Day and 9.4 Night (threshold 8); success stays unchanged. White hero text over the retinted overlay, computed against a pure-white photo pixel: 12.91 (strong), 7.33 (mid), 10.49 (mobile strong), 6.82 (mobile soft), all at or above 4.5; the soft end of the desktop gradient is on the right edge where no text sits.

**Tightest margins (T058)**: Day border-strong on surface 3.20, Night border-strong on raised 3.24, Day subtle on surface 4.60, Day success on success-soft 4.61, Day secondary on secondary-soft 4.65; focus on surface 5.13 Day and 8.04 Night; Day success on the sunken surface 4.29 (documented limit, not a tested pair).

**Typography (T037-T040)**: Atkinson honors `tabular-nums` (1111, 0000, and 8888 all render 40.91px in `.tp-num` and a table cell; the proportional default differs, 25.73 vs 41.48), so T038 is N/A and no `--tp-font-numeric` token was added. Layout shift with the fonts delayed on a throttled connection (600ms latency, 200 KB/s): CLS 0.0001 and 0 at 1280px, 0 and 0.0227 at 360px on Home and FAQ, within the 0.1 budget; no metric-override faces added. Headings render in Bricolage at Bootstrap's weight with no override; Home hero and body text checked at 360px and 1280px in both themes and read cleanly. The trip page needs a signed-in session, so the CLS measurement there (T039) is not done.

**Retune drill (T054)**: lowering Day `--tp-muted` failed `PaletteContrastTests` naming the pair and ratio (2.37, 2.96, 2.65); a primary RGB companion off by one failed `BootstrapBridgeTests.RgbCompanionTriplets_EqualTheirHexRoles`; a token changed without the contract failed `PaletteDocumentSyncTests`; a violet `--tp-border` failed `PaletteHueTests` naming the token, value, and hue. `tokens.css` was restored byte-identical (hash verified).

**Test results**: Theme tests 166 passed. Full `TripPlanner.Web.Tests` 1064 passed, 0 failed, 3 skipped (pre-existing skips). E2E against the Web project alone on `http://localhost:5079` (Chromium, no sign-in): AccessibilityScan, ConditionEmulation, ShellAccessibility, SidebarChromeRegression, and FontLoading all passed; with the regression set (TripMapRendering, TripTableViewFlow, TimelineFlow, PrintTripFlow, ThemePreferenceFlow, ThemeSystemModeFlow) the run was 56 passed, 0 failed, 15 skipped; the 15 skipped need `TRIPPLANNER_E2E_STORAGESTATE` and `TRIPPLANNER_E2E_TRIP_ID`. `TripPlanner.Api.Tests`, `TripPlanner.Database.Tests`, and `tests/deployment` were not run (untouched).

**Deviations from the plan**: `TypographyAssetTests` also asserts that no web stylesheet references `jsdelivr`, and the radius test was added there (T045). The `@font-face` `unicode-range` lists use a space after each comma (same values as the contract). The BrandMark inline SVG needed no change (T050). Not done: T039 (trip-page CLS), T062 and T063 (owner-performed manual checks).

**Git**: nothing staged or committed by this work; `docs/design/direction-previews.html` untouched.
