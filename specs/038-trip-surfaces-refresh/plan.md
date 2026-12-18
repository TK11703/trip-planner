# Implementation Plan: Trip Surfaces Refresh

**Feature**: `038-trip-surfaces-refresh` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `035-design-tokens-theme-engine`, `037-core-components-refresh`

**Working branch**: `038-trip-surfaces-refresh` (stacked on `037-core-components-refresh`)

## Summary

Restyle the trip-specific surfaces using the token and component systems. Timeline items become tinted chips driven by `tp-item-<name>` classes (the class mapping is created in 035 T029); the itinerary table gains a below-768px stacked layout implemented in CSS with explicit ARIA roles; maps get a token-defined tile filter in dark mode with themed popups and controls; Home, empty states, and chat adopt shared surfaces. No endpoints, data, or interaction logic change.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS; vanilla JS (`tripMap.js`, `tripTimeline.js`).

**Primary Dependencies**: Bootstrap 5.3.3, Leaflet (vendored), tokens from 035, components from 037. No new packages.

**Storage**: None. **Testing**: bUnit, Playwright (viewport and color-scheme emulation exist), screenshot-based luminance checks for the map.

**Constraints**: Preserve test ids, ids (`item-<id>`, `leg-<id>`), keyboard behavior, and timeline geometry (inline widths/positions stay as dynamic styles); no raw colors; no `!important` except to counter Leaflet's own `!important` with a one-line reason.

**Scale/Scope**: `TripTimeline.razor`, `TripItineraryTable.razor`, `TripMap.razor` and favorites map modal, about 8 page/components, 3 scripts, 1 stylesheet (`trip-surfaces.css`) plus scoped CSS.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V | PASS | PASS | No stack, API, DB, or container change |
| VI Tokens | PASS | PASS | Item chips, map filter, hero scrim all tokenized |
| VII Accessibility | PASS | PASS | 4.5:1 chip text; not color-only; stacked table keeps semantics |
| VIII Bootstrap usage | PASS | PASS | Utilities and bridge; Leaflet overrides documented |
| IX Visual language | PASS | PASS | Border-first chips and cards |
| Project instructions | PASS | PASS | Behavior tests retained and extended |

## Design decisions

1. **Chip anatomy**: `background: var(--tp-item-<name>-chip)`, `border-inline-start: 4px solid var(--tp-item-<name>)`, `color: var(--tp-text)`, 1px `--tp-border` outline, radius sm, no shadow. Hover: border color from the swatch; focus: global focus ring. Replaces `filter: brightness(1.05)`.
2. **Class mapping**: `TripTimeline.razor` and `ItemColorSelect.razor` already map color names to `tp-item-<name>` classes (035 T029); this feature restyles them and removes the inline `--tp-item` custom property.
3. **Outside-leg**: keep dashed outline using `--tp-warning`; add the existing tooltip text as an `aria-label` suffix and a small icon so color is not the only cue.
4. **Leg band**: `color-mix(primary-soft 70%, raised)` with a 1px primary edge at 55% (tokens `--tp-timeline-band*` derived in tokens.css).
5. **Stacked itinerary table (below 768px)**: `table, thead, tbody, tr, td { display: block }` with `role="table|rowgroup|row|cell|columnheader"` added in markup; each `td` gets `data-label` shown via `::before`. Rationale: one DOM, no duplicated markup. Risk: CSS `display` changes can strip implicit roles in some browsers, hence explicit roles; screen-reader smoke test required (T016).
6. **Map filter**: token `--tp-map-tile-filter` = `none` (Day) and `invert(1) hue-rotate(180deg) brightness(.9) contrast(.9)` (Night, expressed with `light-dark()`-compatible resolution via `[data-bs-theme]`). Applied to `.leaflet-tile-pane` only. Popups, controls, and attribution restyled with overlay tokens to override Leaflet's white defaults. A `MutationObserver` is not needed because the filter is CSS driven by `data-bs-theme`, which updates live.
7. **Hero**: keep `home-hero.jpg`; replace literal gradients with `--tp-hero-scrim-start/mid/end` (fixed dark, theme-independent) and `--tp-on-image` text tokens. Add a test sampling worst-case region contrast.
8. **Update categories**: note, share, and change use info, warning, and primary soft backgrounds with icons.
9. **Print**: chips and tables are re-sourced to `--tp-print-*` in print rules so the printed look is unchanged.

## Project Structure

### Documentation

```text
specs/038-trip-surfaces-refresh/
├── spec.md
├── plan.md
├── quickstart.md
└── tasks.md
```

No data model or API contract. Cross-reference: `035/contracts/color-palettes.md` §3 (item chips).

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  wwwroot/css/trip-surfaces.css                 # new: timeline chips, itinerary stacking, map, hero
  wwwroot/css/{tokens,app}.css                  # hero/map tokens; remove migrated rules
  wwwroot/js/{tripMap,tripTimeline}.js          # no logic change; remove inline color constants if any
  Components/Timeline/TripTimeline.razor        # chip classes, outside cue
  Components/Trips/{TripItineraryTable,TripMap,TripCard,TripUpdatesCard,RecentTripsList,NoTripsEmptyState}.razor(.css)
  Components/Pages/{Home,Favorites}.razor, Pages/Trips/*.razor.css
  Components/Favorites/FavoritePlaceMapModal.razor
  Components/Layout/TripDataChat.razor(.css)
tests/
  TripPlanner.Web.Tests/{Timeline,Trips,Pages}/
  TripPlanner.E2E.Tests/{Timeline*,TripTableViewFlow*,TripMapRendering*,TripLocationMapFlow*,FirstImpressionFlow*}.cs
```

**Structure Decision**: Web only. `trip-surfaces.css` loads after `components.css` and before `app.css`; recorded in the 035 load-order contract.

## Risks

- Stacked-table accessibility; mitigated by explicit roles plus screen-reader smoke test and an axe check in 039.
- Inversion filter shifts map hues (water/land); acceptable per owner decision; marker colors are unaffected because markers are outside the tile pane.
- Timeline pixel geometry must not change; add a geometry regression test (chip left/width equals pre-change values).
- Many E2E tests pin timeline colors or table structure; update presentational assertions only.
