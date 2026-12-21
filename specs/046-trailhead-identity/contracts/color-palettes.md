# Contract: Color Palettes (Trailhead Day / Trailhead Night)

**Feature**: `046-trailhead-identity` | **Canonical source of truth for color decisions.** It supersedes `specs/041-brand-identity-palette/contracts/color-palettes.md` (Coastline Day / Coastline Night) and, through it, `specs/035-design-tokens-theme-engine/contracts/color-palettes.md` (Atlas). `src/TripPlanner.Web/wwwroot/css/tokens.css` MUST mirror this file; `PaletteDocumentSyncTests` and `PaletteContrastTests` fail when they disagree.

Ratios are WCAG 2.2 relative-luminance contrast computed from the hex values below. Thresholds: 4.5:1 text, 3:1 non-text UI and focus. Re-tune by editing a value here and in `tokens.css`, then re-run the Theme tests.

**Starting points, not fixed values.** The brand direction is a pine-green primary, lake-blue secondary, marigold accent, warm stone neutrals (Day) and deep forest neutrals (Night). The exact hex values below are the starting point for that direction. The contrast tests, the RGB-companion parity test, and the other Theme tests are the authority: a value that fails MAY be nudged (lightness first, then saturation) until the tests pass, as long as it stays in its hue family, and this file is updated in the same change. Hue families: primary and link 150-160 degrees (green), secondary and info 195-205 degrees (blue), accent 38-42 degrees (amber), neutrals 40-50 degrees (Day, warm) and 140-155 degrees (Night, forest green-gray).

## 1. Role tokens

All tokens use the `--tp-` prefix. Token names are unchanged from 041; only values change, so no component CSS needs to be edited to adopt the palette.

| Role | Token | Trailhead Day (light) | Trailhead Night (dark) | Use |
|---|---|---|---|---|
| Background | `--tp-page` | `#F6F2E8` | `#0F1A15` | Page background (warm stone / deep forest) |
| Surface (sunken) | `--tp-surface` | `#ECE6D6` | `#142019` | Sidebar, table headers, input wells, striping |
| Surface (raised) | `--tp-surface-raised` | `#FFFFFF` | `#17241D` | Cards |
| Surface (overlay) | `--tp-surface-overlay` | `#FFFFFF` | `#1E2E25` | Modals, panels, dropdowns, popovers |
| Text | `--tp-text` | `#1B2A22` | `#EAF0E6` | Body and headings |
| Text muted | `--tp-muted` | `#4A5A4F` | `#A5B7AA` | Secondary text, captions |
| Text subtle | `--tp-subtle` | `#5A6A5F` | `#8DA396` | Placeholders, hints |
| Border | `--tp-border` | `#DDD6C4` | `#2A3B31` | Decorative dividers and card edges |
| Border strong | `--tp-border-strong` | `#7A8274` | `#5F7567` | Form-control and meaningful boundaries |
| Primary (pine green) | `--tp-primary` | `#1F6B4F` | `#6CCB9C` | Primary actions, active state, brand |
| Primary hover/active | `--tp-primary-hover` | `#165240` | `#9BE0BD` | Hover and pressed |
| Primary soft | `--tp-primary-soft` | `#DCEBE1` | `#17372A` | Selected rows, active nav item, tinted fills |
| On primary | `--tp-on-primary` | `#FFFFFF` | `#08231A` | Text and icons on primary |
| Link | `--tp-link` | `#1A5A42` | `#8EDDB6` | Inline links |
| Secondary (lake blue) | `--tp-secondary` | `#1F6F8B` | `#7CC4DC` | Secondary highlights, supporting charts, tags |
| Secondary soft | `--tp-secondary-soft` | `#DDEBF1` | `#16323E` | Secondary tinted fills |
| On secondary | `--tp-on-secondary` | `#FFFFFF` | `#08231A` | Text on secondary (derived; not in the brand brief) |
| Accent (marigold) | `--tp-accent` | `#E3A21A` | `#F2B544` | Decorative emphasis only: route lines, logo, illustration; never state |
| On accent | `--tp-on-accent` | `#1B2A22` | `#08231A` | Text on accent fill |
| Accent text | `--tp-accent-text` | `#8A5A00` | `#F2B544` | Accent used as text or icon |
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

Status colors (success, warning, danger, info and their soft and on-* companions) keep their 041 values so existing meaning does not change. Success is the one status color verified against the new brand (section 3). The only role without a value in the brand brief is `--tp-on-secondary`; its Day value is white and its Night value reuses the on-primary forest so labels on the lake-blue fill pass 4.5:1.

### Derived tokens (computed or retinted; not independently chosen)

| Token | Definition |
|---|---|
| `--tp-hover` | `color-mix(in srgb, var(--tp-primary) 8%, var(--tp-surface-raised))` Day; 10% Night (unchanged formula) |
| `--tp-scrim` | Day `#0F1A1599`; Night `#000000B8` (Day base moves from navy `#08141E` to forest; alpha unchanged) |
| `--tp-shadow-1` | Day `0 1px 2px #1B2A2214, 0 2px 8px #1B2A220F`; Night `0 1px 2px #00000066` |
| `--tp-shadow-overlay` | Day `0 12px 32px #1B2A222E`; Night `0 12px 32px #000000A6` |
| `--tp-shadow-color` | Day `#1B2A2226`; Night `#000000A6` |
| `--tp-timeline-band*` | Unchanged formulas; they derive from `--tp-primary` and follow it |
| `--tp-hero-*` | Photo-overlay scrims retinted from navy `#08141E` to deep forest `#0B1812`; alpha values unchanged; fixed in both themes. Removed in feature 048 (the photo hero was retired, along with `--tp-on-image*` and `--tp-shadow-hero`) |
| `--tp-map-tile-filter` | Day `sepia(.15) saturate(.9)` (was `none`); Night unchanged |

The marigold accent MUST NOT be used for any state (error, warning, selected, unread). Danger remains the only red. In Night, marigold and the warning amber are close in hue; the accent is therefore never placed beside a warning as the same kind of signal, and warnings always carry an icon and text.

### RGB companions (parity enforced by test)

Bootstrap composes `rgba(var(--bs-*-rgb), a)`, so these under `[data-bs-theme]` MUST equal the hex roles above.

| Companion | Day | Night |
|---|---|---|
| `--tp-primary-rgb` | 31, 107, 79 | 108, 203, 156 |
| `--tp-primary-hover-rgb` | 22, 82, 64 | 155, 224, 189 |
| `--tp-link-rgb` | 26, 90, 66 | 142, 221, 182 |
| `--tp-secondary-rgb` | 31, 111, 139 | 124, 196, 220 |
| `--tp-success-rgb` | 27, 122, 75 | 91, 215, 159 |
| `--tp-warning-rgb` | 132, 83, 10 | 244, 183, 64 |
| `--tp-accent-rgb` | 227, 162, 26 | 242, 181, 68 |
| `--tp-danger-rgb` | 180, 35, 24 | 255, 143, 128 |
| `--tp-info-rgb` | 29, 106, 154 | 124, 200, 242 |
| `--tp-text-rgb` | 27, 42, 34 | 234, 240, 230 |
| `--tp-page-rgb` | 246, 242, 232 | 15, 26, 21 |

## 2. Contrast evidence

Computed with the formula in section 5 from the starting-point values. "Added" marks pairs that Trailhead adds to `PaletteContrastTests` because the new neutrals make them relevant (input wells and sidebars sit on the sunken surface).

### Trailhead Day

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page / raised / surface / overlay | 13.41 / 14.99 / 12.03 / 14.99 | 4.5 | Pass |
| muted on page / raised / surface | 6.55 / 7.33 / 5.88 | 4.5 | Pass |
| subtle on raised / surface | 5.74 / 4.60 | 4.5 | Pass |
| link on raised / page / surface | 8.12 / 7.27 / 6.52 | 4.5 | Pass |
| on-primary on primary / primary-hover | 6.41 / 9.07 | 4.5 | Pass |
| link on primary-soft | 6.58 | 4.5 | Pass |
| text on primary-soft | 12.14 | 4.5 | Pass |
| muted on primary-soft | 5.94 | 4.5 | Pass |
| secondary on raised / secondary-soft | 5.67 / 4.65 | 4.5 | Pass |
| on-secondary on secondary | 5.67 | 4.5 | Pass |
| accent-text on raised / surface | 5.93 / 4.76 | 4.5 | Pass |
| on-accent on accent | 6.75 | 4.5 | Pass |
| success on raised / success-soft | 5.34 / 4.61 | 4.5 | Pass |
| on-success on success | 5.34 | 4.5 | Pass |
| warning on raised / warning-soft | 6.52 / 5.77 | 4.5 | Pass |
| on-warning on warning | 6.52 | 4.5 | Pass |
| danger on raised / danger-soft | 6.57 / 5.41 | 4.5 | Pass |
| on-danger on danger | 6.57 | 4.5 | Pass |
| info on raised / info-soft | 5.87 / 4.93 | 4.5 | Pass |
| border-strong on raised / page | 3.98 / 3.56 | 3.0 | Pass |
| border-strong on surface (added) | 3.20 | 3.0 | Pass |
| primary on raised / page / primary-soft (UI) | 6.41 / 5.74 / 5.20 | 3.0 | Pass |
| focus on raised / page | 6.39 / 5.71 | 3.0 | Pass |
| focus on surface (added) | 5.13 | 3.0 | Pass |

### Trailhead Night

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page / raised / surface / overlay | 15.36 / 13.86 / 14.48 / 12.29 | 4.5 | Pass |
| muted on page / raised / surface | 8.44 / 7.62 / 7.96 | 4.5 | Pass |
| subtle on raised / surface | 5.98 / 6.25 | 4.5 | Pass |
| link on raised / page / surface | 10.08 / 11.17 / 10.53 | 4.5 | Pass |
| on-primary on primary / primary-hover | 8.42 / 10.90 | 4.5 | Pass |
| link on primary-soft | 8.15 | 4.5 | Pass |
| text on primary-soft | 11.20 | 4.5 | Pass |
| muted on primary-soft | 6.16 | 4.5 | Pass |
| secondary on raised / secondary-soft | 8.26 / 6.91 | 4.5 | Pass |
| on-secondary on secondary | 8.52 | 4.5 | Pass |
| accent-text on raised / surface | 8.78 / 9.17 | 4.5 | Pass |
| on-accent on accent | 9.06 | 4.5 | Pass |
| success on raised / success-soft | 8.93 / 7.56 | 4.5 | Pass |
| on-success on success | 9.48 | 4.5 | Pass |
| warning on raised / warning-soft | 8.95 / 7.32 | 4.5 | Pass |
| on-warning on warning | 9.90 | 4.5 | Pass |
| danger on raised / danger-soft | 7.27 / 6.86 | 4.5 | Pass |
| on-danger on danger | 8.26 | 4.5 | Pass |
| info on raised / info-soft | 8.73 / 7.50 | 4.5 | Pass |
| border-strong on raised / page | 3.24 / 3.59 | 3.0 | Pass |
| border-strong on surface (added) | 3.38 | 3.0 | Pass |
| primary on raised / page / primary-soft (UI) | 8.16 / 9.04 / 6.60 | 3.0 | Pass |
| focus on raised / page | 7.69 / 8.53 | 3.0 | Pass |
| focus on surface (added) | 8.04 | 3.0 | Pass |

**Known limit**: Day success text on the sunken surface is 4.29:1 (was 4.49:1 in Coastline). Success text and icons therefore sit on raised or success-soft backgrounds only; this is documented in `design-system.md` and is not a tested pair.

**Tightest margins** (the first to fail if a value is nudged): Day border-strong on the sunken surface (3.20 vs 3.0); Night border-strong on raised (3.24 vs 3.0); Day subtle on surface (4.60 vs 4.5); Day success on success-soft (4.61 vs 4.5); Day secondary on secondary-soft (4.65 vs 4.5).

**Focus ring against a primary button** is intentionally not a documented pair: the ring is drawn with a 2px offset, so it is always measured against the surrounding surface.

**Decorative borders** (`--tp-border`) are not required to meet 3:1 because they do not identify a control; every control boundary uses `--tp-border-strong`.

**Marigold accent** is decorative and carries no contrast requirement as a fill (Day accent on page is 1.99:1, on raised 2.22:1). Anything that must be perceived against it is paired with a contrasting outline or text (`--tp-on-accent`, `--tp-accent-text`). The destination dot in the logo sits on the primary disc inside an on-primary ring so it stays visible in both themes (Night marigold on mint primary is 1.08:1 without the ring).

## 3. Success versus brand distinction

Success green (`#1B7A4B` Day, `#5BD79F` Night) and the pine-green primary are close in hue. The decision is to keep success unchanged and rely on the icon and text that every success message already carries, provided the separation check passes.

| Check | Day | Night | Threshold |
|---|---|---|---|
| CIE76 color difference, success vs primary | 13.2 | 9.4 | At least 8 in each theme |
| WCAG contrast, success vs primary (informational) | 1.20 | 1.09 | None (color is never the only signal) |

Both themes pass at the starting values, so success is unchanged. If a retuned primary or success value drops below the threshold, or a side-by-side manual review at 360px shows a success notice or badge that reads as a primary action without its icon and text, `--tp-success` and its companions MAY shift toward teal (hue 160-170 degrees) while keeping every success pair in section 2 passing, and this section is updated. The primary-versus-success ratio is recorded for transparency only; it is not a pass or fail gate.

## 4. Item color tokens (16 stored names)

The stored color names and swatches do not change and the picker is out of scope. Each has a swatch token (`--tp-item-<name>`, the same value in both themes) and a tinted chip fill derived per theme: `color-mix(in srgb, var(--tp-item-<name>) 18%, var(--tp-surface-raised))` in Day and 22% in Night. Chip text is `--tp-text`. The swatch is decorative; the item type icon and title carry meaning, so color is never the sole cue. The purple, pink, indigo, and magenta swatches are data colors, not interface chrome, and are exempt from the no-pink-or-purple rule. Day chip fills are unchanged from Coastline because the Day raised surface is unchanged; Night chip fills are recomputed for the Trailhead raised surface.

| Name | Swatch | Day chip fill | Day text ratio | Night chip fill | Night text ratio |
|---|---|---|---|---|---|
| slate | `#64748B` | `#E3E6EA` | 11.97 | `#283635` | 10.85 |
| teal | `#0D9488` | `#D3ECEA` | 12.10 | `#153D35` | 10.34 |
| blue | `#2563EB` | `#D8E3FB` | 11.64 | `#1A324A` | 11.32 |
| green | `#2F7D57` | `#DAE8E1` | 11.86 | `#1C382A` | 10.98 |
| gold | `#E7B85D` | `#FBF2E2` | 13.49 | `#45452B` | 8.46 |
| orange | `#C96F34` | `#F5E5DA` | 12.21 | `#3E3422` | 10.53 |
| red | `#B42318` | `#F2D7D5` | 11.03 | `#3A241C` | 12.49 |
| purple | `#7C3AED` | `#E7DCFC` | 11.45 | `#2D294B` | 11.83 |
| pink | `#EC4899` | `#FCDEED` | 12.00 | `#462C38` | 10.79 |
| indigo | `#4F46E5` | `#DFDEFA` | 11.40 | `#232B49` | 11.96 |
| cyan | `#06B6D4` | `#D2F2F7` | 12.70 | `#134445` | 9.33 |
| lime | `#84CC16` | `#E9F6D5` | 13.28 | `#2F491B` | 8.66 |
| amber | `#F59E0B` | `#FDEED3` | 13.10 | `#483F19` | 9.05 |
| brown | `#92400E` | `#EBDDD4` | 11.30 | `#322A1A` | 12.22 |
| magenta | `#C026D3` | `#F4D8F7` | 11.43 | `#3C2445` | 11.83 |
| navy | `#1E3A8A` | `#D7DCEA` | 10.93 | `#192935` | 12.84 |

Day text is `#1B2A22`; Night text is `#EAF0E6`.

## 5. Brand asset values

A standalone SVG cannot read page tokens, so the favicon carries hex values that MUST each equal a role token above. The inline sidebar mark uses `currentColor` and tokens only and needs no values here. The mark shape (route and pin) is unchanged from 041; only the colors move.

| Element | Light (`prefers-color-scheme: light`) | Dark |
|---|---|---|
| Disc fill | `#1F6B4F` (`--tp-primary` Day) | `#6CCB9C` (`--tp-primary` Night) |
| Pin and route strokes | `#FFFFFF` (`--tp-on-primary` Day) | `#08231A` (`--tp-on-primary` Night) |
| Destination dot | `#E3A21A` (`--tp-accent` Day) | `#F2B544` (`--tp-accent` Night) |

The apple-touch-icon points to the same file and shows the light values.

## 6. Verification recipe

The reference computation is the WCAG 2.2 formula `(L1 + 0.05) / (L2 + 0.05)` with sRGB linearization, implemented by `Wcag.Ratio` in the Web test project. Every pair above is encoded as data in `PaletteContrastTests`; the values in this file were computed with the same formula before the spec was written. Color difference in section 3 is CIE76 on D65 CIELAB, recomputed by the maintainer with any standard calculator when a primary or success value changes.

Hue band check: every `--tp-*` color role outside `--tp-item-*`, in both themes, MUST fall outside HSL hue 255-345 degrees when its saturation is 10% or more. The 16 item swatches and their chips are exempt.
