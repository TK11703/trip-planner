# Implementation Plan: Accessibility and Quality Gates

**Feature**: `039-accessibility-quality-gates` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `035`-`038`

**Working branch**: `039-accessibility-quality-gates` (stacked on `038-trip-surfaces-refresh`)

## Summary

Add a shared accessibility scan helper to the E2E project, run it over the key screens across themes and viewports, add condition emulation tests (reduced motion, forced colors, 320px, keyboard, target size), extend the 035 literal scan with `!important`, radius, shadow, and alias audits, delete the legacy aliases, add a pull-request workflow for the non-browser checks, and publish a design-system guide. No product code changes beyond fixing violations the scans expose.

## Technical Context

**Language/Version**: C# 14 / .NET 10; PowerShell/YAML for the workflow.

**Primary Dependencies**: Existing xUnit, bUnit, Microsoft.Playwright 1.66.0. **New (test-only)**: `Deque.AxeCore.Playwright` added to `Directory.Packages.props` and `tests/TripPlanner.E2E.Tests/TripPlanner.E2E.Tests.csproj`; justification: only maintained way to run axe-core from Playwright .NET; alternative of hand-injecting `axe.min.js` needs a vendored file and manual result mapping.

**Storage**: None. **Testing**: E2E tests run only when an app URL is configured (`AppUnderTestFact`); Web tests always run.

**Constraints**: No weakening of existing tests; exclusions centralized; scans run per page/theme/viewport in parallel-safe contexts using the existing `BrowserFixture` and `ColorSchemeEmulation`.

**Scale/Scope**: About 12 screens × 2 themes × 2 viewports = 48 scans; 5 new test classes; 1 workflow; 1 guide.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V | PASS | PASS | No product change; workflow is repository tooling |
| VI Tokens | PASS | PASS | Audits enforce it |
| VII Accessibility | PASS | PASS | This feature implements the automated check required by the principle |
| VIII Bootstrap usage | PASS | PASS | `!important` and vendor-edit audits |
| IX Visual language | PASS | PASS | Radius/shadow audit |
| Design System Constraints (new dependency rule) | PASS | PASS | Test-only dependency recorded here |
| Project instructions | PASS | PASS | Tests added, none removed or weakened |

## Design decisions

1. **Always-on versus opt-in**: Non-browser checks (literals, contrast, doc sync, bridge, alias and `!important` scans) run in a new `ui-quality.yml` on every PR touching `src/TripPlanner.Web/**`, `tests/TripPlanner.Web.Tests/**`, or the palette contract. Browser checks stay opt-in until a workflow can start the Aspire app; the plan records this as a follow-up rather than silently claiming coverage.
2. **Scan helper**: `AccessibilityScanner.RunAsync(page, theme, viewport)` returns violations filtered through `AccessibilityExclusions` (a single JSON or C# list with rule, selector, reason).
3. **Key screens list**: one data file shared by scans and condition tests so coverage cannot drift.
4. **Reduced motion**: assert computed `transition-duration` and `animation-duration` are at most 1ms on cards, nav, and timeline under emulated `reduce`.
5. **Forced colors**: emulate `forced-colors: active`; assert nonzero border widths or outlines on controls, focus ring presence, and active nav indicator via `Highlight`/`ButtonBorder` computed values.
6. **Reflow**: at 320px assert `documentElement.scrollWidth <= clientWidth` for key pages except the timeline route view.
7. **Radius/shadow audit**: collect computed values on key screens and assert membership in the allowed sets from tokens.
8. **Alias removal**: delete the legacy alias block from `tokens.css` only after a repo scan finds no `var(--tp-brand*)`, `--tp-error`, `--tp-selected`, `--tp-secondary-strong`, `--tp-supporting`, `--tp-sky`; keep a test that fails if any reappear.
9. **Guide**: `docs/design/design-system.md` (new, requested deliverable of this feature) with sections for tokens, palettes (link to `specs/035-design-tokens-theme-engine/contracts/color-palettes.md`), theming, Bootstrap rules, components, re-tuning steps, and verification commands.

## Project Structure

### Documentation

```text
specs/039-accessibility-quality-gates/
├── spec.md
├── plan.md
├── quickstart.md
└── tasks.md
```

### Source Code (implementation targets)

```text
Directory.Packages.props                                   # + Deque.AxeCore.Playwright (test-only)
tests/TripPlanner.E2E.Tests/
  TripPlanner.E2E.Tests.csproj
  Infrastructure/{AccessibilityScanner,AccessibilityExclusions,KeyScreens}.cs
  AccessibilityScanTests.cs
  ReducedMotionTests.cs, ForcedColorsTests.cs, ReflowAndTargetSizeTests.cs, KeyboardFlowTests.cs
tests/TripPlanner.Web.Tests/Theme/
  ImportantUsageTests.cs, LegacyAliasTests.cs, DesignScaleAuditTests.cs
.github/workflows/ui-quality.yml                           # new PR workflow
docs/design/design-system.md                               # new guide
src/TripPlanner.Web/wwwroot/css/tokens.css                 # alias block removed
```

**Structure Decision**: Test and tooling only. The only product-file change is deleting aliases (and fixing any exposed violations in the files named by scan results).

## Risks

- Axe reports in third-party Leaflet DOM; scoped exclusions with reasons.
- Authenticated pages need the existing E2E auth helper; confirm helper supports both themes.
- Scans over dynamic content can be flaky; retry once, then fail.
- Browser checks are skipped in CI today; the PR description must say so explicitly to avoid false confidence.
