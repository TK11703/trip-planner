# Quickstart: Inbox Review Efficiency

Manual verification once the tasks are done. Seed five drafts through the email ingestion test path or fixtures: two with a matched leg, one ambiguous, one without a start date, one with no covering leg.

## 1. Automated checks

```powershell
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~EmailIngestion"
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~InboxReviewFlowTests"
```

## 2. Groups and status

1. Open Inbox: headings show "Ready to add (3)" including the no-leg item, "Needs a choice (1)", and "Needs details (1)", each with a count.
2. Each card has one status sentence naming its next step and labeled buttons.
3. Choose a leg in the ambiguous draft: it moves to Ready on the next render.

## 3. Add

1. Select "Add to itinerary" on a matched draft: it leaves the list and a notice reads "Added to {trip}" with "View trip".
2. Follow "View trip": the item is on the trip.

## 4. Bulk

1. Select "Add 2 ready items": the summary lists each item with its destination.
2. Confirm: progress is announced ("Adding 1 of 2"), then "2 items added". The no-leg draft was not included.
3. Make one draft fail (for example, change its trip's access in another tab) and repeat: the warning notice reports the failure and the card keeps its reason.

## 5. Discard

Select Discard on a draft: the dialog names it and focus starts on Cancel. Cancel keeps it; confirm removes it with "Draft discarded".

## 6. Phone and themes

At 360px each card stacks with full-width buttons and no horizontal scrolling. Repeat in light, dark, and reduced motion.
