# Contract: Contrast Evidence (timeline chips and the other changed pairs)

**Feature**: `049-trip-surfaces-trailhead` | Companion to [`trip-surfaces.md`](trip-surfaces.md). Every number below was computed at plan time with the same algorithm the tests use (`Wcag.Luminance`, `Wcag.Ratio`, `Wcag.Mix` in `tests/TripPlanner.Web.Tests/Theme/WebAssets.cs`: WCAG 2.x relative luminance, sRGB mix like CSS `color-mix(in srgb, ...)`, values rounded to 8 bits). `TimelineChipContrastTests` and `PaletteContrastTests` recompute them and fail when a pair drops below its threshold. Values are Trailhead Day / Night from `specs/046-trailhead-identity/contracts/color-palettes.md` and `tokens.css`. No token is added or changed by this feature.

## 1. Backdrops

| Backdrop | Day | Night | How it is built |
|---|---|---|---|
| Lane (`.ttl-scroll` and `.ttl-lane`) | `#FFFFFF` | `#17241D` | `--tp-surface-raised` |
| Leg band (`.ttl-leg-band`) | `#CEDED8` | `#396750` | `--tp-timeline-band` = `color-mix(in srgb, var(--tp-primary) 22%, var(--tp-surface-raised))` Day, `... 40% ...` Night |
| Chip fill | swatch 18% over raised | swatch 22% over raised | `--tp-item-<color>-chip` (unchanged) |

A chip sits over the lane or, inside its leg's date range, over the band; the boundary must clear 3:1 against both.

## 2. Chip border: candidates against the two backdrops (3:1 required, WCAG 1.4.11)

| Border token | Day lane | Day band | Night lane | Night band | Verdict |
|---|---|---|---|---|---|
| `--tp-border` (today) | 1.45 | 1.04 | 1.35 | 1.83 | fails |
| `--tp-border-strong` | 3.98 | 2.86 | 3.24 | 1.31 | fails against the band |
| `--tp-subtle` | 5.74 | 4.11 | 5.98 | 2.42 | fails in Night against the band |
| **`--tp-muted`** | **7.33** | **5.26** | **7.62** | **3.08** | **passes (chosen)** |
| `--tp-text` (hover, focus, and the fallback) | 14.99 | 10.75 | 13.86 | 5.61 | passes with margin |

The border is one token for every swatch, so these five rows are the boundary evidence for all 16 colors in both themes (32 combinations). Headroom is smallest for `--tp-muted` against the Night band (0.08).

## 3. The 4px swatch edge cannot be the boundary

Swatch color against the lane and the band (shown only to record why the 1px token border is required; the edge stays as identity):

| Swatch | Day lane | Day band | Night lane | Night band |
|---|---|---|---|---|
| slate | 4.76 | 3.41 | 3.38 | 1.37 |
| teal | 3.74 | 2.69 | 4.29 | 1.74 |
| blue | 5.17 | 3.71 | 3.11 | 1.26 |
| green | 5.01 | 3.59 | 3.21 | 1.30 |
| gold | **1.84** | **1.32** | 8.73 | 3.53 |
| orange | 3.62 | 2.59 | 4.44 | 1.80 |
| red | 6.57 | 4.72 | **2.44** | **1.01** |
| purple | 5.70 | 4.09 | **2.82** | **1.14** |
| pink | 3.53 | 2.53 | 4.56 | 1.84 |
| indigo | 6.29 | 4.51 | **2.56** | **1.03** |
| cyan | **2.43** | **1.74** | 6.62 | 2.68 |
| lime | **1.98** | **1.42** | 8.14 | 3.29 |
| amber | **2.15** | **1.54** | 7.48 | 3.03 |
| brown | 7.09 | 5.09 | **2.27** | **1.09** |
| magenta | 4.71 | 3.38 | 3.41 | 1.38 |
| navy | 10.36 | 7.43 | **1.55** | **1.59** |

## 4. Chip title, outside-leg icon and outline, focus ring against each chip fill

Title text `--tp-text` (4.5 required), outside-leg icon and dashed outline `--tp-warning` (3 required), focus ring `--tp-focus` (3 required). The fill is the same for hover and focus states (only the border changes), so these cover the states.

| Swatch | Day fill | Day text | Day warning | Day focus | Night fill | Night text | Night warning | Night focus |
|---|---|---|---|---|---|---|---|---|
| slate | `#E3E6EA` | 11.97 | 5.20 | 5.10 | `#283635` | 10.85 | 7.01 | 6.02 |
| teal | `#D3ECEA` | 12.10 | 5.26 | 5.16 | `#153D35` | 10.34 | 6.68 | 5.74 |
| blue | `#D8E3FB` | 11.64 | 5.06 | 4.96 | `#1A324A` | 11.32 | 7.31 | 6.29 |
| green | `#DAE8E1` | 11.86 | 5.15 | 5.05 | `#1C382A` | 10.98 | 7.09 | 6.10 |
| gold | `#FBF2E2` | 13.49 | 5.86 | 5.75 | `#45452B` | 8.46 | 5.47 | 4.70 |
| orange | `#F5E5DA` | 12.21 | 5.31 | 5.20 | `#3E3422` | 10.53 | 6.80 | 5.85 |
| red | `#F2D7D5` | 11.03 | 4.80 | 4.70 | `#3A241C` | 12.49 | 8.07 | 6.94 |
| purple | `#E7DCFC` | 11.45 | 4.98 | 4.88 | `#2D294B` | 11.83 | 7.64 | 6.57 |
| pink | `#FCDEED` | 12.00 | 5.22 | 5.11 | `#462C38` | 10.79 | 6.97 | 5.99 |
| indigo | `#DFDEFA` | 11.40 | 4.95 | 4.86 | `#232B49` | 11.96 | 7.73 | 6.64 |
| cyan | `#D2F2F7` | 12.70 | 5.52 | 5.41 | `#134445` | 9.33 | 6.03 | 5.18 |
| lime | `#E9F6D5` | 13.28 | 5.77 | 5.66 | `#2F491B` | 8.66 | 5.60 | 4.81 |
| amber | `#FDEED3` | 13.10 | 5.69 | 5.58 | `#483F19` | 9.05 | 5.85 | 5.03 |
| brown | `#EBDDD4` | 11.30 | 4.91 | 4.81 | `#322A1A` | 12.22 | 7.89 | 6.78 |
| magenta | `#F4D8F7` | 11.43 | 4.97 | 4.87 | `#3C2445` | 11.83 | 7.64 | 6.57 |
| navy | `#D7DCEA` | 10.93 | 4.75 | 4.66 | `#192935` | 12.84 | 8.29 | 7.13 |
| **minimum** | | **10.93** | **4.75** | **4.66** | | **8.46** | **5.47** | **4.70** |

Result: all 32 combinations pass title text, icon and outline, and focus ring with no per-swatch text or border adjustment. Swatch values, tinted fills, the color picker, and the stored color names are untouched (FR-021).

## 5. Other pairs introduced or changed

| Surface | Pair (foreground on background) | Needs | Day | Night | Where enforced |
|---|---|---|---|---|---|
| Today pill | `--tp-on-primary` on `--tp-primary` | 4.5 | 6.41 | 8.42 | `PaletteContrastTests` (`on-primary`, `primary`) |
| Today header | `--tp-text` on `--tp-primary-soft` | 4.5 | 12.14 | 11.20 | `PaletteContrastTests` (`text`, `primary-soft`) |
| Count chip | `--tp-secondary` on `--tp-secondary-soft` | 4.5 | 4.65 | 6.91 | `PaletteContrastTests` (`secondary`, `secondary-soft`) |
| Trip dates, chip icons off-chip | `--tp-secondary` on `--tp-surface-raised` | 4.5 | 5.67 | 8.26 | `PaletteContrastTests` (`secondary`, `surface-raised`) |
| Table header | `--tp-text` on `--tp-surface` | 4.5 | 12.03 | 14.48 | `PaletteContrastTests` (`text`, `surface`) |
| Row hover (`--tp-hover`) | `--tp-text` / `--tp-link` / `--tp-muted` | 4.5 | 13.34 / 7.23 / 6.52 | 11.29 / 8.21 / 6.21 | `TimelineChipContrastTests` (derived tint, same mix as `--tp-hover`) |
| Timeline day header | `--tp-text` on `--tp-surface` | 4.5 | 12.03 | 14.48 | as above |
| Timeline hour labels | `--tp-muted` on `--tp-surface` | 4.5 | 5.88 | 7.96 | `PaletteContrastTests` (`muted`, `surface`) |
| Map marker | `--tp-primary` fill against `--tp-surface-raised` ring | 3 | 6.41 | 8.16 | `PaletteContrastTests` (`primary`, `surface-raised`, 3.0) |
| Map marker dot | `--tp-on-primary` on `--tp-primary` | 3 | 6.41 | 8.42 | `PaletteContrastTests` |
| Map controls | `--tp-text` on `--tp-surface-raised` | 4.5 | 14.99 | 13.86 | `PaletteContrastTests` |
| Map control border | `--tp-border-strong` on `--tp-surface-raised` | 3 | 3.98 | 3.24 | `PaletteContrastTests` |
| Popup text | `--tp-text` on `--tp-surface-overlay` | 4.5 | 14.99 | 12.29 | `PaletteContrastTests` |
| Popup link | `--tp-link` on `--tp-surface-overlay` | 4.5 | 8.12 | 8.94 | **added** to `PaletteContrastTests` |
| Popup subline | `--tp-muted` on `--tp-surface-overlay` | 4.5 | 7.33 | 6.76 | **added** to `PaletteContrastTests` |
| Chip hover and focus border | `--tp-text` on lane / band | 3 | 14.99 / 10.75 | 13.86 / 5.61 | `TimelineChipContrastTests` |

Disabled zoom buttons (`--tp-disabled-text`) are exempt from contrast (inactive components); they keep their boundary and the disabled state is also shown by the unavailable hover and the `aria-disabled` Leaflet sets.

## 6. Attribution over arbitrary tiles

Backing is `color-mix(in srgb, var(--tp-surface-raised) 85%, transparent)` over the tile, so the worst case is the tile at either extreme. Text is `--tp-muted`, link is `--tp-link` (4.5 required).

| Tile under the backing | Day backing | Day muted | Day link | Night backing | Night muted | Night link |
|---|---|---|---|---|---|---|
| Black | `#D9D9D9` | 5.19 | 5.76 | `#141F19` | 8.03 | 10.62 |
| Mid gray | `#ECECEC` | 6.20 | 6.88 | `#27322C` | 6.30 | 8.34 |
| White | `#FFFFFF` | 7.33 | 8.12 | `#3A453F` | 4.73 | 6.26 |

All pass, so the attribution keeps its text, link, and backing unchanged (FR-030). The Night filter inverts tiles, so a white tile under the Night backing is the extreme and not the common case.

## 7. Test design that computes this

```text
TimelineChipContrastTests (Theme namespace; uses WebAssets + Wcag)
  swatches   = PlainHexTokens() filtered to the 16 tp-item-* hex values
  tokens     = LightDarkHexTokens()
  band       = Mix(primary, surface-raised, pct)   // pct parsed from the --tp-timeline-band declaration (22 Day, 40 Night)
  chipPct    = 18 Day, 22 Night                      // parsed from the tp-item-slate-chip declaration
  borderTok  = token named in the .ttl-item rule's "border: 1px solid var(--tp-...)" in trip-surfaces.css
  for each swatch, theme:
      fill = Mix(swatch, raised, chipPct)
      assert Ratio(text, fill)    >= 4.5
      assert Ratio(warning, fill) >= 3.0
      assert Ratio(focus, fill)   >= 3.0
      assert Ratio(borderTok, raised) >= 3.0 and Ratio(borderTok, band) >= 3.0
      assert Ratio(text, raised) >= 3.0 and Ratio(text, band) >= 3.0   // hover and focus border
  attribution: for tile in {#000000, #808080, #FFFFFF}: backing = Mix(raised, tile, 0.85)
      assert Ratio(muted, backing) >= 4.5 and Ratio(link, backing) >= 4.5
```

The harness browser test repeats the title, boundary, and icon checks from `getComputedStyle` for each of the 16 `tp-item-<color>` classes in a skeleton lane and band, in both themes, so a cascade mistake (a rule overriding `color` or `border-color`) fails even when the tokens are right.
