# Implementation Plan: App Shell Refresh

**Feature**: `036-app-shell-refresh` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `035-design-tokens-theme-engine`

**Working branch**: `036-app-shell-refresh` (stacked on `035-design-tokens-theme-engine`)

## Summary

Restyle the existing shell in place using the 035 tokens. Rewrite `NavMenu.razor.css` and the shell parts of `MainLayout.razor.css` and `EntryPageHeading.razor.css` to consume `--tp-nav-*`, surface, and primary tokens; add a skip link and landmark names; remove the disabled search input; fix the brand mark and notification badge colors; flatten the page background. Markup changes are limited to the skip link, landmark labels, search removal, and the heading strip. Navigation inventory, state, and JavaScript behavior are untouched.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS; existing `sidebarNavigation.js`.

**Primary Dependencies**: Existing Blazor, Bootstrap 5.3.3, tokens from 035. No new packages.

**Storage**: None. **Testing**: bUnit and Playwright (existing). **Target Platform**: Evergreen browsers; 320px and up.

**Performance Goals**: No additional requests or JS; no layout shift when the shell loads.

**Constraints**: Preserve every 032 contract that is not explicitly superseded in the spec; no `!important` added; shell stylesheets contain layout only plus token references; targets at least 44px.

**Scale/Scope**: About 6 files of markup/CSS, 1 script untouched, 4 test files updated, 2 added.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Stack, domain, API, DB, containers | PASS | PASS | No change |
| VI Design tokens | PASS | PASS | Shell consumes tokens only |
| VII Accessibility | PASS | PASS | Skip link, landmarks, focus, 44px targets |
| VIII Bootstrap usage | PASS | PASS | Utilities where possible; no vendor edits |
| IX Visual language | PASS | PASS | Surface-matched sidebar, flat background |
| Project instructions | PASS | PASS | UI behavior tested; Blazor interop modules unchanged |

## Design decisions

1. **Sidebar surface**: `--tp-nav-bg` = sunken surface in both themes; a 1px `--tp-border` divider separates it from the page. Rationale: neutral chrome keeps content primary and removes the foreign navy and purple.
2. **Active destination**: `--tp-nav-active-bg` (primary-soft) plus a 3px `--tp-nav-active-edge` (primary) on the inline-start side, and `font-weight: 600`. Contrast: link on primary-soft 6.46/8.84, edge 5.01/7.25 (see 035 palettes). Forced-colors: the edge becomes `Highlight`.
3. **Identity panel**: raised surface, 1px border, radius md; avatar disc uses primary-soft with the primary icon.
4. **Primary actions**: New Trip and Sign in are `btn btn-primary`-equivalent using bridge variables so hover and active states come from one place.
5. **Skip link**: first child of `MainLayout`, visually hidden until focused, then a primary button; target is the page's `h1` (existing `tabindex="-1"`).
6. **Landmarks**: `<aside aria-label="Application navigation">` retained; `<header aria-label="Application toolbar">` retained; add `id="main-content"` to `<main>`; names remain distinct.
7. **Page header strip**: title `--tp-text-lg` semibold sentence case; strip `min-height` 3rem; breadcrumbs unchanged in order. This replaces the 14px uppercase title and fixed 40px height.
8. **Page background**: `body` uses `--tp-page` only.
9. **Notification badge**: `--tp-danger` fill, `--tp-on-danger` text, pill radius, minimum 1.25rem.
10. **Theme control placement**: the three-option control from 035 lives in the topbar quick actions; in the collapsed or narrow layouts it uses its compact (icon-only) rendering with accessible names.

## Project Structure

### Documentation

```text
specs/036-app-shell-refresh/
├── spec.md
├── plan.md
├── quickstart.md
└── tasks.md
```

No data-model or API contract: there is no persisted data or endpoint change. Contract references: 032 `navigation.md` (preserved) and 035 `design-tokens.md`.

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Components/Layout/MainLayout.razor(.css)          # skip link, main id, flat shell
  Components/Layout/NavMenu.razor(.css)             # search removed, token styling, landmark names
  Components/Layout/ThemeSelector.razor(.css)       # compact rendering in rail/narrow
  Components/Shared/BrandMark.razor                 # on-primary globe
  Components/Shared/EntryPageHeading.razor(.css)    # readable title strip
  Components/Shared/EntryBreadcrumb.razor.css       # token colors, spacing
  wwwroot/css/{app,base}.css                        # remove shell leftovers (body gradient, .brand-mark, .notification-badge)
tests/
  TripPlanner.Web.Tests/Navigation/                 # inventory, landmarks, skip link, no search
  TripPlanner.E2E.Tests/Sidebar*.cs                 # updated geometry and colors
```

**Structure Decision**: Web project only. Dependency direction unchanged.

## Risks

- E2E tests pin the 40px strip height, old colors, and the search placeholder; they are updated in this feature (T017).
- The page-title size change shifts content down a few pixels; verify mobile entry pages (031) have no overflow.
- Removing the search leaves a flexible gap; the topbar start area must remain balanced when the toggle is the only child.
