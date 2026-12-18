# Research: Brand Identity and Coastline Palette

**Feature**: `041-brand-identity-palette` | Source: audit of `src/TripPlanner.Web` on 2026-12-18 and the options review in `docs/design/palette-options.md`.

## Baseline (before)

| Measure | Value |
|---|---|
| Palette | Atlas: teal `#0E6E80` / `#3FCFAE`, indigo secondary, amber accent, cool blue-gray neutrals |
| Brand SVGs | 5 files; 1 referenced (favicon); about 65 hex values using the older teal `#1F7A8C`, indigo `#4F5BD5`, cyan `#6FE3FF`, amber `#F0A500` |
| Sidebar mark | Inline wire-frame globe in `BrandMark.razor` |
| Emoji used as interface icons | 15 uses in 7 files (Home, Faq, InboxDrafts, StateMessage, TripAccessState, MainLayout, TripDataChat) |
| Icon set | 48 names in `ActionIcon.razor`; includes car, train, flight, boat, map-pin, warning, success |
| Tests pinning the old palette | `BrandingPaletteCssTests`, comment in `SidebarChromeRegressionTests` |

## Decisions

### D1 - Option C, Coastline

- **Decision**: Sea-blue primary on warm sand (Day) and deep navy (Night), sea-green secondary, coral accent.
- **Why**: Approved by the owner on 2026-12-18 after review of three options. It replaces the stock teal-and-indigo look and keeps the brand hue clear of the red, green, and amber status hues.
- **Alternatives**: A refined teal (low risk, little change) and B midnight-and-brass (most distinctive); both recorded in `docs/design/palette-options.md`.

### D2 - Violet focus ring

- **Decision**: Focus is `#5B2FC2` Day and `#C9A8FF` Night.
- **Why**: With a blue primary, a blue ring is hard to tell from a focused primary control. Violet is distinct from blue, coral, and the status hues, and measures 7.39:1 on the Day page and 9.22:1 on the Night page.
- **Alternatives**: Night gold `#FFD166` measured 12.75:1 but would split the identity between themes; Day dark ink matches body text and reads as a border.

### D3 - Delete unreferenced SVGs

- **Decision**: Remove `trip-planner-mark.svg`, `trip-planner-globe.svg`, `home-welcome.svg`, and `about-illustration.svg`.
- **Why**: A search of `src` and `tests` found no reference to them; they exist only as stale color. Deleting them satisfies the token rule without redrawing art nobody renders. Task T002 repeats the search over `.github` and `docs` first.
- **T002 result (2026-12-18)**: No reference in `src`, `tests`, `docs`, or `.github`; matches were only historical task lists in specs 004 and 013 and build output. The four files were deleted and the favicon was redrawn.
- **Alternatives**: Retint all four (about 65 hex edits, no visible effect).

### D4 - Favicon carries raw hex, enforced by a test

- **Decision**: A single SVG with a `prefers-color-scheme` style block; each hex must equal a contract value.
- **Why**: A standalone SVG loaded by the browser tab cannot read page custom properties.
- **Alternatives**: Two favicon files with scripted swap (extra JavaScript and flash); raster icons (blurry on dense displays).

### D5 - Route-and-pin mark, drawn with `currentColor`

- **Decision**: Replace the globe with a pin, dashed route arc, and destination dot.
- **Why**: It says "route between places" rather than "world", works at 16px, and takes theme colors from the disc it sits on.
- **Alternatives**: Keep the globe and only recolor (generic); suitcase or compass glyphs (cliched, harder at small sizes).

### D6 - Coral is not state

- **Decision**: Accent is for decoration; `--tp-accent-text` carries accent text.
- **Why**: Coral is close to danger red in hue; mixing meanings would break the rule that color never signals state alone.

### D7 - Day secondary is `#17726C`

- **Decision**: Darker than the `#1B7F79` first proposed.
- **Why**: `#1B7F79` gave 4.08:1 on the tinted secondary fill (below 4.5:1); `#17726C` gives 5.74:1 on raised and 4.86:1 on the fill.

### D8 - Item swatches unchanged

- **Decision**: Keep all 16 swatch values; recompute chip fills for the new raised surfaces.
- **Why**: Swatch names are stored data and user-chosen. Chip text ratios stay at 8.42:1 or better.

## Open items

None. The owner approved option C and the feature set on 2026-12-18.
