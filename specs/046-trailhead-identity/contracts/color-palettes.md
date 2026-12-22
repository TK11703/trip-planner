# Contract: Color Palettes (Deep Pacific Day / Deep Pacific Night)

**Feature**: `046-trailhead-identity` | **Canonical source of truth for color decisions.** It supersedes `specs/041-brand-identity-palette/contracts/color-palettes.md` (Coastline Day / Coastline Night) and, through it, `specs/035-design-tokens-theme-engine/contracts/color-palettes.md` (Atlas). `src/TripPlanner.Web/wwwroot/css/tokens.css` MUST mirror this file; `PaletteDocumentSyncTests` and `PaletteContrastTests` fail when they disagree.

**Revision (2026-12-22)**: the Deep Pacific palette replaces the Trailhead pine-green values. Token names, typography, shape, and layout from 046 are unchanged.

Ratios are WCAG 2.2 relative-luminance contrast computed from the hex values below. Thresholds: 4.5:1 text, 3:1 non-text UI and focus. Re-tune by editing a value here and in `tokens.css`, then re-run the Theme tests.

**Starting points, not fixed values.** The brand direction is an open-sea-blue primary, ridge-green secondary, sunset-orange accent, cool mist neutrals (Day) and deep sea neutrals (Night). The contrast tests, the RGB-companion parity test, and the other Theme tests are the authority: a value that fails MAY be nudged (lightness first, then saturation) until the tests pass, as long as it stays in its hue family, and this file is updated in the same change. Hue families: primary and link 193-200 degrees (blue), secondary 85-95 degrees (green), accent 27-30 degrees (orange), neutrals 150-200 degrees (cool).

## 1. Role tokens

All tokens use the `--tp-` prefix. Token names are unchanged from 041; only values change, so no component CSS needs to be edited to adopt the palette.

| Role | Token | Deep Pacific Day (light) | Deep Pacific Night (dark) | Use |
|---|---|---|---|---|
| Background | `--tp-page` | `#F4F6F4` | `#07141A` | Page background (mist / deep sea) |
| Surface (sunken) | `--tp-surface` | `#E7ECEA` | `#0B1C24` | Sidebar, table headers, input wells, striping |
| Surface (raised) | `--tp-surface-raised` | `#FFFFFF` | `#10242E` | Cards |
| Surface (overlay) | `--tp-surface-overlay` | `#FFFFFF` | `#18323E` | Modals, panels, dropdowns, popovers |
| Text | `--tp-text` | `#0F222B` | `#E9F4F5` | Body and headings |
| Text muted | `--tp-muted` | `#43575F` | `#A9C1C8` | Secondary text, captions |
| Text subtle | `--tp-subtle` | `#52666E` | `#8FA9B1` | Placeholders, hints |
| Border | `--tp-border` | `#D6DFDC` | `#1F3B47` | Decorative dividers and card edges |
| Border strong | `--tp-border-strong` | `#71827F` | `#557B89` | Form-control and meaningful boundaries |
| Primary (open-sea blue) | `--tp-primary` | `#0D5673` | `#4FBBD9` | Primary actions, active state, brand |
| Primary hover/active | `--tp-primary-hover` | `#08425A` | `#8AD5EA` | Hover and pressed |
| Primary soft | `--tp-primary-soft` | `#D9EAF0` | `#0F3A4A` | Selected rows, active nav item, tinted fills |
| On primary | `--tp-on-primary` | `#FFFFFF` | `#03202B` | Text and icons on primary |
| Link | `--tp-link` | `#0A4C68` | `#74CCE5` | Inline links |
| Secondary (ridge green) | `--tp-secondary` | `#406B1F` | `#A6CC6E` | Secondary highlights, supporting charts, tags |
| Secondary soft | `--tp-secondary-soft` | `#E4EFD9` | `#25361A` | Secondary tinted fills |
| On secondary | `--tp-on-secondary` | `#FFFFFF` | `#14200A` | Text on secondary |
| Accent (sunset orange) | `--tp-accent` | `#FF8A1F` | `#FF9A3D` | Decorative emphasis only: route lines, logo, illustration; never state |
| On accent | `--tp-on-accent` | `#0F222B` | `#2B1400` | Text on accent fill |
| Accent text | `--tp-accent-text` | `#9A4A00` | `#FFAA5C` | Accent used as text or icon |
| Success | `--tp-success` | `#1B7A4B` | `#5BD79F` | Success text and icon |
| On success | `--tp-on-success` | `#FFFFFF` | `#06201B` | Text on success fill |
| Success soft | `--tp-success-soft` | `#DFF3E8` | `#123425` | Success background |
| Warning | `--tp-warning` | `#84530A` | `#F4B740` | Warning text and icon, warning button fill |
| On warning | `--tp-on-warning` | `#FFFFFF` | `#06192B` | Text on warning fill |
| Warning soft | `--tp-warning-soft` | `#FDF0D5` | `#38300F` | Warning background |
| Danger | `--tp-danger` | `#B42318` | `#FF8F80` | Danger text and icon, destructive fill |
| Danger soft | `--tp-danger-soft` | `#FBE4E1` | `#3C1D1B` | Danger background |
| On danger | `--tp-on-danger` | `#FFFFFF` | `#2A0B08` | Text on danger fill |
| Info | `--tp-info` | `#1D6A9A` | `#7CC8F2` | Info text and icon |
| Info soft | `--tp-info-soft` | `#DDEEF8` | `#12303F` | Info background |
| Focus ring | `--tp-focus` | `#0B57D0` | `#8AB4FF` | Focus indicator (2px with 2px offset); blue, so the chrome contains no pink or purple |

Status colors (success, warning, danger, info and their soft and on-* companions) keep their 041 values so existing meaning does not change.

### Derived tokens (computed or retinted; not independently chosen)

| Token | Definition |
|---|---|
| `--tp-hover` | `color-mix(in srgb, var(--tp-primary) 8%, var(--tp-surface-raised))` Day; 10% Night (unchanged formula) |
| `--tp-scrim` | Day `#07141A99`; Night `#000000B8` |
| `--tp-shadow-1` | Day `0 1px 2px #0F222B14, 0 2px 8px #0F222B0F`; Night `0 1px 2px #00000066` |
| `--tp-shadow-overlay` | Day `0 12px 32px #0F222B2E`; Night `0 12px 32px #000000A6` |
| `--tp-shadow-color` | Day `#0F222B26`; Night `#000000A6` |
| `--tp-timeline-band*` | Unchanged formulas; they derive from `--tp-primary` and follow it |
| `--tp-hero-*` | Removed in feature 048 (the photo hero was retired, along with `--tp-on-image*` and `--tp-shadow-hero`) |
| `--tp-map-tile-filter` | Day `sepia(.15) saturate(.9)`; Night unchanged |

The sunset-orange accent MUST NOT be used for any state (error, warning, selected, unread). Danger remains the only red. The accent is never placed beside a warning as the same kind of signal, and warnings always carry an icon and text.

### RGB companions (parity enforced by test)

Bootstrap composes `rgba(var(--bs-*-rgb), a)`, so these under `[data-bs-theme]` MUST equal the hex roles above.

| Companion | Day | Night |
|---|---|---|
| `--tp-primary-rgb` | 13, 86, 115 | 79, 187, 217 |
| `--tp-primary-hover-rgb` | 8, 66, 90 | 138, 213, 234 |
| `--tp-link-rgb` | 10, 76, 104 | 116, 204, 229 |
| `--tp-secondary-rgb` | 64, 107, 31 | 166, 204, 110 |
| `--tp-success-rgb` | 27, 122, 75 | 91, 215, 159 |
| `--tp-warning-rgb` | 132, 83, 10 | 244, 183, 64 |
| `--tp-accent-rgb` | 255, 138, 31 | 255, 154, 61 |
| `--tp-danger-rgb` | 180, 35, 24 | 255, 143, 128 |
| `--tp-info-rgb` | 29, 106, 154 | 124, 200, 242 |
| `--tp-text-rgb` | 15, 34, 43 | 233, 244, 245 |
| `--tp-page-rgb` | 244, 246, 244 | 7, 20, 26 |

## 2. Contrast evidence

Computed with the formula in section 5.

### Deep Pacific Day

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page / raised / surface / overlay | 15.06 / 16.36 / 13.69 / 16.36 | 4.5 | Pass |
| muted on page / raised / surface | 6.99 / 7.59 / 6.35 | 4.5 | Pass |
| subtle on raised / surface | 6.03 / 5.05 | 4.5 | Pass |
| link on raised / page / surface | 9.35 / 8.61 / 7.83 | 4.5 | Pass |
| on-primary on primary / primary-hover | 8.09 / 10.84 | 4.5 | Pass |
| link on primary-soft | 7.56 | 4.5 | Pass |
| text on primary-soft | 13.22 | 4.5 | Pass |
| muted on primary-soft | 6.14 | 4.5 | Pass |
| secondary on raised / secondary-soft | 6.29 / 5.28 | 4.5 | Pass |
| on-secondary on secondary | 6.29 | 4.5 | Pass |
| accent-text on raised / surface | 6.26 / 5.24 | 4.5 | Pass |
| on-accent on accent | 6.94 | 4.5 | Pass |
| success on raised / success-soft | 5.34 / 4.61 | 4.5 | Pass |
| on-success on success | 5.34 | 4.5 | Pass |
| warning on raised / warning-soft | 6.52 / 5.77 | 4.5 | Pass |
| on-warning on warning | 6.52 | 4.5 | Pass |
| danger on raised / danger-soft | 6.57 / 5.41 | 4.5 | Pass |
| on-danger on danger | 6.57 | 4.5 | Pass |
| info on raised / info-soft | 5.87 / 4.93 | 4.5 | Pass |
| border-strong on raised / page | 4.04 / 3.72 | 3.0 | Pass |
| border-strong on surface | 3.38 | 3.0 | Pass |
| primary on raised / page / primary-soft (UI) | 8.09 / 7.45 / 6.54 | 3.0 | Pass |
| focus on raised / page | 6.39 / 5.88 | 3.0 | Pass |
| focus on surface | 5.35 | 3.0 | Pass |

### Deep Pacific Night

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page / raised / surface / overlay | 16.66 / 14.25 / 15.53 / 11.97 | 4.5 | Pass |
| muted on page / raised / surface | 9.92 / 8.49 / 9.25 | 4.5 | Pass |
| subtle on raised / surface | 6.45 / 7.03 | 4.5 | Pass |
| link on raised / page / surface | 8.76 / 10.24 / 9.55 | 4.5 | Pass |
| on-primary on primary / primary-hover | 7.58 / 10.27 | 4.5 | Pass |
| link on primary-soft | 6.68 | 4.5 | Pass |
| text on primary-soft | 10.86 | 4.5 | Pass |
| muted on primary-soft | 6.47 | 4.5 | Pass |
| secondary on raised / secondary-soft | 8.74 / 7.08 | 4.5 | Pass |
| on-secondary on secondary | 9.26 | 4.5 | Pass |
| accent-text on raised / surface | 8.49 / 9.25 | 4.5 | Pass |
| on-accent on accent | 8.27 | 4.5 | Pass |
| success on raised / success-soft | 8.88 / 7.56 | 4.5 | Pass |
| on-success on success | 9.48 | 4.5 | Pass |
| warning on raised / warning-soft | 8.90 / 7.32 | 4.5 | Pass |
| on-warning on warning | 9.90 | 4.5 | Pass |
| danger on raised / danger-soft | 7.23 / 6.86 | 4.5 | Pass |
| on-danger on danger | 8.26 | 4.5 | Pass |
| info on raised / info-soft | 8.68 / 7.50 | 4.5 | Pass |
| border-strong on raised / page | 3.49 / 4.08 | 3.0 | Pass |
| border-strong on surface | 3.80 | 3.0 | Pass |
| primary on raised / page / primary-soft (UI) | 7.19 / 8.40 / 5.48 | 3.0 | Pass |
| focus on raised / page | 7.65 / 8.94 | 3.0 | Pass |
| focus on surface | 8.34 | 3.0 | Pass |

**Known limit**: Day success text on the sunken surface is 4.47:1. Success text and icons therefore sit on raised or success-soft backgrounds only; this is documented in `design-system.md` and is not a tested pair.

**Tightest margins** (the first to fail if a value is nudged): Day border-strong on the sunken surface (3.38 vs 3.0); Night border-strong on raised (3.49 vs 3.0); Day success on success-soft (4.61 vs 4.5).

**Focus ring against a primary button** is intentionally not a documented pair: the ring is drawn with a 2px offset, so it is always measured against the surrounding surface.

**Decorative borders** (`--tp-border`) are not required to meet 3:1 because they do not identify a control; every control boundary uses `--tp-border-strong`.

**Accent** is decorative and carries no contrast requirement as a fill (Day accent on page is 2.17:1, on raised 2.36:1). Anything that must be perceived against it is paired with a contrasting outline or text (`--tp-on-accent`, `--tp-accent-text`). The destination dot in the logo sits on the primary disc inside an on-primary ring so it stays visible in both themes (Night orange on light-blue primary is 1.05:1 without the ring).

## 3. Status versus brand distinction

The blue primary is well separated from success green, but close in hue to info blue. Info keeps its value and relies on the icon and text that every info message carries.

| Check | Day | Night | Threshold |
|---|---|---|---|
| CIE76 color difference, success vs primary | 51.0 | 49.5 | At least 8 in each theme |
| CIE76 color difference, info vs primary | 14.0 | 11.9 | At least 8 in each theme |
| CIE76 color difference, success vs secondary | 21.0 | 31.8 | At least 8 in each theme |

## 4. Item color tokens (16 stored names)

The stored color names and swatches do not change and the picker is out of scope. Each has a swatch token (`--tp-item-<name>`, the same value in both themes) and a tinted chip fill derived per theme: `color-mix(in srgb, var(--tp-item-<name>) 18%, var(--tp-surface-raised))` in Day and 22% in Night. Chip text is `--tp-text`. The swatch is decorative; the item type icon and title carry meaning, so color is never the sole cue. The purple, pink, indigo, and magenta swatches are data colors, not interface chrome, and are exempt from the no-pink-or-purple rule.

| Name | Swatch | Day chip fill | Day text ratio | Night chip fill | Night text ratio |
|---|---|---|---|---|---|
| slate | `#64748B` | `#E3E6EA` | 13.06 | `#223642` | 11.18 |
| teal | `#0D9488` | `#D3ECEA` | 13.21 | `#0F3D42` | 10.60 |
| blue | `#2563EB` | `#D8E3FB` | 12.69 | `#153258` | 11.49 |
| green | `#2F7D57` | `#DAE8E1` | 12.94 | `#173837` | 11.30 |
| gold | `#E7B85D` | `#FBF2E2` | 14.72 | `#3F4538` | 8.83 |
| orange | `#C96F34` | `#F5E5DA` | 13.32 | `#39352F` | 10.86 |
| red | `#B42318` | `#F2D7D5` | 12.04 | `#342429` | 13.09 |
| purple | `#7C3AED` | `#E7DCFC` | 12.49 | `#282958` | 12.09 |
| pink | `#EC4899` | `#FCDEED` | 13.09 | `#402C46` | 11.23 |
| indigo | `#4F46E5` | `#DFDEFA` | 12.43 | `#1E2B56` | 12.20 |
| cyan | `#06B6D4` | `#D2F2F7` | 13.85 | `#0E4453` | 9.50 |
| lime | `#84CC16` | `#E9F6D5` | 14.49 | `#2A4929` | 8.99 |
| amber | `#F59E0B` | `#FDEED3` | 14.29 | `#423F26` | 9.50 |
| brown | `#92400E` | `#EBDDD4` | 12.33 | `#2D2A27` | 12.72 |
| magenta | `#C026D3` | `#F4D8F7` | 12.47 | `#372452` | 12.18 |
| navy | `#1E3A8A` | `#D7DCEA` | 11.93 | `#132942` | 13.15 |

Day text is `#0F222B`; Night text is `#E9F4F5`.

## 5. Brand asset values

A standalone SVG cannot read page tokens, so the favicon carries hex values that MUST each equal a role token above. The inline sidebar mark uses `currentColor` and tokens only and needs no values here. The mark shape (route and pin) is unchanged from 041; only the colors move. The ridge-line SVG is a CSS mask and carries no color.

| Element | Light (`prefers-color-scheme: light`) | Dark |
|---|---|---|
| Disc fill | `#0D5673` (`--tp-primary` Day) | `#4FBBD9` (`--tp-primary` Night) |
| Pin and route strokes | `#FFFFFF` (`--tp-on-primary` Day) | `#03202B` (`--tp-on-primary` Night) |
| Destination dot | `#FF8A1F` (`--tp-accent` Day) | `#FF9A3D` (`--tp-accent` Night) |

The apple-touch-icon points to the same file and shows the light values.

## 6. Verification recipe

The reference computation is the WCAG 2.2 formula `(L1 + 0.05) / (L2 + 0.05)` with sRGB linearization, implemented by `Wcag.Ratio` in the Web test project. Every pair above is encoded as data in `PaletteContrastTests`; the values in this file were computed with the same formula before the spec was written. Color difference in section 3 is CIE76 on D65 CIELAB, recomputed by the maintainer with any standard calculator when a primary or success value changes.

Hue band check: every `--tp-*` color role outside `--tp-item-*`, in both themes, MUST fall outside HSL hue 255-345 degrees when its saturation is 10% or more. The 16 item swatches and their chips are exempt.
