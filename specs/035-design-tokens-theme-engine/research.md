# Research: Design Tokens and Theme Engine

**Feature**: `035-design-tokens-theme-engine` | Source: audit of `src/TripPlanner.Web` on 2026-12-18.

## Baseline (before)

| Measure | Value |
|---|---|
| Hex color literals in `.css` + `.razor` (excluding vendor) | 166 |
| `rgba(` / `rgb(` literals | 44 |
| `var(--tp-` uses | 204 |
| `!important` | 24 |
| Razor `style="` attributes | 21 |
| `data-bs-theme` selectors in CSS | 7 |
| Stylesheets owning theme/brand | 3 (`app.css` starter, `css/app.css`, 22 scoped) |
| Theme modes | 2 (light, dark) |
| Item colors failing white text 4.5:1 | 7 of 16 |
| Bootstrap | 5.3.3 vendored compiled CSS (no Sass) |

## Decisions

### D1 - Tokens via `light-dark()` plus `color-scheme`

- **Decision**: Author each color role once as `light-dark(<day>, <night>)`; drive `color-scheme` from `data-theme-mode`.
- **Why**: Both palette values sit side by side (easy to re-tune); System mode works with CSS alone so there is no wrong-palette flash; no duplicated dark block.
- **Alternatives**: (a) two `[data-bs-theme]` blocks plus a `prefers-color-scheme` media block: three places to edit, duplication. (b) Sass maps: no Sass pipeline exists; rejected as a new build dependency.
- **Risk**: `light-dark()` needs Chrome/Edge 123+, Safari 17.5+, Firefox 120+. Accepted for an authenticated app targeting evergreen browsers; recorded as an assumption.
- **Exception**: Bootstrap's `rgba(var(--bs-*-rgb))` needs comma triplets, which `light-dark()` cannot produce; these few companions are set per `[data-bs-theme]` and tested against the hex roles.

### D2 - Bridge Bootstrap by variables only; no cascade layers

- **Decision**: Set documented `--bs-*` variables (global and per-component) from tokens in `bootstrap-bridge.css`, loaded after Bootstrap.
- **Why**: Keeps vendored Bootstrap pristine and upgradable. The Bootstrap `<link>` cannot be assigned a cascade layer, so layers would invert precedence.
- **Alternatives**: Recompile Bootstrap from Sass (new toolchain, rejected); overriding computed properties (current approach, source of the 24 `!important`).

### D3 - `system` is a saved account value

- **Decision**: Add `system` to `ThemeMode` (contract, validator, repository) with a forward-only CHECK-constraint migration.
- **Why**: Choosing System must follow the traveler across devices; deleting the row would need a new endpoint and an ambiguous null.
- **Alternatives**: Device-only System (loses cross-device parity); `DELETE` endpoint (extra surface).

### D4 - Cookie stays the first-paint mechanism

- **Decision**: Keep `tp-theme`; add value `system`. The server renders explicit modes and defaults System to `data-bs-theme="light"`; CSS plus the blocking head script make the correct palette visible before first paint.
- **Why**: Already shipped and tested; no new storage. Client hints for color scheme are not universally available.

### D5 - Cross-tab sync with `BroadcastChannel`

- **Decision**: Broadcast manual changes; no polling.
- **Why**: Cookies fire no change event; localStorage events would reintroduce a second store.

### D6 - Fonts: system-UI stack

- **Decision**: `system-ui` stack with emoji fallbacks; tabular numerals by utility class.
- **Why**: Zero network cost, native feel, no licensing or privacy exposure.
- **Alternative**: Self-hosted Inter (rejected by the owner for this redesign).

### D7 - Verification as data

- **Decision**: Contrast pairs and doc/token sync are tests, not prose.
- **Why**: Constitution Principle VII requires an automated failure when a pair drops below threshold.

## Open items

None. Product decisions (teal retained, sidebar on surface tokens, `system` saved, system-UI font) were approved 2026-12-18.
