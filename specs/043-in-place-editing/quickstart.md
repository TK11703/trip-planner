# Quickstart: In-Place Editing of Legs and Items

Manual verification once the tasks are done. Sign in with an account that owns a trip with two legs and several items.

## 1. Automated checks

```powershell
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Trips|FullyQualifiedName~Timeline"
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~InPlaceEditFlowTests"
```

## 2. Edit an item (1280px)

1. Open the trip, Details tab, Timeline view, and move to a later day.
2. Click an item: a panel opens on the right and the timeline stays visible.
3. Change the title and save: the panel closes, the timeline is still on the same day, the title is updated, and "Item saved" appears.
4. Press the browser Back button after opening the panel: the panel closes and you stay on the trip.

## 3. Add a leg and an item

1. Select "Add leg", fill the form, and save: the leg appears in the list, table, and timeline.
2. Click an empty slot in the new leg's lane: the item form opens with that leg and time selected.
3. Delete a leg that has items: the dialog states the item count; the result appears without a reload.

## 4. Fallbacks

1. Ctrl or Command click an item: the full edit page opens in a new tab.
2. Resize below 992px and click an item: the full edit page opens as before.
3. Open a copied panel URL in a new tab: the trip loads with the same panel open.

## 5. Keyboard and screen reader

Open the panel with Enter on an item, Tab around (focus stays in the panel), press Escape with a changed field (the leave dialog appears), then discard; focus returns to the item.

## 6. Themes

Repeat steps 2 and 3 in light, dark, and with reduced motion enabled in the operating system.
