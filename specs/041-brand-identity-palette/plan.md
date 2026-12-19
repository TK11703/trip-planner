# Implementation Plan: Brand Identity and Coastline Palette

**Feature**: `041-brand-identity-palette` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `035`, `039`

**Working branch**: to be created from the current head when implementation starts (stacked on `040-remove-topbar-theme-preference`).

## Summary

Replace the palette values in `tokens.css` with Coastline Day and Night, redraw the brand mark and favicon from tokens, delete unreferenced brand SVGs, replace emoji with icon-set glyphs, and move the canonical palette contract and its tests from Atlas to Coastline. Token names, bridge, layout, and behavior are untouched, so the change is value-level plus assets.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS; one inline SVG; no new JavaScript.

**Primary Dependencies**: Existing Blazor, Bootstrap 5.3.3, tokens and bridge from 035. No new packages.

**Storage**: None. **Testing**: xUnit and bUnit (Web.Tests), Playwright and axe (E2E, opt-in as in 039).

**Target Platform**: Evergreen browsers; 320px and up.

**Performance Goals**: No added requests; the favicon and mark are smaller than the SVGs they replace.

**Constraints**: Constitution VI-IX; no `!important` added; no raw color outside `tokens.css` except the documented favicon exception; token names stable.

**Scale/Scope**: 1 token file, about 12 Razor call sites for icons, 1 icon component, 2 brand files, 4 deletions, 3 test classes added or updated, 3 documents.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Stack, domain, API, DB, containers | PASS | PASS | No change |
| VI Design tokens | PASS | PASS | Values only; brand assets now covered by `BrandAssetColorTests` |
| VII Accessibility | PASS | PASS | Contract evidence plus existing 039 axe scans; focus 7.39 to 9.22:1 |
| VIII Bootstrap usage | PASS | PASS | Bridge unchanged; no `!important` |
| IX Visual language | PASS | PASS | Coastline identity, no emoji icons |
| X Task flow and feedback | n/a | n/a | Delivered by 042-045 |
| Project instructions | PASS | PASS | No endpoint, SQL, or contract change |

## Design decisions

1. **Values only.** Because 035 routed every color through tokens, the identity change is one file plus assets. This keeps the risk surface small and the diff reviewable.
2. **Violet focus ring.** Blue primary and a blue ring would blur together; violet stays at least 7.39:1 in both themes (see research D2).
3. **Coral is decorative.** It sits near danger red, so it is restricted by rule and checked in review, not by color alone.
4. **Delete before redraw.** Four SVGs are unreferenced, so deleting them removes about 65 stale hex values instead of retinting them (research D3).
5. **Favicon exception.** A standalone SVG cannot read page tokens, so it carries hex bound to the contract by a test (research D4).
6. **Contract moves, tests follow.** The 041 contract becomes canonical; 035's is marked superseded; the sync test path and palette labels change in the same commit so the suite stays green.
7. **Icons by tone.** `StateMessage` maps tone to an icon so callers stop passing text glyphs.

## Project Structure

### Documentation

```text
specs/041-brand-identity-palette/
├── spec.md
├── plan.md
├── research.md
├── quickstart.md
├── tasks.md
└── contracts/
    ├── color-palettes.md
    └── brand-assets.md
```

No data model or API contract: nothing persisted changes.

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  wwwroot/css/tokens.css                           # Coastline values, hero retint, header comment
  wwwroot/img/brand/trip-planner-favicon.svg       # redrawn, light and dark
  wwwroot/img/brand/{trip-planner-mark,trip-planner-globe,home-welcome,about-illustration}.svg   # deleted
  Components/Shared/BrandMark.razor(.css)          # route-and-pin mark
  Components/Shared/ActionIcon.razor               # clock, folder, pin, globe, lock, sparkle, close
  Components/Shared/StateMessage.razor             # icon by tone
  Components/Pages/{Home,Faq}.razor
  Components/Pages/EmailIngestion/InboxDrafts.razor
  Components/Trips/{TripAccessState,RecentTripsList}.razor
  Components/Layout/{MainLayout,TripDataChat}.razor
tests/
  TripPlanner.Web.Tests/Theme/{PaletteDocumentSyncTests,PaletteContrastTests,BrandingPaletteCssTests}.cs   # updated
  TripPlanner.Web.Tests/Theme/{BrandAssetColorTests,NoEmojiInUiTests}.cs                                   # new
  TripPlanner.E2E.Tests/SidebarChromeRegressionTests.cs                                                    # comment and expected values
docs/design/{design-system,palette-options}.md
.github/workflows/ui-quality.yml                   # path filter for the 041 contract
specs/035-design-tokens-theme-engine/contracts/color-palettes.md   # one-line superseded pointer
```

**Structure Decision**: Web project and its tests only. Dependency direction unchanged.

## Risks

- The blue and navy item swatches sit near the new primary. Mitigation: swatches are small edge marks and chip tints; the icon and title carry meaning (see contract section 3).
- Coral near danger red. Mitigation: decorative-only rule, `--tp-accent-text` for text, and review of every use of `--tp-accent` in T012.
- Day success text on the sunken surface is 4.49:1. Mitigation: documented limit; success text stays on raised or success-soft backgrounds; axe scans in 039 cover the screens.
- E2E tests pin old computed colors. Mitigation: T010 updates expected values from the contract.
- Cached stylesheets. Mitigation: assets are fingerprinted already; no action.
