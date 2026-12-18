# Validation Guide: Accessibility and Quality Gates

**Feature**: `039-accessibility-quality-gates`

## Non-browser checks (always available)

```powershell
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"
```

Covers: raw color literals, palette contrast, palette-document sync, Bootstrap bridge, `!important`, legacy aliases, radius and shadow scales.

## Browser checks (need an app under test)

Start the app (Aspire AppHost), set the app URL variable read by `tests/TripPlanner.E2E.Tests/Infrastructure/E2EEnvironment.cs`, then:

```powershell
dotnet test tests/TripPlanner.E2E.Tests --filter "Accessibility|ReducedMotion|ForcedColors|Reflow|KeyboardFlow|BrandConsistency"
```

Without the URL these report skipped, not passed.

## Deliberate-regression drill (SC-002)

1. Set `--tp-muted` Day to `#999999`: contrast test fails naming the pair.
2. Remove an icon-only button's `aria-label`: accessibility scan fails naming the element.
3. Add `color: #123456;` to a stylesheet: literal scan fails with file and line.
4. Add `!important` without a comment: `ImportantUsageTests` fails.
5. Add `border-radius: 7px`: `DesignScaleAuditTests` fails.

Revert each change after observing the failure.

## PR checklist

- [ ] Web theme tests pass
- [ ] Browser checks ran locally (or the PR states they were skipped and why)
- [ ] Screenshots attached for any visual change
