# Implementation Plan: Trailhead Brand Identity

**Feature**: `046-trailhead-identity` | **Date**: 2026-12-19 | **Spec**: [spec.md](spec.md) | **Depends on**: `035`, `039`, `041` (values superseded; structure kept)

**Working branch**: `046-trailhead-identity`, cut from `main`. Features are no longer stacked: this branch merges to `main` on completion and does not depend on any other open feature branch.

## Summary

Replace the Coastline palette with Trailhead (pine green, lake blue, marigold accent, warm stone and deep forest neutrals), add two self-hosted typefaces with a system fallback, tighten two radii, retint the Day map tiles, switch the focus ring to blue, and recolor the favicon. Because 035 routed every color through tokens, the palette is a value swap in `tokens.css`; typography adds six `@font-face` rules to `base.css`, one heading rule, and one preload in `App.razor`; the brand mark needs no redraw. Layout, routes, copy, and behavior do not change, so `main` stays shippable with this feature alone. The shipped palette and its evidence are in [`contracts/color-palettes.md`](contracts/color-palettes.md); fonts, shape, preload, and assets are in [`contracts/typography-shape-assets.md`](contracts/typography-shape-assets.md). Decisions and their alternatives are in [`research.md`](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS (custom properties, `light-dark()`, `@font-face`); one Razor head edit. No new JavaScript, no C# change.

**Primary Dependencies**: Existing Blazor, Bootstrap 5.3.3 (vendored, unedited), Leaflet, tokens and bridge from 035. New assets only: six `woff2` files and two OFL license texts under `wwwroot/fonts`. No package, no CSS preprocessor, no font service, no new tile provider (FR-024).

**Storage**: None. No schema, API, or contract change; stored theme preferences and item swatch names are untouched, so there is no migration.

**Testing**: xUnit and bUnit (`TripPlanner.Web.Tests`, Theme tests run in `ui-quality.yml`), Playwright and axe (`TripPlanner.E2E.Tests`, opt-in through `TRIPPLANNER_E2E_BASEURL`), plus the manual matrix in the quickstart.

**Target Platform**: Evergreen browsers (`light-dark()` support unchanged from 035); 320px and up; Azure Container Apps (static files ship in the existing publish output).

**Project Type**: Web application, Web project and its tests only.

**Performance Goals**: One display-font request on the critical path (41,248 B, preloaded); all fonts 113,452 B against a 250 KB budget; no invisible-text period (`font-display: swap`); layout shift from the font swap at 0.1 or less.

**Constraints**: Constitution VI-IX; no `!important` added; no raw color outside `tokens.css` (except the checked favicon); token names stable (two font tokens added, one conditional); no remote font origin; `UseStaticFiles` unchanged.

**Scale/Scope**: 1 token file edited, 1 base stylesheet edited (6 `@font-face`, 1 heading rule), 1 Razor head edit, 1 favicon, 1 comment, 8 font and license files plus an attribution file, 1 constitution amendment, 2 design docs, 1 instruction block, 1 workflow path, 6 test files updated and 3 added.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Stack, domain, API, DB, containers | PASS | PASS | No C#, SQL, API, or container change; fonts are static files in the existing publish output |
| VI Design tokens | PASS | PASS | Colors stay in `tokens.css`; font and radius values are tokens; favicon hex still bound to the contract by `BrandAssetColorTests`; no raw color elsewhere |
| VII Accessibility | PASS | PASS | Contract evidence for 42 pairs recomputed independently; focus 5.13 to 8.53:1; axe scans and condition tests rerun; hue-band and font fallback checks added |
| VIII Bootstrap usage | PASS | PASS | Bridge unchanged; no `!important`; vendored files untouched; the heading `font-family` rule sits in `base.css` with the other element defaults because Bootstrap sets no heading family and exposes no variable (research D7) |
| IX Visual language | FAIL | PASS after amendment | Principle IX names the Coastline identity and "the system-UI font stack"; shipping Trailhead requires amending it (outline step 1, research D14). See Complexity Tracking |
| X Task flow and feedback | n/a | n/a | Delivered by 042-045; unchanged |
| Design System Constraints (new fonts need plan justification) | n/a | PASS | Research D1-D9 record sources, licenses, subsets, budgets, fallback, and preload |
| Development Workflow (independent vertical slice) | PASS | PASS | Values, fonts, and assets only; main is shippable on its own |
| Project instructions (`.github/copilot-instructions.md`) | PASS | PASS | No endpoint, SQL, or identity change; tests added for every observable change; follows `docs/design/design-system.md` |

## Design decisions

1. **Values first.** Colors, radii, focus, and the map filter are edits to `tokens.css`; the bridge, `base.css` focus rules, and components already read the tokens. The diff is reviewable and reversible in one file.
2. **Contract is the source of truth; tests make it so.** The 046 contract replaces 041's as the file the sync, contrast, and brand-asset tests read. The starting values were recomputed independently at plan time and pass (research D11), so nothing is nudged before implementation.
3. **Self-host, subset, and bound the payload.** Two families, six files, latin and latin-ext only, 113 KB total, one 41 KB preload (research D1-D3). Files come from pinned Fontsource builds on jsDelivr; licenses and hashes are committed.
4. **Preload by literal URL.** The preload equals the stylesheet's `url()`, never `@Assets[...]`, so the file is fetched once whether or not fingerprinting is later adopted (research D5).
5. **Fallback first, tuning only if measured.** Every font stack ends in the system stack; metric-override fallback faces and a numeric-font token are added only if the layout-shift or tabular-numeral measurements fail (research D8, D10).
6. **Test the rule, not the values, where possible.** The hue-band test scans every non-item hex in `tokens.css`; the typography test checks structure (no remote URL, `swap`, files exist, budgets, one preload) instead of pinning font bytes.
7. **No redraw.** The route-and-pin mark already uses `currentColor` and the accent token; only the favicon hex changes (research D16).
8. **Governance travels with the change.** The constitution amendment ships in this feature so the repository never contradicts itself (research D14).

## Project Structure

### Documentation (this feature)

```text
specs/046-trailhead-identity/
├── spec.md
├── plan.md
├── research.md
├── quickstart.md
├── checklists/requirements.md
└── contracts/
    ├── color-palettes.md              # palette, contrast evidence, favicon hex (from the spec step)
    └── typography-shape-assets.md     # font tokens and files, @font-face, preload, shape, assets, verification map
```

No `data-model.md`: nothing persisted changes. No API contract: no interface changes. `tasks.md` is produced by `/speckit.tasks`.

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  wwwroot/css/tokens.css                   # Trailhead values, derived tints, hero retint, RGB companions, --tp-font-system/-display, radius md/lg, Day map filter, header comment
  wwwroot/css/base.css                     # 6 @font-face rules (top), heading and display font rule
  wwwroot/fonts/                           # 6 woff2, OFL-Bricolage-Grotesque.txt, OFL-Atkinson-Hyperlegible.txt, ATTRIBUTION.md (new)
  wwwroot/img/brand/trip-planner-favicon.svg   # 6 hex values, <desc> text
  Components/App.razor                     # one font preload in <head>
  Components/Shared/BrandMark.razor.css    # comment only
tests/
  TripPlanner.Web.Tests/Theme/
    BrandingPaletteCssTests.cs             # updated: Trailhead values and names, legacy list, font-stack test replaced
    PaletteContrastTests.cs                # updated: label text, doc comment path, two added pairs
    PaletteDocumentSyncTests.cs            # updated: contract path -> 046
    BrandAssetColorTests.cs                # updated: contract path -> 046, comment
    TripSurfaceStylesTests.cs              # updated: Day map filter regex
    PaletteHueTests.cs                     # new
    TypographyAssetTests.cs                # new
    WebAssets.cs                           # Wcag helper gains an HSL function (test-only)
  TripPlanner.E2E.Tests/
    SidebarChromeRegressionTests.cs        # updated: Night label rgb(8, 35, 26), comment
    FontLoadingTests.cs                    # new, opt-in
docs/design/design-system.md               # Trailhead, typography, shape, focus, accent rule, 046 paths
docs/design/palette-options.md             # Trailhead selected, Coastline superseded
.specify/memory/constitution.md            # 1.3.0: Principle IX identity and typography
.github/workflows/ui-quality.yml          # path filter adds the 046 contracts
.github/copilot-instructions.md            # SPECKIT block -> 046 plan; branching note (done in the planning step)
specs/041-brand-identity-palette/contracts/color-palettes.md   # one-line "superseded by 046" pointer
specs/041-brand-identity-palette/contracts/brand-assets.md     # one-line pointer for sections 3 and 4
```

**Structure Decision**: Web project and its tests only; dependency direction unchanged. Documentation and workflow files change only where they name the old identity or the old contract path.

## Requirement coverage

| Requirements | Delivered by | Checked by |
|---|---|---|
| FR-001, FR-002, FR-003, FR-009, FR-010 | `tokens.css` values and companions per the color contract | `PaletteDocumentSyncTests`, `PaletteContrastTests`, `BootstrapBridgeTests` (parity), `BrandingPaletteCssTests` |
| FR-004, FR-026 | Palette has no pink or purple; item swatches exempt | `PaletteHueTests`, `NoRawColorLiteralsTests`, axe scans |
| FR-005 | `--tp-focus` blue; ring width and offset unchanged | `PaletteContrastTests` (focus on page, raised, surface), `ShellAccessibilityTests` (E2E) |
| FR-006, FR-007 | Swatches and status values untouched | `PaletteDocumentSyncTests` (swatches), `ItemColorSelectTests`, contract section 3 check |
| FR-008, FR-015 | Day filter in `tokens.css`; font tokens end in the system stack | `TripSurfaceStylesTests`, `TypographyAssetTests` |
| FR-011 | Hero tokens retinted; alpha unchanged | Palette sync, quickstart section 3 step 4 |
| FR-012, FR-016, FR-017 | Heading rule and `@font-face` in `base.css`; `.tp-num` unchanged | `TypographyAssetTests`, quickstart section 5 |
| FR-013, FR-014 | `wwwroot/fonts`, licenses, `font-display: swap`, one literal preload | `TypographyAssetTests`, `FontLoadingTests`, quickstart section 5 |
| FR-018 | `--tp-radius-md` and `-lg` values | `TypographyAssetTests`, `ImportantUsageTests` |
| FR-019, FR-020, FR-021 | Favicon hex, mark unchanged, comment | `BrandAssetColorTests` |
| FR-022, FR-023, FR-024 | No other file changes; no C# or package change | Existing Web, E2E, and print suites; review of the diff |
| FR-025, FR-027 | Test updates, 041 pointer, workflow path, new font tests | The test classes above |
| FR-028 | `design-system.md`, `palette-options.md` | Review; links resolve |

## Implementation outline (input to `/speckit.tasks`)

Order matters only where noted.

1. **Governance and pointers**: amend the constitution to 1.3.0 (research D14); add the "superseded by 046" pointers to the two 041 contracts; add the 046 contract paths to `ui-quality.yml`. (SPECKIT block and branching note: done in the planning step.)
2. **Fonts**: create `wwwroot/fonts`, download the eight files from the contract URLs, verify byte counts, record SHA-256 in `ATTRIBUTION.md` (quickstart section 1). Needs network to jsDelivr.
3. **Tokens**: edit `tokens.css` (colors, derived tints, hero, RGB companions, font tokens, radius, Day map filter, header comment) from the contracts.
4. **Typography wiring**: add the six `@font-face` rules and the heading rule to `base.css`; add the single preload to `App.razor`.
5. **Brand assets**: recolor the favicon and update its `<desc>`; fix the `BrandMark.razor.css` comment.
6. **Tests** (can start with step 1; must pass before step 7): update the five existing Web test files and the E2E label expectation; add `PaletteHueTests`, `TypographyAssetTests`, and `FontLoadingTests`; extend `Wcag` with HSL.
7. **Measure and tune**: run the quickstart checks; add the metric-override fallback or `--tp-font-numeric` only if section 5 steps 4 or 5 fail; nudge a color within its hue family only if a test fails, and update the contract in the same change.
8. **Docs**: update `design-system.md` and `palette-options.md` (section "Documentation changes" below).
9. **Verify and hand off**: `dotnet build TripPlanner.slnx`, the Theme and full Web tests, the opt-in E2E set, the manual matrix at 360px, 768px, and 1280px in both themes.

### Test changes in detail

| Test | Change |
|---|---|
| `BrandingPaletteCssTests` | `LightTheme_UsesCoastlinePalette` and `DarkTheme_UsesCoastlinePalette` become Trailhead and assert Day primary `#1F6B4F`, page `#F6F2E8`, secondary `#1F6F8B`, accent `#E3A21A`, focus `#0B57D0`; Night primary `#6CCB9C`, page `#0F1A15`, secondary `#7CC4DC`, accent `#F2B544`, focus `#8AB4FF`. `LegacyPalettes_AreRemoved` adds the removed Coastline values (research D13, not the retained status values). `FontStack_IsSystemUi_WithNoWebFontDownload` is removed: its two assertions invert (the app now ships `@font-face`), and the remote-font and system-fallback rules move to `TypographyAssetTests` |
| `PaletteContrastTests` | Doc comment and failure label say Trailhead and the 046 path; add `{ "border-strong", "surface", 3.0 }` and `{ "focus", "surface", 3.0 }` |
| `PaletteDocumentSyncTests`, `BrandAssetColorTests` | Contract path `specs/046-trailhead-identity/contracts/color-palettes.md` |
| `TripSurfaceStylesTests` | Day regex expects `sepia(.15) saturate(.9)`; the Night regex and the "tile pane only" assertion stay |
| `PaletteHueTests` (new) | Scans every `#RRGGBB(AA)` literal in `tokens.css` except `--tp-item-<name>` lines; fails on saturation 10% or more with hue 255-345, naming token and value; a sample test proves a violet value is flagged |
| `TypographyAssetTests` (new) | `--tp-font-sans` and `--tp-font-display` end in `var(--tp-font-system)`; `--tp-font-system` is the system stack; `base.css` has exactly the six `@font-face` rules, each `font-display: swap`; no `@font-face` URL is remote or protocol-relative, every URL is `../fonts/...` and the file exists under `wwwroot/fonts`; no font URL in any stylesheet points outside the Web project; the heading rule uses `--tp-font-display` and `h4` is not in it; every font file has a license file and an `ATTRIBUTION.md` row; display preload file at most 80 KB and font total at most 250 KB; `App.razor` has exactly one font preload, `crossorigin`, `as="font"`, no `@Assets`, and its href equals the resolved CSS URL; radius tokens are `.5rem` and `.75rem` |
| `SidebarChromeRegressionTests` (E2E) | Night expected label becomes `rgb(8, 35, 26)` (`--tp-on-primary` Night `#08231A`); comment says forest and pine |
| `FontLoadingTests` (new, E2E, opt-in) | On public pages: every font request is same-origin, the display font is requested once, and with `**/*.woff2` aborted there is no horizontal scroll at 360px, 768px, and 1280px |

Tests that already pass unchanged in intent: `NoRawColorLiteralsTests`, `BootstrapBridgeTests` (RGB parity and mappings), `ImportantUsageTests`, `ComponentStylesTests`, `StylesheetsLoadInTheDocumentedOrder`, `ItemColorSelectTests`, `NoEmojiInUiTests`, and the E2E axe, condition-emulation, and shell tests.

### Documentation changes (step 8)

- `design-system.md`: first paragraph and palettes section name Trailhead and the 046 contracts (and note that the typography contract supersedes the 035 font and radius rows); the palettes section describes pine, lake blue, stone, and forest; the accent rule says marigold; the success note says 4.29:1; the focus ring is blue; a new "Typography" section covers faces and roles, the system fallback, weight mapping (500 uses regular, 600 uses bold), the self-hosted files and licenses, the single preload and why it is a literal URL, and how to add a face; the scales bullet adds `--tp-font-*`; the verification section lists the hue and typography tests.
- `palette-options.md`: top paragraph says Trailhead (046) is selected and shipped; the compare table gains a Trailhead row; Option C is labeled superseded (kept as history); a compact Trailhead section lists role hex values from the contract.
- `.github/copilot-instructions.md`: SPECKIT block points at `specs/046-trailhead-identity/plan.md` and states that branches are cut from `main` and merged on completion, not stacked (done in the planning step).

## Risks

- **Font files are a network step.** `cdn.jsdelivr.net` was reachable from the planning machine and `registry.npmjs.org` was not; a blocked network needs a manual download. Mitigation: URLs, versions, sizes, and a manual fallback source are recorded.
- **Tabular numerals unknown for Atkinson.** Table digits could lose alignment. Mitigation: measure first; the system-stack numeric token is the documented fix (research D8).
- **Layout shift on swap.** Different font metrics can move text. Mitigation: SC-007 measurement; metric-override faces only if needed (research D10).
- **Weight snapping.** 500 renders as regular and 600 as bold in the body face. Mitigation: accepted in the spec; visual pass at 360px and 1280px; Atkinson Next is the recorded alternative.
- **Blue focus ring near info and secondary blues.** Focus `#0B57D0` and the lake-blue secondary and info colors are all blue. Mitigation: the ring is a 2px outline offset by 2px, distinct by shape and measured at 3:1 or better on every surface; the E2E shell focus test checks it in both themes.
- **Info, secondary, and success near other brand colors.** Info versus lake blue, success versus pine. Mitigation: status always carries icon and text (Principle VII); the contract's success separation rule applies.
- **Night marigold near warning amber.** Mitigation: accent never marks state; warnings carry icon and text (contract section 1).
- **Retained navy ink.** Night `--tp-on-warning` `#06192B` stays (status values unchanged) and is excluded from the legacy-hex test (research D13).
- **Cached assets.** Stylesheets and fonts are not fingerprinted by this app; browsers revalidate with `ETag`. A stale cached `tokens.css` shows the old look until it revalidates; nothing breaks. Fonts are new files, so there is no stale copy.
- **Preload mismatch.** A preload that does not equal the CSS URL downloads the file twice. Mitigation: literal href, a structural test, and the network-log check.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| Principle IX says "Coastline" and "the system-UI font stack"; this feature replaces both | The product identity and its typography are the feature | Shipping without amending leaves the constitution contradicting the code and the plan; the amendment is a 1.3.0 edit to one principle and the sync report (research D14) |
| New UI dependency: two self-hosted typefaces (Design System Constraints require explicit justification) | FR-012 and FR-013 make type part of the identity, and the app must not call a third-party font service | System fonts only would meet the constraint but not the spec; a font CDN breaks same-origin and privacy; justification, sources, subsetting, budget, and licenses are in research D1-D9 |
