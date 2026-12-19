# Contract: Color Palettes (Atlas Day / Atlas Night)

> **Superseded by [`041-brand-identity-palette/contracts/color-palettes.md`](../../041-brand-identity-palette/contracts/color-palettes.md) (Coastline Day / Coastline Night).** Kept as the record of the original Atlas palette; tests and `tokens.css` follow the 041 contract.

**Feature**: `035-design-tokens-theme-engine` | **Canonical source of truth for color decisions.** `src/TripPlanner.Web/wwwroot/css/tokens.css` MUST mirror this file; a test (T031/T032) fails when they disagree.

Ratios are WCAG 2.2 relative-luminance contrast computed from the hex values below. Thresholds: 4.5:1 text, 3:1 non-text UI and focus. Re-tune by editing a value here and in `tokens.css`, then re-run the contrast test.

## 1. Role tokens

All tokens use the `--tp-` prefix. Existing names are kept where they exist (`brand` is retained as a deprecated alias of `primary` until 039).

| Role | Token | Atlas Day (light) | Atlas Night (dark) | Use |
|---|---|---|---|---|
| Background | `--tp-page` | `#F5F8F9` | `#0B1117` | Page background |
| Surface (sunken) | `--tp-surface` | `#EBF0F2` | `#101921` | Sidebar, table headers, input wells, striping |
| Surface (raised) | `--tp-surface-raised` | `#FFFFFF` | `#16212B` | Cards, topbar |
| Surface (overlay) | `--tp-surface-overlay` | `#FFFFFF` | `#1D2B37` | Modals, dropdowns, popovers |
| Text | `--tp-text` | `#14212A` | `#E9F1F3` | Body and headings |
| Text muted | `--tp-muted` | `#475A66` | `#A9BBC4` | Secondary text, captions |
| Text subtle | `--tp-subtle` | `#586B76` | `#8FA3AD` | Placeholders, hints |
| Border | `--tp-border` | `#D3DDE2` | `#283945` | Decorative dividers and card edges |
| Border strong | `--tp-border-strong` | `#71868F` | `#6F8795` | Form-control and meaningful boundaries |
| Primary | `--tp-primary` | `#0E6E80` | `#3FCFAE` | Primary actions, active state, brand |
| Primary hover/active | `--tp-primary-hover` | `#0A5766` | `#6CE0C5` | Hover and pressed |
| Primary soft | `--tp-primary-soft` | `#DDF0F4` | `#12302B` | Selected rows, active nav item, tinted fills |
| On primary | `--tp-on-primary` | `#FFFFFF` | `#06201B` | Text/icons on primary |
| Link | `--tp-link` | `#0B5C6C` | `#6CE0C5` | Inline links |
| Secondary | `--tp-secondary` | `#4651C4` | `#A0A8FF` | Secondary accents, info-adjacent highlights |
| Secondary soft | `--tp-secondary-soft` | `#E7E9FA` | `#222850` | Secondary tinted fills |
| On secondary | `--tp-on-secondary` | `#FFFFFF` | `#0B1117` | Text on secondary |
| Accent | `--tp-accent` | `#F2A900` | `#F4B740` | Highlights, sparing emphasis (fill) |
| On accent | `--tp-on-accent` | `#14212A` | `#06201B` | Text on accent fill |
| Accent text | `--tp-accent-text` | `#8A5600` | `#F4B740` | Accent used as text/icon |
| Success | `--tp-success` | `#1B7A4B` | `#5BD79F` | Success text/icon |
| On success | `--tp-on-success` | `#FFFFFF` | `#06201B` | Text on success fill |
| Success soft | `--tp-success-soft` | `#DFF3E8` | `#123425` | Success background |
| Warning | `--tp-warning` | `#84530A` | `#F4B740` | Warning text/icon |
| Warning soft | `--tp-warning-soft` | `#FDF0D5` | `#38300F` | Warning background |
| Danger | `--tp-danger` | `#B42318` | `#FF8F80` | Danger text/icon, destructive fill |
| Danger soft | `--tp-danger-soft` | `#FBE4E1` | `#3C1D1B` | Danger background |
| On danger | `--tp-on-danger` | `#FFFFFF` | `#2A0B08` | Text on danger fill |
| Info | `--tp-info` | `#1D6A9A` | `#7CC8F2` | Info text/icon |
| Info soft | `--tp-info-soft` | `#DDEEF8` | `#12303F` | Info background |
| Focus ring | `--tp-focus` | `#2457D6` | `#8CB4FF` | Focus indicator (2px with 2px offset) |

### Derived tokens (computed from the roles; not independently chosen)

| Token | Definition |
|---|---|
| `--tp-hover` | `color-mix(in srgb, var(--tp-primary) 8%, var(--tp-surface-raised))` Day; 10% Night |
| `--tp-scrim` | Day `#0B111799`; Night `#000000B8` (modal backdrop) |
| `--tp-shadow-1` | Day `0 1px 2px #14212A14, 0 2px 8px #14212A0F`; Night `0 1px 2px #00000066` (one elevation level) |
| `--tp-shadow-overlay` | Day `0 12px 32px #14212A2E`; Night `0 12px 32px #000000A6` |
| `--tp-disabled-text` | `color-mix(in srgb, var(--tp-text) 45%, var(--tp-surface-raised))` (disabled controls are exempt from contrast, shown with a non-color cue) |

## 2. Contrast evidence

### Atlas Day

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page `#14212A`/`#F5F8F9` | 15.36 | 4.5 | Pass |
| text on raised `#14212A`/`#FFFFFF` | 16.40 | 4.5 | Pass |
| text on surface `#14212A`/`#EBF0F2` | 14.27 | 4.5 | Pass |
| text on overlay | 16.40 | 4.5 | Pass |
| muted on page / raised / surface | 6.73 / 7.19 / 6.25 | 4.5 | Pass |
| subtle on raised / surface | 5.56 / 4.84 | 4.5 | Pass |
| link on raised / page / surface | 7.60 / 7.13 / 6.62 | 4.5 | Pass |
| on-primary on primary | 5.90 | 4.5 | Pass |
| on-primary on primary-hover | 8.18 | 4.5 | Pass |
| link on primary-soft | 6.46 | 4.5 | Pass |
| text on primary-soft | 13.93 | 4.5 | Pass |
| muted on primary-soft | 6.11 | 4.5 | Pass |
| secondary on raised / secondary-soft | 6.49 / 5.39 | 4.5 | Pass |
| on-secondary on secondary | 6.49 | 4.5 | Pass |
| accent-text on raised | 6.16 | 4.5 | Pass |
| on-accent on accent | 8.16 | 4.5 | Pass |
| success on raised / success-soft | 5.34 / 4.61 | 4.5 | Pass |
| warning on raised / warning-soft | 6.52 / 5.77 | 4.5 | Pass |
| danger on raised / danger-soft | 6.57 / 5.41 | 4.5 | Pass |
| on-danger on danger | 6.57 | 4.5 | Pass |
| on-success on success | 5.34 | 4.5 | Pass |
| info on raised / info-soft | 5.87 / 4.93 | 4.5 | Pass |
| border-strong on raised / page | 3.81 / 3.57 | 3.0 | Pass |
| primary on raised / page (UI) | 5.90 / 5.53 | 3.0 | Pass |
| primary on primary-soft (active-nav edge) | 5.01 | 3.0 | Pass |
| focus on page / raised | 5.77 / 6.16 | 3.0 | Pass |

### Atlas Night

| Pair | Ratio | Min | Result |
|---|---|---|---|
| text on page / raised / surface / overlay | 16.57 / 14.26 / 15.50 / 12.62 | 4.5 | Pass |
| muted on page / raised / surface | 9.57 / 8.23 / 8.95 | 4.5 | Pass |
| subtle on raised / surface | 6.23 / 6.77 | 4.5 | Pass |
| link on raised / page / surface | 10.19 / 11.84 / 11.08 | 4.5 | Pass |
| on-primary on primary / primary-hover | 8.74 / 10.65 | 4.5 | Pass |
| link on primary-soft | 8.84 | 4.5 | Pass |
| text on primary-soft | 12.36 | 4.5 | Pass |
| muted on primary-soft | 7.14 | 4.5 | Pass |
| secondary on raised / secondary-soft | 7.42 / 6.41 | 4.5 | Pass |
| on-secondary on secondary | 8.62 | 4.5 | Pass |
| accent-text on raised | 9.09 | 4.5 | Pass |
| on-accent on accent | 9.51 | 4.5 | Pass |
| success on raised / success-soft | 9.07 / 7.56 | 4.5 | Pass |
| warning on raised / warning-soft | 9.09 / 7.32 | 4.5 | Pass |
| danger on raised / danger-soft | 7.38 / 6.86 | 4.5 | Pass |
| on-danger on danger | 8.26 | 4.5 | Pass |
| on-success on success | 9.48 | 4.5 | Pass |
| info on raised / info-soft | 8.86 / 7.50 | 4.5 | Pass |
| border-strong on raised / page | 4.33 / 5.04 | 3.0 | Pass |
| primary on raised / page (UI) | 8.35 / 9.71 | 3.0 | Pass |
| primary on primary-soft (active-nav edge) | 7.25 | 3.0 | Pass |
| focus on page / raised | 9.11 / 7.84 | 3.0 | Pass |

**Focus ring against a primary button** is intentionally not a documented pair: the ring is drawn with a 2px offset, so it is always measured against the surrounding surface.

**Decorative borders** (`--tp-border`, about 1.4:1 on raised in Day) are not required to meet 3:1 because they do not identify a control; every control boundary uses `--tp-border-strong`.

## 3. Item color tokens (16 stored names)

The stored color names do not change. Each has a swatch token (`--tp-item-<name>`, the same value in both themes) used for the 4px edge and the picker swatch, and a tinted chip fill derived per theme: `color-mix(in srgb, var(--tp-item-<name>) 18%, var(--tp-surface-raised))` in Day and 22% in Night. Chip text is `--tp-text`. The swatch is decorative; the item type icon and title carry meaning, so color is never the sole cue.

| Name | Swatch | Day chip fill | Day text ratio | Night chip fill | Night text ratio |
|---|---|---|---|---|---|
| slate | `#64748B` | `#E3E6EA` | 12.96 | `#273441` | 11.06 |
| teal | `#0D9488` | `#D3ECEA` | 13.10 | `#143B40` | 10.58 |
| blue | `#2563EB` | `#D8E3FB` | 12.60 | `#193056` | 11.45 |
| green | `#2F7D57` | `#DAE8E1` | 12.84 | `#1C3635` | 11.23 |
| gold | `#E7B85D` | `#FBF2E2` | 14.61 | `#444337` | 8.70 |
| orange | `#C96F34` | `#F5E5DA` | 13.22 | `#3D332E` | 10.69 |
| red | `#B42318` | `#F2D7D5` | 11.94 | `#392228` | 12.76 |
| purple | `#7C3AED` | `#E7DCFC` | 12.39 | `#2C2756` | 11.94 |
| pink | `#EC4899` | `#FCDEED` | 12.99 | `#452A44` | 10.97 |
| indigo | `#4F46E5` | `#DFDEFA` | 12.34 | `#232A55` | 11.93 |
| cyan | `#06B6D4` | `#D2F2F7` | 13.74 | `#124351` | 9.39 |
| lime | `#84CC16` | `#E9F6D5` | 14.38 | `#2E4727` | 8.94 |
| amber | `#F59E0B` | `#FDEED3` | 14.18 | `#473D25` | 9.32 |
| brown | `#92400E` | `#EBDDD4` | 12.23 | `#312925` | 12.41 |
| magenta | `#C026D3` | `#F4D8F7` | 12.37 | `#3B2351` | 11.84 |
| navy | `#1E3A8A` | `#D7DCEA` | 11.83 | `#182741` | 13.02 |

Day text is `#14212A`; Night text is `#E9F1F3`. Previously 7 of 16 swatches failed with white text (gold 1.84, lime 1.98, amber 2.15, cyan 2.43, orange 3.62, pink 3.53, teal 3.74); every chip now passes at 8.7:1 or better.

## 4. Verification recipe

The reference computation is the WCAG 2.2 formula `(L1 + 0.05) / (L2 + 0.05)` with sRGB linearization. Task T031 encodes every pair above as data and fails when a token drifts. Existing audit scripts used while authoring: `contrast-audit.ps1`, `contrast-palette.ps1`, `contrast-extra.ps1` (in the author's temp folder; not part of the repository).
