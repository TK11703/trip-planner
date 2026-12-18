# Quickstart: Brand Identity and Coastline Palette

Manual verification once the tasks are done. Start the app with the Aspire AppHost or the Web project.

## 1. Automated checks

```powershell
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme|FullyQualifiedName~Brand"
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~AccessibilityScanTests"
```

Expected: all green; the document-sync test reads `specs/041-brand-identity-palette/contracts/color-palettes.md`.

## 2. Visual pass

1. Open Home in light mode: warm sand page, sea-blue primary buttons with white labels, the route-and-pin mark in the sidebar.
2. Switch to dark under Profile Settings > Appearance: deep navy page, light-blue buttons with dark labels.
3. Choose System and change the operating system setting; the site follows without a reload.
4. Open a trip with items: chips are tinted, the timeline bands follow the blue primary, and no teal or indigo remains.
5. Tab through a form: the focus ring is violet and visible on every control.
6. Open the Inbox: the location and time use line icons, not emoji.
7. Check the browser tab icon in a light and a dark browser theme.
8. Look for coral: it appears only in the mark, route lines, and illustration, never on an error, unread badge, or selection.

## 3. Re-tune check

Change `--tp-muted` Day in `tokens.css` to a lighter gray and run the Theme tests: the contrast test names the failing pair. Revert it.
