# Contract: Theme Mode Selection and Persistence

**Feature**: `035-design-tokens-theme-engine`

## 1. Modes and resolution

| Chosen mode (`data-theme-mode`) | `color-scheme` | Applied palette (`data-bs-theme`) |
|---|---|---|
| `light` | `light` | `light` |
| `dark` | `dark` | `dark` |
| `system` (default) | `light dark` | `dark` when `(prefers-color-scheme: dark)` matches, otherwise `light` |

Both attributes are set on `<html>`. Tokens react to `color-scheme` (CSS only); `data-bs-theme` exists for Bootstrap's own dark rules and the RGB companion tokens.

## 2. Storage and precedence

| Where | Key | Values | Purpose |
|---|---|---|---|
| Cookie (first-party, path `/`, 1 year, `SameSite=Lax`) | `tp-theme` | `light` \| `dark` \| `system` | Server can render the first paint; device memory for visitors |
| Account preference (signed in) | API `GET/PUT /api/theme-preference` | `light` \| `dark` \| `system` | Cross-device |
| Device browser | `prefers-color-scheme` | n/a | Resolves `system` |

Precedence at load: account preference (when signed in and reachable) → cookie → `system`. An unrecognized value at any level is treated as `system`. When the account value differs from the cookie, the account value wins and the cookie is rewritten.

## 3. Page-load behavior

1. `App.razor` reads `tp-theme`. For `light`/`dark` it renders `data-theme-mode` and `data-bs-theme` with that value. For `system` or no cookie it renders `data-theme-mode="system"` and `data-bs-theme="light"`.
2. `js/themeMode.js` runs synchronously in `<head>` before any stylesheet. It resolves `system` with `matchMedia`, sets `data-bs-theme`, and updates `<meta name="theme-color">` from the page token before first paint.
3. Tokens already follow `color-scheme`, so the palette is correct even before step 2 completes.
4. After Blazor enhanced navigation the module re-applies the mode (existing `enhancedload` handler retained).

## 4. Live behavior

- While in `system`, a `matchMedia('(prefers-color-scheme: dark)')` change listener updates `data-bs-theme` and `theme-color` without reload.
- A `BroadcastChannel('tp-theme')` message propagates a manual choice to other open tabs.
- Choosing a mode: apply immediately, write the cookie, then (signed in) `PUT` the account preference. A save failure leaves the device choice applied and surfaces an accessible, polite status message.

## 5. Theme control (consumed by 036)

- A single control in the topbar replaces the sun/moon toggle: a three-option group (Light, Dark, System) with `role="radiogroup"`, an accessible name, arrow-key navigation, and each option showing an icon plus a visually-hidden text label.
- The selected option reports `aria-checked`/`checked`; System's title and visually-hidden text say it follows the device setting (it does not announce the resolved appearance).- Save success and failure use a polite live region.

## 6. JavaScript surface (`window.tripPlannerTheme`)

| Member | Behavior |
|---|---|
| `applyInitialTheme(preferred?)` | Resolve from server value, cookie, then `system`; apply |
| `applyTheme(mode, source, persist)` | Apply and optionally persist; `mode` ∈ `light`/`dark`/`system` |
| `getChosenMode()` | Returns chosen mode (`light`/`dark`/`system`) |
| `getResolvedMode()` | Returns applied `light`/`dark` |
| `getBrowserMode()` | Returns device `light`/`dark` |

`getAppliedMode` is retained as an alias of `getResolvedMode` until 039.
