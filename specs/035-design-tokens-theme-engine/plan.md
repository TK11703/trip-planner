# Implementation Plan: Design Tokens and Theme Engine

**Feature**: `035-design-tokens-theme-engine` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md)

**Working branch**: `main` (selection uses `.specify/feature.json`; no branch created)

**Input**: Feature specification plus approved decisions: refine the teal brand, add `system` as a saved mode, system-UI font.

## Summary

Introduce a single token file (`tokens.css`) that defines the Atlas Day and Atlas Night palettes and all non-color design tokens, a one-place Bootstrap bridge, and a base stylesheet. Replace the starter template stylesheet and every raw color literal with tokens. Rebuild theme selection as Light/Dark/System: CSS resolves System via `color-scheme` and `light-dark()`; a small head script handles Bootstrap's `data-bs-theme`, live OS changes, and cross-tab sync; the account preference gains `system` through an additive contract change and a forward-only migration. Palette values and contrast evidence live in [contracts/color-palettes.md](contracts/color-palettes.md) and are verified by tests.

See [research](research.md), [data model](data-model.md), [token contract](contracts/design-tokens.md), [palettes](contracts/color-palettes.md), [theme mode contract](contracts/theme-mode.md), [API contract](contracts/theme-preference-api.md), and [validation guide](quickstart.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS (modern evergreen, `light-dark()`, `color-mix()`); vanilla JS module.

**Primary Dependencies**: Existing Blazor (static SSR plus InteractiveServer islands), Bootstrap 5.3.3 vendored CSS, ASP.NET Core Minimal API, Dapper/Npgsql. No new runtime packages.

**Storage**: Existing PostgreSQL `theme_preferences`; one CHECK-constraint migration. Cookie `tp-theme`.

**Testing**: xUnit, bUnit, Playwright (existing). Real PostgreSQL Testcontainers for the constraint and repository. No new test packages in this feature.

**Target Platform**: Evergreen desktop and mobile browsers (Chrome/Edge 123+, Safari 17.5+, Firefox 120+).

**Project Type**: Existing multi-project Blazor web application with Minimal API and PostgreSQL.

**Performance Goals**: No additional blocking request; the head script stays synchronous and under 3 KB; no layout shift from theme application.

**Constraints**: No flash of wrong theme; no behavior change to routes or data; secrets/identity rules unchanged (identity from claims; PUT carries only the mode); additive API only; migration forward-only and safe for existing rows.

**Scale/Scope**: 1 new token file, 2 new support stylesheets, 1 deleted stylesheet, about 22 scoped stylesheets and about 68 Razor files scanned; 1 migration; 1 enum value; 1 control rebuilt.

## Constitution Check

| Principle / gate | Pre-research | Post-design | Evidence |
|---|---|---|---|
| I. Trip planning domain | PASS | PASS | No domain change |
| II. .NET / Blazor / Aspire | PASS | PASS | No stack change |
| III. Minimal API vertical slices | PASS | PASS | Existing ThemePreferences slice widened |
| IV. PostgreSQL / Dapper | PASS | PASS | New schema script; parameterized Dapper unchanged; no ORM |
| V. Container readiness | PASS | PASS | No new service or secret |
| VI. Design tokens and theming | PASS | PASS | This feature establishes it |
| VII. Accessibility | PASS | PASS | Contrast data tests; accessible three-option control |
| VIII. Bootstrap usage | PASS | PASS | Variable-only bridge; vendor files untouched |
| IX. Visual language | PASS | PASS | Radius/spacing/type/motion tokens defined; applied in 036-038 |
| Project instructions | PASS | PASS | Claims-derived identity, cancellation tokens, tests for behavior change |

These are planning gates, not executed results. No violations; Complexity Tracking is empty.

## Project Structure

### Documentation (this feature)

```text
specs/035-design-tokens-theme-engine/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── tasks.md
└── contracts/
    ├── color-palettes.md
    ├── design-tokens.md
    ├── theme-mode.md
    └── theme-preference-api.md
```

### Source Code (implementation targets)

```text
src/TripPlanner.Contracts/Theme/ThemeMode.cs                     # + System
src/TripPlanner.Api/Features/ThemePreferences/                    # validator accepts System (no logic change expected)
src/TripPlanner.Database/
  Scripts/Schema/029_theme_preference_system.sql                  # widen CHECK
  ThemePreferences/ThemePreferenceRepository.cs                   # map 'system'
src/TripPlanner.Web/
  Components/App.razor                                            # load order, attributes, meta
  Components/Layout/ThemeSelector.razor(.css)                     # three-option control
  Features/Theme/{ThemeMode,ThemeStateService,AccountThemeInitializer,ThemePreferenceApiClient}.cs
  wwwroot/css/{tokens,bootstrap-bridge,base,app}.css
  wwwroot/js/themeMode.js
  wwwroot/app.css                                                 # deleted
  Components/**/*.razor.css, *.razor                              # literals -> tokens
tests/
  TripPlanner.Web.Tests/Theme/
  TripPlanner.Api.Tests/ThemePreferences/
  TripPlanner.Database.Tests/ThemePreferences/
  TripPlanner.E2E.Tests/
```

**Structure Decision**: Presentation changes stay in `TripPlanner.Web`; the only cross-project changes are the enum value (Contracts), the constraint and mapping (Database), and the validator/endpoint pass-through (Api). Dependency direction is unchanged: Web → Contracts; Api → Database/Contracts; Database → Contracts.

## Phases

- **Phase 0 Research**: complete (see research.md).
- **Phase 1 Design**: complete (contracts, data model, quickstart).
- **Phase 2**: tasks in [tasks.md](tasks.md).

## Rollout and risk

- Deploy order: database migration and API first, then Web (so Web never sends `system` to an API that rejects it).
- The visual change is intentional but limited to the refined palette; layout and components are changed in 036-038, so screenshots between 035 and 036 may show mixed old/new chrome. The legacy-alias table in the token contract prevents breakage.
- Highest risk is a missed raw literal; the literal scan test (T023) blocks merge.
