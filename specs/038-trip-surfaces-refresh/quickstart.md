# Validation Guide: Trip Surfaces Refresh

**Feature**: `038-trip-surfaces-refresh`

## Automated

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests --filter "Timeline|Trips|Pages"
dotnet test tests/TripPlanner.E2E.Tests --filter "Timeline|TripTable|TripMap|TripLocationMap|FirstImpression|PrintTrip"
```

## Manual (light, dark, System)

1. **Timeline**: add items in all 16 colors; titles readable; edge and icon identify color; hover and focus show a border or ring (no brightening); an item outside its leg shows the dashed outline and the extra cue.
2. **Trips and details**: cards, summary, tabs, toggle, and updates feed look consistent; category shows an icon and label.
3. **Table on phone**: at 360px the itinerary reads as labeled blocks with no sideways scroll; at 1280px it is a table; test with a screen reader.
4. **Maps**: dark mode shows a dark base map with visible markers and readable popups and attribution; switching theme updates without reload.
5. **Home**: hero text readable; buttons consistent; tips and empty states use shared surfaces.
6. **Print**: print preview of a trip is unchanged (light, ink-friendly) in both themes.

## Before/after

Attach T001 and T026 screenshots to the PR.
