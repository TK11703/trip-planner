# Validation Guide: Core Components Refresh

**Feature**: `037-core-components-refresh`

## Automated

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests
dotnet test tests/TripPlanner.E2E.Tests --filter "Accessibility|BrandConsistency"
```

## Manual (both themes, plus System)

1. **Forms**: open New trip, Item, Profile. Controls show a clear boundary; tab shows the focus ring; submit empty: errors show icon, text, and danger boundary; a screen reader reads the error with the field.
2. **Trip filter**: date placeholders and native pickers are readable in dark mode.
3. **Buttons**: one primary per region; icon-only buttons have tooltips and at least 44px targets; destructive buttons become red only on hover/focus.
4. **Surfaces**: Trips, Favorites, Notifications, FAQ, Profile share radius, border, and shadow; hover lift disappears with reduced motion.
5. **Tables**: itinerary and favorites tables use the sunken header, tabular numbers, and a hover row.
6. **Feedback**: trigger info, success, warning, danger messages; badges (Owner, access levels) legible.
7. **Overlays**: open a modal, a dropdown, the color picker; Escape closes; focus returns.
8. **High contrast**: boundaries remain visible.

## Before/after

Attach screenshots from T001 and T023 to the PR.
