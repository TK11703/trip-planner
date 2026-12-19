# Quickstart: Trip Page and Navigation Simplification

Manual verification once the tasks are done. Use an owner account with a trip that has two legs, one unassigned item, and a shared copy for a collaborator and a viewer account.

## 1. Automated checks

```powershell
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Trips|FullyQualifiedName~Navigation"
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~TripPageNavigationFlowTests"
```

## 2. Trip header

1. As the owner, open the trip: the header shows "Edit trip", "Add", and "More" with text labels.
2. Open Add: choose Leg, then Item; each opens the creation experience with the current date applied.
3. Open More: Share trip and Print trip appear, then a divider and Delete trip; Delete opens the confirmation dialog.
4. As a collaborator: only Edit trip and Add appear. As a viewer: none.
5. Use only the keyboard: Enter or Space opens a menu, arrows move, Escape closes, and focus returns to the button.

## 3. Trips and Shared

1. Open Trips: "My trips" and "Shared with me" are a visible switch.
2. Enter a search term, then switch to "Shared with me": the term and dates are kept.
3. Open `/shared` directly: you land on Trips with the shared scope.

## 4. Sidebar

The signed-in sidebar shows Plan (New trip, Trips, Favorites, Currency converter), Review (Inbox, Notifications), Help (FAQ, About), and Account (Profile settings, Sign out). Trips is marked current on both scopes.

## 5. Unassigned items

1. Open the Itinerary tab: the warning reads "1 item is not on a trip leg yet. Choose a leg for each below."
2. Choose a leg in the row and select Assign: the item moves under that leg and "Item assigned to {leg}" appears.
3. For an item whose date no leg covers, the row says "No leg covers this date." with "Add a leg".

## 6. Duplicates and links

Each tab has one trip-level Add control (the header); per-leg adds remain in the timeline and table. Open an old link with `tab=details`: it opens the Itinerary tab.

## 7. Themes and phone

Repeat steps 2 and 5 in light, dark, and at 360px; the header wraps without overflow and targets are at least 44px.
