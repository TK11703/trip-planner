# Contract: Design Tokens and Bootstrap Bridge

**Feature**: `035-design-tokens-theme-engine` | Values for colors are in [color-palettes.md](color-palettes.md). This file defines structure, non-color tokens, and how Bootstrap is driven.

## 1. File layout and load order

| Order | File | Contains | May contain raw color literals |
|---|---|---|---|
| 1 | `lib/bootstrap/dist/css/bootstrap.min.css` | Vendored, unmodified | n/a |
| 2 | `lib/leaflet/leaflet.css` | Vendored, unmodified | n/a |
| 3 | `css/tokens.css` | All tokens, both themes | **Yes (only file)** |
| 4 | `css/bootstrap-bridge.css` | Maps tokens to `--bs-*` and component-scoped Bootstrap variables | No |
| 5 | `css/base.css` | Element defaults: body, headings, links, focus ring, selection, reduced motion, forced colors | No |
| 6 | `css/components.css` | Shared component rules where Bootstrap exposes no variable (forms, badges, surfaces, option lists) | No |
| 7 | `css/trip-surfaces.css` | Timeline chips (`tp-item-<name>` classes), stacked itinerary table below 768px, Leaflet theming and the dark tile filter (`--tp-map-tile-filter`) | No |
| 8 | `css/app.css` | Existing app/component rules; shrinks across 036-038 | No |
| 9 | `TripPlanner.Web.styles.css` | Scoped component CSS: layout only | No |

`wwwroot/app.css` (starter template) is deleted. Cascade layers are not used: the vendored Bootstrap `<link>` cannot be placed in a layer, so unlayered rules would always beat layered ones. Order plus variable-only overrides gives the same predictability.

## 2. Color token authoring

- One declaration per role using `light-dark(<day>, <night>)`, so both palette values sit on one line.
- `:root { color-scheme: light dark; }` for System; `[data-theme-mode="light"] { color-scheme: light; }` and `[data-theme-mode="dark"] { color-scheme: dark; }` for forced modes. The CSS therefore resolves System with no script, which removes any flash of the wrong palette.
- Derived tokens (hover, selected, chip fills) are defined with `color-mix()` from role tokens, never from literals.
- **RGB companions** (the only theme-selector exception): Bootstrap composes `rgba(var(--bs-*-rgb), a)` in places. For `primary`, `primary-hover`, `link`, `secondary`, `success`, `accent`, `danger`, `info`, `text`, and `page`, `tokens.css` defines `--tp-<role>-rgb` as a comma triplet under `[data-bs-theme="light"]` and `[data-bs-theme="dark"]`. A test asserts each triplet equals its hex role.
- Item swatches: `--tp-item-<name>` for the 16 colors; chip fill `--tp-item-<name>-chip` derived with `color-mix()`.

## 3. Non-color tokens

| Group | Tokens |
|---|---|
| Font | `--tp-font-sans: system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, "Noto Sans", sans-serif, "Apple Color Emoji", "Segoe UI Emoji"`; `--tp-font-mono: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace` |
| Numerals | Utility `.tp-num` sets `font-variant-numeric: tabular-nums` (dates, times, money) |
| Type scale | `--tp-text-xs` .75rem, `-sm` .875rem, `-base` 1rem, `-lg` 1.125rem, `-xl` 1.25rem, `-2xl` 1.5rem, `-3xl` 1.875rem, `-4xl` clamp(2rem, 1.4rem + 2vw, 2.75rem) |
| Weight / leading | `--tp-weight-regular` 400, `-medium` 500, `-semibold` 600, `-bold` 700; `--tp-leading-tight` 1.25, `-normal` 1.5 |
| Spacing (4/8-pt) | `--tp-space-1` .25rem, `-2` .5rem, `-3` .75rem, `-4` 1rem, `-5` 1.5rem, `-6` 2rem, `-7` 3rem, `-8` 4rem |
| Radius | `--tp-radius-sm` .375rem, `-md` .625rem, `-lg` 1rem, `-pill` 999px |
| Elevation | `--tp-shadow-1` (cards), `--tp-shadow-overlay` (modals, menus); no other shadows |
| Border width | `--tp-border-width` 1px |
| Focus | `--tp-focus-width` 2px, `--tp-focus-offset` 2px |
| Targets | `--tp-target-min` 2.75rem (44px) for primary touch actions; 1.5rem absolute minimum |
| Motion | `--tp-duration-fast` 120ms, `--tp-duration-base` 200ms, `--tp-ease` `cubic-bezier(.2, 0, 0, 1)`; under `prefers-reduced-motion: reduce` both durations resolve to 1ms |
| Layout (kept from 032) | `--app-sidebar-expanded-width` 16rem, `--app-sidebar-compact-width` 4.5rem, `--app-topbar-height` 4rem |
| Print (fixed light, not theme-aware) | `--tp-print-bg` `#FFFFFF`, `--tp-print-text` `#000000`, `--tp-print-border` `#BBBBBB`, `--tp-print-head` `#EEEEEE`, `--tp-print-leg` `#DDDDDD` (replaces literals in the print rules) |
| Nav (finalized in 036) | `--tp-nav-bg` → `--tp-surface`, `--tp-nav-text` → `--tp-text`, `--tp-nav-muted` → `--tp-muted`, `--tp-nav-hover` → `--tp-hover`, `--tp-nav-active-bg` → `--tp-primary-soft`, `--tp-nav-active-edge` → `--tp-primary` |
| Z-index | `--tp-z-sticky` 900, `--tp-z-topbar` 990, `--tp-z-sidebar` 1000, `--tp-z-drawer` 1200 |

## 4. Bootstrap bridge (documented `--bs-*` variables only)

Set on `:root` in `bootstrap-bridge.css`:

| Bootstrap variable | Token |
|---|---|
| `--bs-body-bg` | `--tp-page` |
| `--bs-body-color` | `--tp-text` |
| `--bs-body-font-family` | `--tp-font-sans` |
| `--bs-secondary-color` / `--bs-secondary-bg` | `--tp-muted` / `--tp-surface` |
| `--bs-tertiary-bg` | `--tp-surface` |
| `--bs-emphasis-color` | `--tp-text` |
| `--bs-border-color` | `--tp-border` |
| `--bs-border-radius`, `-sm`, `-lg`, `-pill` | `--tp-radius-md`, `-sm`, `-lg`, `-pill` |
| `--bs-link-color` / `--bs-link-hover-color` | `--tp-link` / `--tp-primary-hover` |
| `--bs-primary`, `-success`, `-danger`, `-info` (+ `-rgb`) | `--tp-primary`, `-success`, `-danger`, `-info` |
| `--bs-warning` (+ `-rgb`) | `--tp-accent` (fill); warning text uses `--bs-warning-text-emphasis` = `--tp-warning` |
| `--bs-secondary` | not mapped: Bootstrap's neutral gray stays; `--tp-secondary` is a brand accent used directly |
| `--bs-{success,warning,danger,info,primary}-bg-subtle` | the matching `-soft` token |
| `--bs-{success,warning,danger,info,primary}-border-subtle` | `color-mix(in srgb, <role> 35%, <soft>)` |
| `--bs-{success,warning,danger,info,primary}-text-emphasis` | the role token (`--tp-link` for primary; already contrast-checked on its soft) |
| `--bs-link-color-rgb`, `--bs-link-hover-color-rgb` | `--tp-link-rgb`, `--tp-primary-hover-rgb` (Bootstrap composes `a` color from the rgb pair) |
| `--bs-focus-ring-color` | `color-mix(in srgb, var(--tp-focus) 35%, transparent)` |
| `--bs-box-shadow-sm` | `--tp-shadow-1` |

Component-scoped Bootstrap variables set once each (never by overriding the resulting property):

| Component | Variables set |
|---|---|
| `.btn-primary`, `.btn-outline-primary`, `.btn-secondary`, `.btn-outline-secondary`, `.btn-danger`, `.btn-outline-danger` | `--bs-btn-color`, `-bg`, `-border-color`, `-hover-*`, `-active-*`, `-disabled-*`, `-focus-shadow-rgb` from primary / on-primary / hover tokens |
| `.card` | `--bs-card-bg` raised, `--bs-card-border-color` border, `--bs-card-cap-bg` surface, `--bs-card-border-radius` `--tp-radius-lg` |
| `.form-control`, `.form-select`, `.form-check-input` | `--bs-body-bg` scoped to `--tp-surface-raised`; border via `--tp-border-strong`; `--bs-form-select-bg-img` themed by `color-scheme` |
| `.modal` | `--bs-modal-bg` overlay, `-color`, `-border-color`, `-header-border-color`, `-footer-border-color`, `-border-radius` |
| `.dropdown-menu` | `--bs-dropdown-bg` overlay, `-border-color`, `-link-color`, `-link-hover-bg` hover, `-link-active-bg` selected |
| `.list-group`, `.accordion`, `.nav-tabs`, `.nav-pills`, `.pagination`, `.table`, `.alert-*`, `.badge`, `.progress`, `.toast` | their documented `--bs-<component>-*` variables, from the same tokens |

## 5. Removed

- `wwwroot/app.css` (starter template).
- The first `:root` token block, the duplicate `.card`, `.border-dashed`, and `body` rules, and every `rgba()` and hex literal in `css/app.css` and scoped CSS.
- Razor `style=` attributes that carry colors (item swatches become `--tp-item-<name>` class modifiers).
- `!important` used to beat Bootstrap (24 occurrences today), unless a vendor `!important` forces it (documented in a one-line comment).

## 6. Legacy aliases

During 035-038, old names resolve through aliases so unmigrated rules keep working: `--tp-brand` → `--tp-primary`, `--tp-brand-strong` → `--tp-primary-hover`, `--tp-brand-soft` → `--tp-primary-soft`, `--tp-brand-contrast` → `--tp-on-primary`, `--tp-error` → `--tp-danger`, `--tp-selected` → `--tp-primary-soft`, `--tp-secondary-strong` → `--tp-secondary`, `--tp-supporting`/`--tp-sky` → `--tp-accent`/`--tp-info`. 039 deletes the aliases once a repository scan finds zero uses.
