# Contract: Typography, Shape, and Brand Assets (Trailhead)

**Feature**: `046-trailhead-identity` | Companion to [`color-palettes.md`](color-palettes.md) (colors, contrast, favicon hex). This file records everything else the identity changes: font tokens and files, the shape scale, the map tile filter, the heading rule, the preload, and the brand-asset edits. `tokens.css` and `base.css` MUST mirror it; the tests in section 7 fail when they disagree.

## 1. Token changes (`wwwroot/css/tokens.css`)

Token names are unchanged except for the two additions marked new.

| Token | Before (Coastline) | After (Trailhead) | Notes |
|---|---|---|---|
| `--tp-font-system` (new) | n/a | `system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, "Noto Sans", sans-serif, "Apple Color Emoji", "Segoe UI Emoji"` | The previous `--tp-font-sans` value, moved here so both families share one fallback |
| `--tp-font-sans` | the system stack | `"Trip Planner Zero", "Atkinson Hyperlegible", var(--tp-font-system)` | Body, controls, tables, navigation, `h4`-`h6`. `--bs-body-font-family` still maps from it |
| `--tp-font-display` (new) | n/a | `"Bricolage Grotesque", var(--tp-font-system)` | `h1`-`h3`, `.h1`-`.h3`, `.tp-display`, `.display-1`-`.display-6` |
| `--tp-font-numeric` (conditional) | n/a | `var(--tp-font-system)` | Added only if the tabular-numeral check in research D8 fails; applies to `.tp-num` and `.table td` |
| `--tp-radius-md` | `.625rem` | `.5rem` | Buttons, inputs, `--bs-border-radius` |
| `--tp-radius-lg` | `1rem` | `.75rem` | Cards, modals, `--bs-border-radius-lg` |
| `--tp-radius-sm`, `--tp-radius-pill` | `.375rem`, `999px` | unchanged | |
| `--tp-map-tile-filter` | Day `none`; Night `invert(1) hue-rotate(180deg) brightness(.9) contrast(.9)` | Day `sepia(.15) saturate(.9)`; Night unchanged | Set under `[data-bs-theme]`; applied only to `.leaflet-tile-pane` |
| `--tp-weight-*`, `--tp-text-*`, spacing, motion, layers | | unchanged | No other scale moves |
| All color roles, derived colors, hero overlays, RGB companions | Coastline | per [`color-palettes.md`](color-palettes.md) | Values only |

Color role retint checklist for `tokens.css` (the contract file is the authority for each value): surfaces (4), text (3), borders (2), primary (5), secondary (3), accent (3), status companions that change (`--tp-on-primary`, `--tp-on-secondary`, `--tp-on-accent` only; success, warning, danger, info, and their soft and on-* values keep today's values), focus, `--tp-hover` (formula unchanged), `--tp-scrim`, `--tp-shadow-1`, `--tp-shadow-overlay`, `--tp-shadow-color`, the six `--tp-hero-scrim-*` tokens plus `--tp-hero-bg`, and the eleven RGB companions per theme. The header comment names Trailhead and points at the 046 contract.

## 2. Font files (`wwwroot/fonts/`)

Committed unmodified from the pinned Fontsource packages. Download URLs are `https://cdn.jsdelivr.net/npm/<package>@<version>/files/<file>` and `https://cdn.jsdelivr.net/npm/<package>@<version>/LICENSE`.

| File in `wwwroot/fonts/` | Family and role | Package and version | Bytes | Preload |
|---|---|---|---|---|
| `bricolage-grotesque-latin-wght-normal.woff2` | Bricolage Grotesque, display, latin | `@fontsource-variable/bricolage-grotesque@5.3.2` | 41,248 | Yes (only file) |
| `bricolage-grotesque-latin-ext-wght-normal.woff2` | Bricolage Grotesque, display, latin-ext | same | 18,716 | No |
| `atkinson-hyperlegible-latin-400-normal.woff2` | Atkinson Hyperlegible, regular, latin | `@fontsource/atkinson-hyperlegible@5.3.1` | 17,208 | No |
| `atkinson-hyperlegible-latin-700-normal.woff2` | Atkinson Hyperlegible, bold, latin | same | 17,524 | No |
| `atkinson-hyperlegible-latin-ext-400-normal.woff2` | Atkinson Hyperlegible, regular, latin-ext | same | 9,384 | No |
| `atkinson-hyperlegible-latin-ext-700-normal.woff2` | Atkinson Hyperlegible, bold, latin-ext | same | 9,372 | No |
| `OFL-Bricolage-Grotesque.txt` | Package `LICENSE` (OFL 1.1) | variable package | about 4.4 KB | n/a |
| `OFL-Atkinson-Hyperlegible.txt` | Package `LICENSE` (OFL 1.1) | static package | about 4.6 KB | n/a |
| `ATTRIBUTION.md` | Package, version, source URL, size, and SHA-256 per file | n/a | n/a | n/a |

Budgets (SC-009): preloaded file at most 80 KB (41,248 B); all font files together at most 250 KB (113,452 B). Latin and Latin Extended only; Vietnamese, other scripts, italics, and weights 200, 300, and 800 are not shipped.

## 3. `@font-face` declarations (top of `wwwroot/css/base.css`)

Seven rules, latin-ext declared before latin so the latin face wins for the characters both cover (the order Fontsource uses). The seventh (revision 2026-12-22) is `"Trip Planner Zero"`: the Bricolage latin file at weight `200 800` with `unicode-range: U+0030`, so body text shows an unslashed zero and dates read more easily. Each rule has `font-style: normal`, `font-display: swap`, and `src: url("../fonts/<file>") format("woff2")`.

| Family | Weight | Files (in declaration order) |
|---|---|---|
| `"Bricolage Grotesque"` | `200 800` (variable) | `...-latin-ext-wght-normal.woff2`, `...-latin-wght-normal.woff2` |
| `"Atkinson Hyperlegible"` | `400` | `...-latin-ext-400-normal.woff2`, `...-latin-400-normal.woff2` |
| `"Atkinson Hyperlegible"` | `700` | `...-latin-ext-700-normal.woff2`, `...-latin-700-normal.woff2` |

`unicode-range`, copied from each package's `latin.css` and `latin-ext.css` (Fontsource metadata, 2026-12-19):

- latin: `U+0000-00FF,U+0131,U+0152-0153,U+02BB-02BC,U+02C6,U+02DA,U+02DC,U+0304,U+0308,U+0329,U+2000-206F,U+20AC,U+2122,U+2191,U+2193,U+2212,U+2215,U+FEFF,U+FFFD`
- latin-ext, Atkinson: `U+0100-02BA,U+02BD-02C5,U+02C7-02CC,U+02CE-02D7,U+02DD-02FF,U+0304,U+0308,U+0329,U+1D00-1DBF,U+1E00-1E9F,U+1EF2-1EFF,U+2020,U+20A0-20AB,U+20AD-20C0,U+2113,U+2C60-2C7F,U+A720-A7FF`
- latin-ext, Bricolage: the same, with `U+20AD-20C4` in place of `U+20AD-20C0`

Rules for these declarations: no `http`, `https`, or protocol-relative URL; every URL is `../fonts/...` and resolves to a file in `wwwroot/fonts`; no raw color literal (the existing raw-color scan covers `base.css`). Weight mapping for the body family: a request for 500 uses the 400 file, a request for 600 uses the 700 file.

## 4. Heading and display rule (`wwwroot/css/base.css`, after the body rule)

```css
h1, h2, h3, .h1, .h2, .h3, .tp-display, .display-1, .display-2, .display-3, .display-4, .display-5, .display-6 {
    font-family: var(--tp-font-display);
}
```

Only the family is set; weights, sizes, and line heights keep their current values. `h4`-`h6` and `.h4`-`.h6` are not in the list and inherit `--tp-font-sans`. The body rule `html, body { font-family: var(--tp-font-sans); }` is unchanged. No `!important` is added. Tabular numerals stay on `.tp-num` and `.table th, .table td`.

## 5. Preload (`Components/App.razor` head)

Exactly one font preload, after `<ResourcePreloader />`, with a literal href (not `@Assets[...]`) so it equals the URL the stylesheet requests:

```html
<link rel="preload" href="fonts/bricolage-grotesque-latin-wght-normal.woff2" as="font" type="font/woff2" crossorigin />
```

No other font is preloaded, and no preload is added to any other page or layout.

## 6. Brand assets

| Asset | Change |
|---|---|
| `wwwroot/img/brand/trip-planner-favicon.svg` | Six hex values per [`color-palettes.md`](color-palettes.md) section 5; `<desc>` text "on a blue disc" becomes "on a green disc"; structure unchanged |
| `Components/Shared/BrandMark.razor` | No change (inline SVG, `currentColor` strokes, destination dot `var(--tp-accent)`) |
| `Components/Shared/BrandMark.razor.css` | Comment only: coral on the blue disc becomes marigold on the green disc |
| Hero photo and overlay | `home-hero.jpg` unchanged; overlay tokens retinted per the color contract |
| `wwwroot/img/brand/ATTRIBUTION.md` | Unchanged |
| `wwwroot/fonts/ATTRIBUTION.md`, two OFL files | New (section 2) |

## 7. Verification

| Check | Test |
|---|---|
| Documented roles equal `tokens.css`; item swatches equal tokens | `PaletteDocumentSyncTests` (reads the 046 contract) |
| Every documented pair meets its threshold, including the two added pairs | `PaletteContrastTests` (label text says Trailhead) |
| No non-item color literal in `tokens.css` is pink or purple | `PaletteHueTests` (new) |
| Brand SVG hex values are 046 palette values; favicon equals `tp-primary`, `tp-on-primary`, `tp-accent` | `BrandAssetColorTests` (reads the 046 contract) |
| Primary, secondary, accent, focus, page values and removed Coastline values | `BrandingPaletteCssTests` (updated) |
| RGB companions equal hex roles | `BootstrapBridgeTests.RgbCompanionTriplets_EqualTheirHexRoles` (unchanged) |
| Day map filter is sepia; Night unchanged; filter only on the tile pane | `TripSurfaceStylesTests.MapTileFilter_IsDefinedPerResolvedTheme_AndAppliedOnlyToTheTilePane` (updated) |
| Font tokens end in the system stack; `@font-face` set is exactly the seven rules; all `font-display: swap`; no remote or out-of-project URL; every file exists; budgets; license and attribution rows; heading rule; one preload equal to the CSS URL | `TypographyAssetTests` (new) |
| Radius values are `.5rem` and `.75rem`; radii still come from tokens | `TypographyAssetTests` and `ImportantUsageTests.BorderRadius_UsesTheRadiusScale` (unchanged) |
| Stylesheet order unchanged | `BrandingPaletteCssTests.StylesheetsLoadInTheDocumentedOrder` (unchanged) |
| Night primary label color | `SidebarChromeRegressionTests` (E2E; expected `rgb(8, 35, 26)`, comment says forest) |
| Same-origin fonts, one display request, no overflow with fonts blocked | `FontLoadingTests` (new E2E, opt-in) and the quickstart manual pass |
