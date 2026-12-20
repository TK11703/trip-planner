# Contract: Brand Assets and Icons

> Sections 3 (Favicon) and 4 (Hero overlay tokens) are superseded by the [046 color contract](../../046-trailhead-identity/contracts/color-palettes.md) and [046 typography, shape, and assets contract](../../046-trailhead-identity/contracts/typography-shape-assets.md); the mark shape and icon set stay as built.

**Feature**: `041-brand-identity-palette`

## 1. Asset inventory

| File | Referenced by | Decision |
|---|---|---|
| `wwwroot/img/brand/trip-planner-favicon.svg` | `App.razor` icon and apple-touch-icon links | Redraw (section 3) |
| `wwwroot/img/brand/trip-planner-mark.svg` | Nothing found in `src` or `tests` | Delete |
| `wwwroot/img/brand/trip-planner-globe.svg` | Nothing found | Delete |
| `wwwroot/img/brand/home-welcome.svg` | Nothing found | Delete |
| `wwwroot/img/brand/about-illustration.svg` | Nothing found | Delete |
| `wwwroot/img/brand/home-hero.jpg` | `app.css` hero background | Keep; retint overlay tokens only |
| `wwwroot/img/brand/ATTRIBUTION.md` | License record for the photo | Keep; remove rows for deleted files if any |
| `Components/Shared/BrandMark.razor` | Sidebar, drawer | Redraw inline SVG (section 2) |

Task T002 re-runs the reference search (including `tests/`, `.github/`, and `docs/`) before any deletion, and keeps a file if a reference is found.

## 2. Mark: route and pin

- Concept: a map pin at the origin, a dashed route arc, and a node at the destination. Replaces the wire-frame globe.
- Rendering: inline `<svg viewBox="0 0 48 48" fill="none">` in `BrandMark.razor`; strokes use `currentColor`; the destination node uses `var(--tp-accent)` as a fill. No gradient, no `<defs>`, no raw hex.
- Placement: the mark sits on the existing primary disc, so strokes are `--tp-on-primary` (set by the disc's `color`).
- Compact rail: the disc and mark only; expanded: the mark plus the "Trip Planner" text in `--tp-text`.
- Accessibility: the SVG is `aria-hidden="true"`; the link keeps `aria-label="Trip Planner home"`.
- Forced colors: the mark uses `currentColor`, so it follows system colors; the accent dot becomes `CanvasText`.
- Print: hidden with the chrome (unchanged).

## 3. Favicon

A standalone SVG cannot read page tokens, so it may carry raw hex (Constitution VI exception). Every value MUST equal a token value:

| Element | Light (`prefers-color-scheme: light`) | Dark |
|---|---|---|
| Disc fill | `#0B5CAD` (`--tp-primary` Day) | `#6AB0FF` (`--tp-primary` Night) |
| Pin and route strokes | `#FFFFFF` (`--tp-on-primary` Day) | `#06192B` (`--tp-on-primary` Night) |
| Destination dot | `#E4572E` (`--tp-accent` Day) | `#FF8A66` (`--tp-accent` Night) |

The switch uses an embedded `<style>` with `@media (prefers-color-scheme: dark)`. The apple-touch-icon points to the same file and therefore shows the light values on iOS.

## 4. Hero overlay tokens

`--tp-hero-bg` and the six `--tp-hero-scrim-*` tokens move from base `#06101A` to `#08141E` with their current alpha values. `--tp-on-image*` tokens are unchanged. The hero text contrast check in `BrandingPaletteCssTests` continues to apply.

## 5. Icon set additions

`Components/Shared/ActionIcon.razor` gains these names (24px line icons, `currentColor`, same stroke width as existing icons):

| New name | Replaces | Where used |
|---|---|---|
| `clock` | 🕑, 🕐 | Home tip badge, Inbox draft start time |
| `folder` | 🗂️ | Home tip badge |
| `pin` | 📌 | Home tip badge (alias of `map-pin` is acceptable) |
| `map-pin` (existing) | 📍 | Inbox draft location |
| `globe` | 🌐 | FAQ question marker |
| `lock` | 🔐 | `TripAccessState` sign-in required |
| `sparkle` | ✦ | Trip data chat button, `StateMessage` default icon |
| `close` | 🗙 | Blazor error banner dismiss in `MainLayout` (alias of `cancel` is acceptable) |
| `refresh` (existing) | ↻ | Session expired state |
| `warning` (existing) | ⚠ | Not available state |
| `car`, `train`, `flight`, `boat` (existing) | 🚗 🚆 ✈️ ⛴️ | Home transport cues |

## 6. `StateMessage` icon contract

`StateMessage.Icon` changes from a text character to an icon name. Tone defaults: `info` -> `info`, `warning` -> `warning`, `success` -> `success`, `danger` -> `warning`. Call sites pass an explicit name only to override. Existing call sites in `RecentTripsList` and `TripAccessState` are migrated in the same change. The icon stays `aria-hidden="true"`.

## 7. Verification

| Check | Test |
|---|---|
| No emoji or pictograph in interface Razor files | `NoEmojiInUiTests` (new) |
| Brand SVG hex values are palette values | `BrandAssetColorTests` (new) |
| Mark uses `currentColor` and no raw hex | `BrandAssetColorTests` |
| Favicon light and dark values match the contract | `BrandAssetColorTests` |
| Hero overlay text contrast | `BrandingPaletteCssTests` (updated) |
