# Validation Guide: App Shell Refresh

**Feature**: `036-app-shell-refresh`

## Automated

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests --filter "Navigation|Theme"
dotnet test tests/TripPlanner.E2E.Tests --filter "Sidebar|Accessibility"
```

## Manual

1. Signed in, light mode: sidebar is a neutral panel, active item has a soft teal fill and teal edge, no navy or purple. Repeat in dark and System.
2. Collapse the sidebar: active state still visible on the icon rail; tooltips and accessible names present.
3. Tab from a fresh load: skip link appears first; Enter lands on the page title; focus rings are visible on every shell control.
4. Topbar: no search box; New Trip, Inbox, Notifications, theme control, Sign out; signed out shows toggle, theme control, Sign in.
5. Resize to 360px and 320px: no horizontal scrolling; drawer opens with scrim; Escape closes and restores focus.
6. Zoom to 200%: topbar actions remain reachable.
7. Enable forced colors: active destination and focus remain visible.
8. Print a trip: chrome hidden.

## Before/after

Attach screenshots to the PR: expanded, collapsed, drawer, in both themes.
