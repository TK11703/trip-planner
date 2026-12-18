# Quickstart: Feedback and Confirmation Patterns

Manual verification once the tasks are done. Sign in with a test account that has a trip with a leg and an item.

## 1. Automated checks

```powershell
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Feedback|FullyQualifiedName~TripSharing"
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~FeedbackFlowTests"
```

## 2. Save feedback

1. Open an item, change the title, and save. The trip page shows "Item saved" and it is announced by a screen reader.
2. Wait five seconds: the notice disappears. Repeat and hover over it: it stays while hovered.
3. Turn the network off and save: an error notice stays until dismissed and the form keeps your changes.

## 3. Leave guard

1. Change a field on a leg form and click a breadcrumb: the in-app dialog appears with focus on "Keep editing".
2. Press Escape: you stay and focus returns. Click the breadcrumb again and choose "Discard changes": you leave.
3. Close the tab with unsaved changes: the browser's own prompt appears (expected).

## 4. Destructive actions

1. Delete a leg that has items: the dialog says how many items are affected; focus starts on Cancel; Tab stays inside the dialog.
2. In the Inbox, choose Discard on a draft: the dialog appears first.
3. Delete a trip, an item, a favorite, and several favorites in bulk; each uses the same dialog pattern.

## 5. Sharing

Change a collaborator's access level: the row shows "Saving...", then "Saved". Disconnect the network and repeat: it shows "Couldn't save" with Retry.

## 6. Themes and motion

Repeat steps 2 and 4 in light, dark, and with reduced motion enabled in the operating system; notices and dialogs must not animate in reduced motion, and must stay readable in forced-colors mode.
