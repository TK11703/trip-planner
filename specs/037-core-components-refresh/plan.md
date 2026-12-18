# Implementation Plan: Core Components Refresh

**Feature**: `037-core-components-refresh` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `035-design-tokens-theme-engine`

**Working branch**: `037-core-components-refresh` (stacked on `036-app-shell-refresh`)

## Summary

Express every shared component through the 035 Bootstrap bridge and a small `components.css` of token-based rules, then delete the per-page duplicates in `css/app.css` and scoped CSS. Add a validation-state treatment (icon plus message) and tokenized badge variants. Markup changes are limited to validation icons and message wiring, badge class swaps, and ARIA fixes found by the audit; behavior is untouched.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS; existing Blazor forms (`EditForm`, `ValidationMessage`).

**Primary Dependencies**: Bootstrap 5.3.3, tokens from 035. No new packages.

**Storage**: None. **Testing**: bUnit for markup/ARIA, Playwright for computed styles and focus; token contrast tests from 035.

**Constraints**: Preserve `data-testid`, ids, accessible names, and form behavior; no `!important`; no raw colors (035 scan); targets at least 44px for primary touch actions.

**Scale/Scope**: About 15 forms and pages, 12 shared components, 1 new stylesheet, 1 shared validation helper component.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V | PASS | PASS | No stack, API, DB, or container change |
| VI Tokens | PASS | PASS | All values from tokens |
| VII Accessibility | PASS | PASS | Boundary 3:1, placeholder 4.5:1, validation not color-only, focus visible |
| VIII Bootstrap | PASS | PASS | Variables via bridge; no vendor edits |
| IX Visual language | PASS | PASS | One radius scale, one elevation |
| Project instructions | PASS | PASS | Tests for observable behavior |

## Component inventory and treatment

| Component | Source today | Treatment |
|---|---|---|
| Buttons | `.btn-primary`, `.btn-outline-primary`, `.tp-delete-action`, per-page sizes | Bridge variables only; `.tp-delete-action` retained, tokenized; icon-only `.btn` gets `min-width/height: var(--tp-target-min)` |
| Form controls | `.profile-page .form-control`, `.entry-form-card .form-control`, trips filter | One global rule via bridge; border strong; focus ring from base |
| Validation | `app.css` (starter) `.valid.modified`, `.invalid` | Bootstrap `.is-invalid`/`.is-valid` mapped to tokens plus a `ValidationMessageIcon` partial; Blazor field CSS classes map to the same states |
| Cards | `.card`, `.modern-card`, `.brand-surface`, `.tp-table-card`, `.entry-form-card`, `.trip-card` | One `--bs-card-*` set; `.tp-table-card` and `.entry-form-card` reduce to layout modifiers |
| Table card | `.tp-table-card`, `.tp-card-table`, `tp-itinerary-table` | Header on sunken surface; `--bs-table-*` mapped; `.tp-num` for numerics |
| List group, accordion | Custom variable blocks in `app.css` | Move to bridge |
| Alerts / state message | `.alert-*`, `.state-message*` | Subtle variables mapped; state message becomes an alert variant with the same icon logic |
| Badges | `text-bg-dark`, `text-bg-light`, `.notification-badge`, `badge` | `tp-badge-*` variants (neutral, primary, success, warning, danger, info) |
| Modals | `.modal` custom block, `.tp-modal-*` | Bridge `--bs-modal-*`; keep footer layout classes |
| Dropdowns / option lists | `.dropdown-menu`, `.tp-option-list`, `.tp-place-suggestions`, `.item-color-options` | Shared overlay surface and list tokens; keyboard focus ring |
| Tabs / nav | `.nav-tabs`, `.trip-detail-tabs` | `--bs-nav-tabs-*` mapped; selected uses border plus weight |
| Pagination, progress | Bootstrap defaults | Bridge variables |

## Project Structure

### Documentation

```text
specs/037-core-components-refresh/
├── spec.md
├── plan.md
├── quickstart.md
└── tasks.md
```

No data model or API contract.

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  wwwroot/css/{bootstrap-bridge,components,app}.css       # components.css new; app.css shrinks
  Components/Shared/{StateMessage,ItemColorSelect,ActionIcon}.razor
  Components/Shared/ValidationMessageIcon.razor            # new, small
  Components/**/*Form*.razor, Pages/**/*.razor             # validation wiring, badge class swaps
  Components/**/*.razor.css                                 # remove duplicated control/card rules
tests/
  TripPlanner.Web.Tests/{Shared,Trips,Pages,Theme}/         # markup/ARIA/class assertions
  TripPlanner.E2E.Tests/                                    # computed style and focus checks
```

**Structure Decision**: Web only. One new stylesheet (`components.css`) loaded after `bootstrap-bridge.css`, before `app.css`; added to the load-order list in the 035 token contract.

## Risks

- Many tests assert class names (for example `tp-table-card`); keep class names stable and change rules, not names, unless a task says otherwise.
- Autofill and date-picker theming differ by browser; verify on Chromium and Firefox in dark mode.
- Removing per-page control overrides can change form density; compare screenshots for the three longest forms first (item, draft edit, leg).
