# Contract: Color Palettes (Coastline Day / Coastline Night)

> **Superseded by [`046-trailhead-identity/contracts/color-palettes.md`](../../046-trailhead-identity/contracts/color-palettes.md) (Trailhead Day / Trailhead Night).** Kept as the Coastline record; tests and `tokens.css` follow the 046 contract.

**Feature**: `041-brand-identity-palette` | **Canonical source of truth for color decisions.** It supersedes `specs/035-design-tokens-theme-engine/contracts/color-palettes.md` (Atlas Day / Atlas Night). `src/TripPlanner.Web/wwwroot/css/tokens.css` MUST mirror this file; `PaletteDocumentSyncTests` and `PaletteContrastTests` fail when they disagree.

Ratios are WCAG 2.2 relative-luminance contrast computed from the hex values below. Thresholds: 4.5:1 text, 3:1 non-text UI and focus. Re-tune by editing a value here and in `tokens.css`, then re-run the Theme tests. The reviewed comparison against the other options is in `docs/design/palette-options.md` (Option C).

## 1. Role tokens

All tokens use the `--tp-` prefix. Token names are unchanged from 035; only values change, so no component CSS needs to be edited to adopt the palette.

| Role | Token | Coastline Day (light) | Coastline Night (dark) | Use |
|---|---|---|---|---|
| Background | `--tp-page` | `#F8F6F1` | `#0B1520` | Page background (warm sand / deep navy) |
| Surface (sunken) | `--tp-surface` | `#EFEBE3` | `#0F1C2A` | Sidebar, table headers, input wells, striping |
| Surface (raised) | `--tp-surface-raised` | `#FFFFFF` | `#152638` | Cards |
| Surface (overlay) | `--tp-surface-overlay` | `#FFFFFF` | `#1C3148` | Modals, panels, dropdowns, popovers |
| Text | `--tp-text` | `#10202E` | `#EAF1F8` | Body and headings |
| Text muted | `--tp-muted` | `#46586A` | `#A8B9CB` | Secondary text, captions |
| Text subtle | `--tp-subtle` | `#566878` | `#8FA6BD` | Placeholders, hints |
| Border | `--tp-border` | `#DCD6C9` | `#26394F` | Decorative dividers and card edges |
| Border strong | `--tp-border-strong` | `#77808A` | `#6A829B` | Form-control and meaningful boundaries |
| Primary | `--tp-primary` | `#0B5CAD` | `#6AB0FF` | Primary actions, active state, brand |
| Primary hover/active | `--tp-primary-hover` | `#084A8C` | `#94C8FF` | Hover and pressed |
| Primary soft | `--tp-primary-soft` | `#DDEAF8` | `#14304F` | Selected rows, active nav item, tinted fills |
| On primary | `--tp-on-primary` | `#FFFFFF` | `#06192B` | Text and icons on primary |
| Link | `--tp-link` | `#0A4F96` | `#94C8FF` | Inline links |
| Secondary (sea green) | `--tp-secondary` | `#17726C` | `#5CD1C7` | Secondary highlights, supporting charts, tags |
| Secondary soft | `--tp-secondary-soft` | `#DDF0EE` | `#12363A` | Secondary tinted fills |
| On secondary | `--tp-on-secondary` | `#FFFFFF` | `#06192B` | Text on secondary |
| Accent (coral) | `--tp-accent` | `#E4572E` | `#FF8A66` | Decorative emphasis only: route lines, logo, illustration; never state |
| On accent | `--tp-on-accent` | `#08141E` | `#06192B` | Text on accent fill |
| Accent text | `--tp-accent-text` | `#A3361A` | `#FF8A66` | Accent used as text or icon |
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
| Focus ring | `--tp-focus` | `#5B2FC2` | `#C9A8FF` | Focus indicator (2px with 2px offset); violet so it is distinct from the blue primary and the coral accent |

Status colors (success, warning, danger, info and their soft, on-* companions) keep their 035 values so existing meaning does not change. The one addition is `--tp-on-warning`: Bootstrap's warning button used the amber accent in Atlas, and now that the accent is coral (never state), warning buttons and `--bs-warning` map to `--tp-warning` with this label color.

### Derived tokens (computed or retinted; not independently chosen)

| Token | Definition |
|---|---|
| `--tp-hover` | `color-mix(in srgb, var(--tp-primary) 8%, var(--tp-surface-raised))` Day; 10% Night (unchanged formula) |
| `--tp-scrim` | Day `#08141E99`; Night `#000000B8` |
| `--tp-shadow-1` | Day `0 1px 2px #10202E14, 0 2px 8px #10202E0F`; Night `0 1px 2px #00000066` |
| `--tp-shadow-overlay` | Day `0 12px 32px #10202E2E`; Night `0 12px 32px #000000A6` |
| `--tp-shadow-color` | Day `#10202E26`; Night `#000000A6` |
| `--tp-timeline-band*` | Unchanged formulas; they derive from `--tp-primary` and follow it |
| `--tp-hero-*` | Photo-overlay scrims retinted from `#06101A` to `#08141E`; alpha values unchanged; fixed in both themes |

The coral accent MUST NOT be used for any state (error, warning, selected, unread). Danger remains the only red; the two differ in hue and are never adjacent as the same kind of signal.

## 2. Contrast evidence

### Coastline Day

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page / raised / surface / overlay | 15.33 / 16.56 / 13.93 / 16.56 | 4.5 | Pass |
| muted on page / raised / surface | 6.79 / 7.33 / 6.17 | 4.5 | Pass |
| subtle on raised / surface | 5.76 / 4.84 | 4.5 | Pass |
| link on raised / page / surface | 8.17 / 7.56 / 6.87 | 4.5 | Pass |
| on-primary on primary / primary-hover | 6.67 / 8.87 | 4.5 | Pass |
| link on primary-soft | 6.69 | 4.5 | Pass |
| text on primary-soft | 13.56 | 4.5 | Pass |
| muted on primary-soft | 6.00 | 4.5 | Pass |
| secondary on raised / secondary-soft | 5.74 / 4.86 | 4.5 | Pass |
| on-secondary on secondary | 5.74 | 4.5 | Pass |
| accent-text on raised / surface | 6.77 / 5.70 | 4.5 | Pass |
| on-accent on accent | 5.05 | 4.5 | Pass |
| success on raised / success-soft | 5.34 / 4.61 | 4.5 | Pass |
| on-success on success | 5.34 | 4.5 | Pass |
| warning on raised / warning-soft | 6.52 / 5.77 | 4.5 | Pass |
| on-warning on warning | 6.52 | 4.5 | Pass |
| danger on raised / danger-soft | 6.57 / 5.41 | 4.5 | Pass |
| on-danger on danger | 6.57 | 4.5 | Pass |
| info on raised / info-soft | 5.87 / 4.93 | 4.5 | Pass |
| border-strong on raised / page | 4.01 / 3.71 | 3.0 | Pass |
| primary on raised / page / primary-soft (UI) | 6.67 / 6.18 / 5.46 | 3.0 | Pass |
| focus on raised / page | 7.98 / 7.39 | 3.0 | Pass |

### Coastline Night

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page / raised / surface / overlay | 16.14 / 13.49 / 15.11 / 11.65 | 4.5 | Pass |
| muted on page / raised / surface | 9.16 / 7.66 / 8.58 | 4.5 | Pass |
| subtle on raised / surface | 6.12 / 6.85 | 4.5 | Pass |
| link on raised / page / surface | 8.76 / 10.47 / 9.81 | 4.5 | Pass |
| on-primary on primary / primary-hover | 7.84 / 10.13 | 4.5 | Pass |
| link on primary-soft | 7.64 | 4.5 | Pass |
| text on primary-soft | 11.78 | 4.5 | Pass |
| muted on primary-soft | 6.69 | 4.5 | Pass |
| secondary on raised / secondary-soft | 8.34 / 7.06 | 4.5 | Pass |
| on-secondary on secondary | 9.65 | 4.5 | Pass |
| accent-text on raised / surface | 6.65 / 7.44 | 4.5 | Pass |
| on-accent on accent | 7.68 | 4.5 | Pass |
| success on raised / success-soft | 8.54 / 7.56 | 4.5 | Pass |
| on-success on success | 9.48 | 4.5 | Pass |
| warning on raised / warning-soft | 8.56 / 7.32 | 4.5 | Pass |
| on-warning on warning | 9.90 | 4.5 | Pass |
| danger on raised / danger-soft | 6.95 / 6.86 | 4.5 | Pass |
| on-danger on danger | 8.26 | 4.5 | Pass |
| info on raised / info-soft | 8.34 / 7.50 | 4.5 | Pass |
| border-strong on raised / page | 3.86 / 4.62 | 3.0 | Pass |
| primary on raised / page / primary-soft (UI) | 6.78 / 8.11 / 5.92 | 3.0 | Pass |
| focus on raised / page | 7.71 / 9.22 | 3.0 | Pass |

**Known limit**: Day success text on the sunken surface is 4.49:1, just under 4.5:1. Success text and icons therefore sit on raised or success-soft backgrounds only; this is documented in `design-system.md` and is not a tested pair.

**Focus ring against a primary button** is intentionally not a documented pair: the ring is drawn with a 2px offset, so it is always measured against the surrounding surface.

**Decorative borders** (`--tp-border`) are not required to meet 3:1 because they do not identify a control; every control boundary uses `--tp-border-strong`.

## 3. Item color tokens (16 stored names)

The stored color names and swatches do not change. Each has a swatch token (`--tp-item-<name>`, the same value in both themes) and a tinted chip fill derived per theme: `color-mix(in srgb, var(--tp-item-<name>) 18%, var(--tp-surface-raised))` in Day and 22% in Night. Chip text is `--tp-text`. The swatch is decorative; the item type icon and title carry meaning, so color is never the sole cue. Chip fills below are recomputed for the Coastline raised surfaces.

| Name | Swatch | Day chip fill | Day text ratio | Night chip fill | Night text ratio |
|---|---|---|---|---|---|
| slate | `#64748B` | `#E3E6EA` | 13.23 | `#26374A` | 10.67 |
| teal | `#0D9488` | `#D3ECEA` | 13.37 | `#133E4A` | 10.15 |
| blue | `#2563EB` | `#D8E3FB` | 12.85 | `#19335F` | 10.97 |
| green | `#2F7D57` | `#DAE8E1` | 13.10 | `#1B393F` | 10.82 |
| gold | `#E7B85D` | `#FBF2E2` | 14.91 | `#434640` | 8.42 |
| orange | `#C96F34` | `#F5E5DA` | 13.49 | `#3D3637` | 10.35 |
| red | `#B42318` | `#F2D7D5` | 12.19 | `#382531` | 12.48 |
| purple | `#7C3AED` | `#E7DCFC` | 12.65 | `#2C2A60` | 11.47 |
| pink | `#EC4899` | `#FCDEED` | 13.26 | `#442D4D` | 10.67 |
| indigo | `#4F46E5` | `#DFDEFA` | 12.59 | `#222D5E` | 11.49 |
| cyan | `#06B6D4` | `#D2F2F7` | 14.02 | `#12465A` | 9.00 |
| lime | `#84CC16` | `#E9F6D5` | 14.67 | `#2D4B31` | 8.53 |
| amber | `#F59E0B` | `#FDEED3` | 14.47 | `#46402E` | 9.07 |
| brown | `#92400E` | `#EBDDD4` | 12.48 | `#302C2F` | 12.07 |
| magenta | `#C026D3` | `#F4D8F7` | 12.63 | `#3B265A` | 11.44 |
| navy | `#1E3A8A` | `#D7DCEA` | 12.08 | `#172A4A` | 12.57 |

Day text is `#10202E`; Night text is `#EAF1F8`.

## 4. Verification recipe

The reference computation is the WCAG 2.2 formula `(L1 + 0.05) / (L2 + 0.05)` with sRGB linearization, implemented by `Wcag.Ratio` in the Web test project. Every pair above is encoded as data in `PaletteContrastTests`; the values in this file were computed with the same formula before the spec was written.
