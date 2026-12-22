# Palette options

Deep Pacific is the selected and shipped palette (2026-12-22), replacing the Trailhead colors; its values are in the [046 color contract](../../specs/046-trailhead-identity/contracts/color-palettes.md). It was chosen from [photo-palette-previews.html](photo-palette-previews.html). The Trailhead section and options A to C below are kept as review history: Option C was selected on 2026-12-18 and shipped as Coastline in feature 041, then superseded by Trailhead.

Each option defines the same roles in a Day (light) and Night (dark) theme, so any of them can replace the values in the token file without changing component CSS. Contrast ratios are WCAG 2.2 relative-luminance ratios computed from the hex values. Targets: 4.5:1 for text, 3:1 for UI boundaries and focus.

## Compare at a glance

| | Brand hue | Neutrals | Accent | Feel | Change from today |
|---|---|---|---|---|---|
| Current | Teal | Cool blue-gray | Amber | Stock dashboard | n/a |
| A. Atlas Refined | Teal (kept) | Warm paper / green charcoal | Amber | Calm, familiar | Low |
| B. Midnight & Brass | Ink indigo | Cool lavender-gray / indigo black | Brass | Boarding pass, premium | High |
| C. Ocean & Coral | Sea blue | Warm sand / navy | Coral | Friendly, approachable | Medium-high |
| Trailhead (046, replaced) | Pine green, lake-blue secondary | Warm stone / deep forest | Marigold (decorative) | Outdoorsy, grounded | Medium (supersedes C) |

| Preview | Day | Night |
|---|---|---|
| Current: Atlas Teal | ![mock-Current-day preview][mock-Current-day] | ![mock-Current-night preview][mock-Current-night] |
| Option A: Atlas Refined (evolve) | ![mock-A-day preview][mock-A-day] | ![mock-A-night preview][mock-A-night] |
| Option B: Midnight & Brass | ![mock-B-day preview][mock-B-day] | ![mock-B-night preview][mock-B-night] |
| Option C: Ocean & Coral (selected, specified as Coastline) | ![mock-C-day preview][mock-C-day] | ![mock-C-night preview][mock-C-night] |

## Current: Atlas Teal

The shipped palette in tokens.css. Teal brand, cool blue-gray neutrals, indigo secondary, amber accent.

- Familiar and accessible, but reads as a stock dashboard theme.
- The logo and illustrations still use the older teal, indigo and cyan, so the brand and the UI do not match.

### Day

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#F5F8F9][sw-F5F8F9] | `#F5F8F9` | 15.36:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#EBF0F2][sw-EBF0F2] | `#EBF0F2` | 6.25:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 16.40:1 pass | Text on raised | 4.5 |
| Text | ![#14212A][sw-14212A] | `#14212A` | 15.36:1 pass | Text on page | 4.5 |
| Text muted | ![#475A66][sw-475A66] | `#475A66` | 6.73:1 pass | Muted on page | 4.5 |
| Border strong | ![#71868F][sw-71868F] | `#71868F` | 3.81:1 pass | Border on raised (UI) | 3 |
| Primary | ![#0E6E80][sw-0E6E80] | `#0E6E80` | 5.53:1 pass | Primary on page (UI) | 3 |
| On primary | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 5.90:1 pass | Label on primary | 4.5 |
| Primary soft | ![#DDF0F4][sw-DDF0F4] | `#DDF0F4` | 6.46:1 pass | Link on soft | 4.5 |
| Link | ![#0B5C6C][sw-0B5C6C] | `#0B5C6C` | 7.60:1 pass | Link on raised | 4.5 |
| Secondary | ![#4651C4][sw-4651C4] | `#4651C4` | 6.49:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#F2A900][sw-F2A900] | `#F2A900` | 8.16:1 pass | On-accent on accent | 4.5 |
| On accent | ![#14212A][sw-14212A] | `#14212A` | 8.16:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#8A5600][sw-8A5600] | `#8A5600` | 6.16:1 pass | Accent text on raised | 4.5 |

### Night

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#0B1117][sw-0B1117] | `#0B1117` | 16.57:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#101921][sw-101921] | `#101921` | 8.95:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#16212B][sw-16212B] | `#16212B` | 14.26:1 pass | Text on raised | 4.5 |
| Text | ![#E9F1F3][sw-E9F1F3] | `#E9F1F3` | 16.57:1 pass | Text on page | 4.5 |
| Text muted | ![#A9BBC4][sw-A9BBC4] | `#A9BBC4` | 9.57:1 pass | Muted on page | 4.5 |
| Border strong | ![#6F8795][sw-6F8795] | `#6F8795` | 4.33:1 pass | Border on raised (UI) | 3 |
| Primary | ![#3FCFAE][sw-3FCFAE] | `#3FCFAE` | 9.71:1 pass | Primary on page (UI) | 3 |
| On primary | ![#06201B][sw-06201B] | `#06201B` | 8.74:1 pass | Label on primary | 4.5 |
| Primary soft | ![#12302B][sw-12302B] | `#12302B` | 8.84:1 pass | Link on soft | 4.5 |
| Link | ![#6CE0C5][sw-6CE0C5] | `#6CE0C5` | 10.19:1 pass | Link on raised | 4.5 |
| Secondary | ![#A0A8FF][sw-A0A8FF] | `#A0A8FF` | 7.42:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#F4B740][sw-F4B740] | `#F4B740` | 9.51:1 pass | On-accent on accent | 4.5 |
| On accent | ![#06201B][sw-06201B] | `#06201B` | 9.51:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#F4B740][sw-F4B740] | `#F4B740` | 9.09:1 pass | Accent text on raised | 4.5 |

## Option A: Atlas Refined (evolve)

Keep the teal brand. Warm the neutrals to paper and ink, drop indigo, and make the amber route dot the second brand color. Lowest risk.

- Smallest change for users; existing teal recognition is kept.
- Warm paper surfaces feel less clinical; night mode uses a green-tinted charcoal.
- Secondary becomes a quiet steel blue instead of indigo.

### Day

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#F7F5F0][sw-F7F5F0] | `#F7F5F0` | 14.72:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#EEEAE2][sw-EEEAE2] | `#EEEAE2` | 5.97:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 16.04:1 pass | Text on raised | 4.5 |
| Text | ![#1B2321][sw-1B2321] | `#1B2321` | 14.72:1 pass | Text on page | 4.5 |
| Text muted | ![#4F5A57][sw-4F5A57] | `#4F5A57` | 6.57:1 pass | Muted on page | 4.5 |
| Border strong | ![#7A827E][sw-7A827E] | `#7A827E` | 3.95:1 pass | Border on raised (UI) | 3 |
| Primary | ![#0B6B7B][sw-0B6B7B] | `#0B6B7B` | 5.66:1 pass | Primary on page (UI) | 3 |
| On primary | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 6.17:1 pass | Label on primary | 4.5 |
| Primary soft | ![#DCEEF0][sw-DCEEF0] | `#DCEEF0` | 6.55:1 pass | Link on soft | 4.5 |
| Link | ![#0A5A68][sw-0A5A68] | `#0A5A68` | 7.85:1 pass | Link on raised | 4.5 |
| Secondary | ![#3F5E7A][sw-3F5E7A] | `#3F5E7A` | 6.79:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#F0A202][sw-F0A202] | `#F0A202` | 7.54:1 pass | On-accent on accent | 4.5 |
| On accent | ![#1B2321][sw-1B2321] | `#1B2321` | 7.54:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#8A5600][sw-8A5600] | `#8A5600` | 6.16:1 pass | Accent text on raised | 4.5 |

### Night

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#0D1312][sw-0D1312] | `#0D1312` | 16.38:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#121A19][sw-121A19] | `#121A19` | 9.08:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#182221][sw-182221] | `#182221` | 14.21:1 pass | Text on raised | 4.5 |
| Text | ![#EAF1EF][sw-EAF1EF] | `#EAF1EF` | 16.38:1 pass | Text on page | 4.5 |
| Text muted | ![#AEBDBA][sw-AEBDBA] | `#AEBDBA` | 9.64:1 pass | Muted on page | 4.5 |
| Border strong | ![#6E8582][sw-6E8582] | `#6E8582` | 4.14:1 pass | Border on raised (UI) | 3 |
| Primary | ![#4DD0C4][sw-4DD0C4] | `#4DD0C4` | 9.95:1 pass | Primary on page (UI) | 3 |
| On primary | ![#04201E][sw-04201E] | `#04201E` | 9.05:1 pass | Label on primary | 4.5 |
| Primary soft | ![#123432][sw-123432] | `#123432` | 8.65:1 pass | Link on soft | 4.5 |
| Link | ![#7EE0D6][sw-7EE0D6] | `#7EE0D6` | 10.48:1 pass | Link on raised | 4.5 |
| Secondary | ![#9DB8D2][sw-9DB8D2] | `#9DB8D2` | 7.93:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#F5B83D][sw-F5B83D] | `#F5B83D` | 9.59:1 pass | On-accent on accent | 4.5 |
| On accent | ![#04201E][sw-04201E] | `#04201E` | 9.59:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#F5B83D][sw-F5B83D] | `#F5B83D` | 9.15:1 pass | Accent text on raised | 4.5 |

## Option B: Midnight & Brass

Deep ink-blue brand with a brass accent, in the spirit of a boarding pass. Most distinctive; clearly separate from the teal-SaaS default.

- The brass fill is only 1.86:1 on white. On light surfaces it may carry on-accent text, but never acts as a lone indicator; use the accent-text color for text and icons.
- Teal moves to the secondary role, which keeps a link to the old brand.
- Strong night mode: indigo-tinted blacks rather than gray.

### Day

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#F6F7FB][sw-F6F7FB] | `#F6F7FB` | 16.58:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#ECEEF6][sw-ECEEF6] | `#ECEEF6` | 6.63:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 17.75:1 pass | Text on raised | 4.5 |
| Text | ![#12172B][sw-12172B] | `#12172B` | 16.58:1 pass | Text on page | 4.5 |
| Text muted | ![#4A5270][sw-4A5270] | `#4A5270` | 7.18:1 pass | Muted on page | 4.5 |
| Border strong | ![#7078A0][sw-7078A0] | `#7078A0` | 4.30:1 pass | Border on raised (UI) | 3 |
| Primary | ![#2F3FA8][sw-2F3FA8] | `#2F3FA8` | 8.18:1 pass | Primary on page (UI) | 3 |
| On primary | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 8.76:1 pass | Label on primary | 4.5 |
| Primary soft | ![#E3E6FA][sw-E3E6FA] | `#E3E6FA` | 8.06:1 pass | Link on soft | 4.5 |
| Link | ![#2A3896][sw-2A3896] | `#2A3896` | 9.98:1 pass | Link on raised | 4.5 |
| Secondary | ![#0F7C8A][sw-0F7C8A] | `#0F7C8A` | 4.92:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#F0B429][sw-F0B429] | `#F0B429` | 9.52:1 pass | On-accent on accent | 4.5 |
| On accent | ![#12172B][sw-12172B] | `#12172B` | 9.52:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#7A5200][sw-7A5200] | `#7A5200` | 6.92:1 pass | Accent text on raised | 4.5 |

### Night

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#0B0E1A][sw-0B0E1A] | `#0B0E1A` | 16.90:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#10142A][sw-10142A] | `#10142A` | 8.48:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#161B33][sw-161B33] | `#161B33` | 14.90:1 pass | Text on raised | 4.5 |
| Text | ![#EDF0FB][sw-EDF0FB] | `#EDF0FB` | 16.90:1 pass | Text on page | 4.5 |
| Text muted | ![#A9B0CF][sw-A9B0CF] | `#A9B0CF` | 8.97:1 pass | Muted on page | 4.5 |
| Border strong | ![#6F78A8][sw-6F78A8] | `#6F78A8` | 3.98:1 pass | Border on raised (UI) | 3 |
| Primary | ![#8C9BFF][sw-8C9BFF] | `#8C9BFF` | 7.55:1 pass | Primary on page (UI) | 3 |
| On primary | ![#0B0E1A][sw-0B0E1A] | `#0B0E1A` | 7.55:1 pass | Label on primary | 4.5 |
| Primary soft | ![#1F2650][sw-1F2650] | `#1F2650` | 7.40:1 pass | Link on soft | 4.5 |
| Link | ![#A9B5FF][sw-A9B5FF] | `#A9B5FF` | 8.67:1 pass | Link on raised | 4.5 |
| Secondary | ![#55D0DE][sw-55D0DE] | `#55D0DE` | 9.25:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#F0B429][sw-F0B429] | `#F0B429` | 10.32:1 pass | On-accent on accent | 4.5 |
| On accent | ![#0B0E1A][sw-0B0E1A] | `#0B0E1A` | 10.32:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#F0B429][sw-F0B429] | `#F0B429` | 9.09:1 pass | Accent text on raised | 4.5 |

## Option C: Ocean & Coral (superseded: shipped as Coastline in 041, replaced by Trailhead in 046)

Clear sea-blue brand on warm sand neutrals with a coral accent. Familiar and approachable.

- Coral sits close to the danger red, so it is decorative only (route lines, logo, illustrations) and never marks state.
- Blue is the most conventional brand hue of the three, so it is the least distinctive.
- Day secondary was darkened from #1B7F79 to #17726C so it keeps 4.5:1 on the tinted secondary fill.

### Day

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#F8F6F1][sw-F8F6F1] | `#F8F6F1` | 15.33:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#EFEBE3][sw-EFEBE3] | `#EFEBE3` | 6.17:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 16.56:1 pass | Text on raised | 4.5 |
| Text | ![#10202E][sw-10202E] | `#10202E` | 15.33:1 pass | Text on page | 4.5 |
| Text muted | ![#46586A][sw-46586A] | `#46586A` | 6.79:1 pass | Muted on page | 4.5 |
| Border strong | ![#77808A][sw-77808A] | `#77808A` | 4.01:1 pass | Border on raised (UI) | 3 |
| Primary | ![#0B5CAD][sw-0B5CAD] | `#0B5CAD` | 6.18:1 pass | Primary on page (UI) | 3 |
| On primary | ![#FFFFFF][sw-FFFFFF] | `#FFFFFF` | 6.67:1 pass | Label on primary | 4.5 |
| Primary soft | ![#DDEAF8][sw-DDEAF8] | `#DDEAF8` | 6.69:1 pass | Link on soft | 4.5 |
| Link | ![#0A4F96][sw-0A4F96] | `#0A4F96` | 8.17:1 pass | Link on raised | 4.5 |
| Secondary | ![#17726C][sw-17726C] | `#17726C` | 5.74:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#E4572E][sw-E4572E] | `#E4572E` | 5.05:1 pass | On-accent on accent | 4.5 |
| On accent | ![#08141E][sw-08141E] | `#08141E` | 5.05:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#A3361A][sw-A3361A] | `#A3361A` | 6.77:1 pass | Accent text on raised | 4.5 |

### Night

| Role | Swatch | Hex | Contrast | Pair | Min |
|---|---|---|---|---|---|
| Page background | ![#0B1520][sw-0B1520] | `#0B1520` | 16.14:1 pass | Text on page | 4.5 |
| Surface (sunken) | ![#0F1C2A][sw-0F1C2A] | `#0F1C2A` | 8.58:1 pass | Muted text on surface | 4.5 |
| Surface (raised) | ![#152638][sw-152638] | `#152638` | 13.49:1 pass | Text on raised | 4.5 |
| Text | ![#EAF1F8][sw-EAF1F8] | `#EAF1F8` | 16.14:1 pass | Text on page | 4.5 |
| Text muted | ![#A8B9CB][sw-A8B9CB] | `#A8B9CB` | 9.16:1 pass | Muted on page | 4.5 |
| Border strong | ![#6A829B][sw-6A829B] | `#6A829B` | 3.86:1 pass | Border on raised (UI) | 3 |
| Primary | ![#6AB0FF][sw-6AB0FF] | `#6AB0FF` | 8.11:1 pass | Primary on page (UI) | 3 |
| On primary | ![#06192B][sw-06192B] | `#06192B` | 7.84:1 pass | Label on primary | 4.5 |
| Primary soft | ![#14304F][sw-14304F] | `#14304F` | 7.64:1 pass | Link on soft | 4.5 |
| Link | ![#94C8FF][sw-94C8FF] | `#94C8FF` | 8.76:1 pass | Link on raised | 4.5 |
| Secondary | ![#5CD1C7][sw-5CD1C7] | `#5CD1C7` | 8.34:1 pass | Secondary on raised | 4.5 |
| Accent (fill) | ![#FF8A66][sw-FF8A66] | `#FF8A66` | 7.68:1 pass | On-accent on accent | 4.5 |
| On accent | ![#06192B][sw-06192B] | `#06192B` | 7.68:1 pass | On-accent on accent | 4.5 |
| Accent (text) | ![#FF8A66][sw-FF8A66] | `#FF8A66` | 6.65:1 pass | Accent text on raised | 4.5 |

## Trailhead (shipped in 046, colors replaced by Deep Pacific)

Pine-green brand with a lake-blue secondary on warm stone (Day) and deep forest (Night). Marigold is decorative only: route lines, the logo, illustration. The focus ring is blue so the chrome has no pink or purple. The canonical values and the full contrast evidence are in the [046 color contract](../../specs/046-trailhead-identity/contracts/color-palettes.md); typography, shape, and assets are in the [046 typography contract](../../specs/046-trailhead-identity/contracts/typography-shape-assets.md).

| Role | Day | Night |
|---|---|---|
| Page / sunken / raised | `#F6F2E8` / `#ECE6D6` / `#FFFFFF` | `#0F1A15` / `#142019` / `#17241D` |
| Text / muted | `#1B2A22` / `#4A5A4F` | `#EAF0E6` / `#A5B7AA` |
| Border strong | `#7A8274` | `#5F7567` |
| Primary (pine green) / on primary | `#1F6B4F` / `#FFFFFF` | `#6CCB9C` / `#08231A` |
| Primary soft / link | `#DCEBE1` / `#1A5A42` | `#17372A` / `#8EDDB6` |
| Secondary (lake blue) | `#1F6F8B` | `#7CC4DC` |
| Accent (marigold) / accent text | `#E3A21A` / `#8A5A00` | `#F2B544` / `#F2B544` |
| Focus ring | `#0B57D0` | `#8AB4FF` |

## Status colors (shared by every option)

Success, warning, danger and info keep their current values so existing meaning does not change. I re-measured them on each option's raised surface: the lowest ratio is 5.34:1 in Day and 6.95:1 in Night.

| Role | Swatch (Day) | Day | Swatch (Night) | Night |
|---|---|---|---|---|
| Success | ![#1B7A4B][sw-1B7A4B] | `#1B7A4B` | ![#5BD79F][sw-5BD79F] | `#5BD79F` |
| Warning | ![#84530A][sw-84530A] | `#84530A` | ![#F4B740][sw-F4B740] | `#F4B740` |
| Danger | ![#B42318][sw-B42318] | `#B42318` | ![#FF8F80][sw-FF8F80] | `#FF8F80` |
| Info | ![#1D6A9A][sw-1D6A9A] | `#1D6A9A` | ![#7CC8F2][sw-7CC8F2] | `#7CC8F2` |

## Rules that apply to every option

- The brand hue never matches a status hue, so a primary button cannot be mistaken for an error, a success or a warning.
- Accent fills carry text only in the on-accent color; accent used as text or an icon uses the accent-text color.
- Item colors (the 16 user-chosen swatches) are unchanged and keep their tinted-chip treatment.
- The logo, favicon and illustrations are redrawn from these tokens, so the brand and the UI always agree.

## To choose

The choice is made: Trailhead (046). The exact hex values and measured ratios are in the 046 palette contract, which is the canonical source; the 041 contract keeps the Coastline record.

[mock-Current-day]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyNGNUY4RjknLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nI0VCRjBGMicvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjRERGMEY0Jy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMwQjVDNkMnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0NzVBNjYnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0NzVBNjYnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjRkZGRkZGJyBzdHJva2U9JyM3MTg2OEYnIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjMTQyMTJBJz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nIzQ3NUE2Nic+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyNEREYwRjQnLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMwQjVDNkMnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRjJBOTAwJy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMTQyMTJBJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjNDY1MUM0Jy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjNDY1MUM0Jz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyMwRTZFODAnLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjRkZGRkZGJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMEI1QzZDJz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[mock-Current-night]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyMwQjExMTcnLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nIzEwMTkyMScvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjMTIzMDJCJy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyM2Q0UwQzUnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBOUJCQzQnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBOUJCQzQnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjMTYyMTJCJyBzdHJva2U9JyM2Rjg3OTUnIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjRTlGMUYzJz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nI0E5QkJDNCc+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyMxMjMwMkInLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyM2Q0UwQzUnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRjRCNzQwJy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMDYyMDFCJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjQTBBOEZGJy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjQTBBOEZGJz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyMzRkNGQUUnLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMDYyMDFCJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjNkNFMEM1Jz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[mock-A-day]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyNGN0Y1RjAnLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nI0VFRUFFMicvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjRENFRUYwJy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMwQTVBNjgnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0RjVBNTcnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0RjVBNTcnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjRkZGRkZGJyBzdHJva2U9JyM3QTgyN0UnIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjMUIyMzIxJz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nIzRGNUE1Nyc+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyNEQ0VFRjAnLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMwQTVBNjgnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRjBBMjAyJy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMUIyMzIxJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjM0Y1RTdBJy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjM0Y1RTdBJz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyMwQjZCN0InLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjRkZGRkZGJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMEE1QTY4Jz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[mock-A-night]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyMwRDEzMTInLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nIzEyMUExOScvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjMTIzNDMyJy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyM3RUUwRDYnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBRUJEQkEnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBRUJEQkEnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjMTgyMjIxJyBzdHJva2U9JyM2RTg1ODInIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjRUFGMUVGJz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nI0FFQkRCQSc+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyMxMjM0MzInLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyM3RUUwRDYnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRjVCODNEJy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMDQyMDFFJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjOURCOEQyJy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjOURCOEQyJz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyM0REQwQzQnLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMDQyMDFFJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjN0VFMEQ2Jz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[mock-B-day]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyNGNkY3RkInLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nI0VDRUVGNicvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjRTNFNkZBJy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMyQTM4OTYnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0QTUyNzAnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0QTUyNzAnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjRkZGRkZGJyBzdHJva2U9JyM3MDc4QTAnIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjMTIxNzJCJz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nIzRBNTI3MCc+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyNFM0U2RkEnLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMyQTM4OTYnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRjBCNDI5Jy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMTIxNzJCJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjMEY3QzhBJy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjMEY3QzhBJz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyMyRjNGQTgnLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjRkZGRkZGJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMkEzODk2Jz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[mock-B-night]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyMwQjBFMUEnLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nIzEwMTQyQScvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjMUYyNjUwJy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyNBOUI1RkYnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBOUIwQ0YnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBOUIwQ0YnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjMTYxQjMzJyBzdHJva2U9JyM2Rjc4QTgnIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjRURGMEZCJz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nI0E5QjBDRic+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyMxRjI2NTAnLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyNBOUI1RkYnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRjBCNDI5Jy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMEIwRTFBJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjNTVEMERFJy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjNTVEMERFJz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyM4QzlCRkYnLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMEIwRTFBJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjQTlCNUZGJz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[mock-C-day]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyNGOEY2RjEnLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nI0VGRUJFMycvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjRERFQUY4Jy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMwQTRGOTYnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0NjU4NkEnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyM0NjU4NkEnIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjRkZGRkZGJyBzdHJva2U9JyM3NzgwOEEnIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjMTAyMDJFJz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nIzQ2NTg2QSc+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyNEREVBRjgnLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyMwQTRGOTYnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRTQ1NzJFJy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMDgxNDFFJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjMTc3MjZDJy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjMTc3MjZDJz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyMwQjVDQUQnLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjRkZGRkZGJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMEE0Rjk2Jz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[mock-C-night]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyB2aWV3Qm94PScwIDAgMzQwIDE3MCcgZm9udC1mYW1pbHk9J3N5c3RlbS11aSxTZWdvZSBVSSxzYW5zLXNlcmlmJz4NCjxyZWN0IHdpZHRoPSczNDAnIGhlaWdodD0nMTcwJyByeD0nMTAnIGZpbGw9JyMwQjE1MjAnLz4NCjxyZWN0IHg9JzAnIHk9JzAnIHdpZHRoPSc3MCcgaGVpZ2h0PScxNzAnIHJ4PScxMCcgZmlsbD0nIzBGMUMyQScvPg0KPHJlY3QgeD0nMTInIHk9JzIyJyB3aWR0aD0nNDYnIGhlaWdodD0nMjInIHJ4PSc2JyBmaWxsPScjMTQzMDRGJy8+DQo8dGV4dCB4PScyMCcgeT0nMzcnIGZvbnQtc2l6ZT0nMTEnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyM5NEM4RkYnPlRyaXBzPC90ZXh0Pg0KPHJlY3QgeD0nMTInIHk9JzU2JyB3aWR0aD0nNDAnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBOEI5Q0InIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nMTInIHk9JzcyJyB3aWR0aD0nMzQnIGhlaWdodD0nOCcgcng9JzQnIGZpbGw9JyNBOEI5Q0InIG9wYWNpdHk9Jy40NScvPg0KPHJlY3QgeD0nODQnIHk9JzE0JyB3aWR0aD0nMjQ0JyBoZWlnaHQ9JzE0Micgcng9JzEwJyBmaWxsPScjMTUyNjM4JyBzdHJva2U9JyM2QTgyOUInIHN0cm9rZS13aWR0aD0nMS41Jy8+DQo8dGV4dCB4PScxMDAnIHk9JzQwJyBmb250LXNpemU9JzE1JyBmb250LXdlaWdodD0nNzAwJyBmaWxsPScjRUFGMUY4Jz5MaXNib24gYW5kIFBvcnRvPC90ZXh0Pg0KPHRleHQgeD0nMTAwJyB5PSc1OCcgZm9udC1zaXplPScxMScgZmlsbD0nI0E4QjlDQic+U2VwIDEyIC0gU2VwIDIwLCAyMDI2PC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PSc3MCcgd2lkdGg9JzY0JyBoZWlnaHQ9JzIwJyByeD0nMTAnIGZpbGw9JyMxNDMwNEYnLz4NCjx0ZXh0IHg9JzExMCcgeT0nODQnIGZvbnQtc2l6ZT0nMTAnIGZvbnQtd2VpZ2h0PSc2MDAnIGZpbGw9JyM5NEM4RkYnPkZsaWdodDwvdGV4dD4NCjxyZWN0IHg9JzE3MicgeT0nNzAnIHdpZHRoPSc2NCcgaGVpZ2h0PScyMCcgcng9JzEwJyBmaWxsPScjRkY4QTY2Jy8+DQo8dGV4dCB4PScxODInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMDYxOTJCJz5Ib3RlbDwvdGV4dD4NCjxjaXJjbGUgY3g9JzI1MicgY3k9JzgwJyByPSc1JyBmaWxsPScjNUNEMUM3Jy8+DQo8dGV4dCB4PScyNjInIHk9Jzg0JyBmb250LXNpemU9JzEwJyBmaWxsPScjNUNEMUM3Jz5Ub3VyPC90ZXh0Pg0KPHJlY3QgeD0nMTAwJyB5PScxMTInIHdpZHRoPSc5NicgaGVpZ2h0PSczMCcgcng9JzgnIGZpbGw9JyM2QUIwRkYnLz4NCjx0ZXh0IHg9JzExOCcgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjMDYxOTJCJz5BZGQgaXRlbTwvdGV4dD4NCjx0ZXh0IHg9JzIxMicgeT0nMTMyJyBmb250LXNpemU9JzEyJyBmb250LXdlaWdodD0nNjAwJyBmaWxsPScjOTRDOEZGJz5FZGl0IHRyaXA8L3RleHQ+DQo8L3N2Zz4=
[sw-F5F8F9]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjVGOEY5JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-EBF0F2]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRUJGMEYyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-FFFFFF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRkZGRkZGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-14212A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTQyMTJBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-475A66]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNDc1QTY2JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-71868F]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNzE4NjhGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0E6E80]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEU2RTgwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-DDF0F4]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRERGMEY0JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0B5C6C]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEI1QzZDJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-4651C4]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNDY1MUM0JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F2A900]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjJBOTAwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-8A5600]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjOEE1NjAwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0B1117]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEIxMTE3JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-101921]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTAxOTIxJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-16212B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTYyMTJCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-E9F1F3]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRTlGMUYzJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-A9BBC4]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQTlCQkM0JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-6F8795]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNkY4Nzk1JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-3FCFAE]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjM0ZDRkFFJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-06201B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMDYyMDFCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-12302B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTIzMDJCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-6CE0C5]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNkNFMEM1JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-A0A8FF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQTBBOEZGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F4B740]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjRCNzQwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F7F5F0]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjdGNUYwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-EEEAE2]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRUVFQUUyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-1B2321]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMUIyMzIxJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-4F5A57]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNEY1QTU3JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-7A827E]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjN0E4MjdFJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0B6B7B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEI2QjdCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-DCEEF0]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRENFRUYwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0A5A68]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEE1QTY4JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-3F5E7A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjM0Y1RTdBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F0A202]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjBBMjAyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0D1312]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEQxMzEyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-121A19]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTIxQTE5JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-182221]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTgyMjIxJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-EAF1EF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRUFGMUVGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-AEBDBA]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQUVCREJBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-6E8582]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNkU4NTgyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-4DD0C4]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNEREMEM0JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-04201E]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMDQyMDFFJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-123432]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTIzNDMyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-7EE0D6]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjN0VFMEQ2JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-9DB8D2]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjOURCOEQyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F5B83D]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjVCODNEJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F6F7FB]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjZGN0ZCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-ECEEF6]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRUNFRUY2JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-12172B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTIxNzJCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-4A5270]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNEE1MjcwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-7078A0]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNzA3OEEwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-2F3FA8]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMkYzRkE4JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-E3E6FA]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRTNFNkZBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-2A3896]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMkEzODk2JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0F7C8A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEY3QzhBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F0B429]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjBCNDI5JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-7A5200]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjN0E1MjAwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0B0E1A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEIwRTFBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-10142A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTAxNDJBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-161B33]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTYxQjMzJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-EDF0FB]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRURGMEZCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-A9B0CF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQTlCMENGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-6F78A8]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNkY3OEE4JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-8C9BFF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjOEM5QkZGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-1F2650]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMUYyNjUwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-A9B5FF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQTlCNUZGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-55D0DE]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNTVEMERFJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-F8F6F1]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRjhGNkYxJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-EFEBE3]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRUZFQkUzJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-10202E]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTAyMDJFJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-46586A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNDY1ODZBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-77808A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNzc4MDhBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0B5CAD]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEI1Q0FEJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-DDEAF8]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRERFQUY4JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0A4F96]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEE0Rjk2JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-17726C]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTc3MjZDJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-E4572E]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRTQ1NzJFJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-08141E]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMDgxNDFFJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-A3361A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQTMzNjFBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0B1520]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEIxNTIwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-0F1C2A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMEYxQzJBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-152638]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTUyNjM4JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-EAF1F8]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRUFGMUY4JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-A8B9CB]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQThCOUNCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-6A829B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNkE4MjlCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-6AB0FF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNkFCMEZGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-06192B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMDYxOTJCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-14304F]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMTQzMDRGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-94C8FF]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjOTRDOEZGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-5CD1C7]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNUNEMUM3JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-FF8A66]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRkY4QTY2JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-1B7A4B]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMUI3QTRCJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-5BD79F]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjNUJENzlGJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-84530A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjODQ1MzBBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-B42318]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjQjQyMzE4JyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-FF8F80]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjRkY4RjgwJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-1D6A9A]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjMUQ2QTlBJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
[sw-7CC8F2]: data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPSc1NicgaGVpZ2h0PScyMic+PHJlY3QgeD0nLjUnIHk9Jy41JyB3aWR0aD0nNTUnIGhlaWdodD0nMjEnIHJ4PSc0JyBmaWxsPScjN0NDOEYyJyBzdHJva2U9JyM4MDgwODAnIHN0cm9rZS1vcGFjaXR5PScuNTUnLz48L3N2Zz4=
