# Contract: Inbox Review

**Feature**: `044-inbox-review-efficiency`

## 1. Readiness classification

Derived on the client from `ParsedItemDraftDto` by a pure function `DraftReadiness.Classify(draft, chosenLegId)` in `Features/EmailIngestion/DraftReadiness.cs`. It reuses the existing `CanConfirm` rules from `InboxDrafts.razor` so behavior does not change.

| Group | Rule | Status sentence |
|---|---|---|
| Ready to add | `CanConfirm` is true AND (outcome is Leg OR the chosen or matched candidate leg is set) | "Goes on {trip}, {leg}" (item) or "Will be added to {trip}" (leg) |
| Can add without a leg | Outcome is Item, `CanConfirm` is true, no leg chosen, placement is NoLegCovers | "No leg covers these dates. It will wait in Unassigned." (single add only; excluded from bulk) |
| Needs a choice | Placement is Ambiguous with no leg chosen, OR the trip is unknown for a leg outcome | "Choose where this belongs" or "Choose a trip" |
| Needs details | `StartLocal` is missing, or a time zone, end, route, or mode required for a leg outcome is missing, OR the dates fall outside every editable trip | The missing item named: "Add a start date and time zone", "Add the route", "Dates fall outside your trips" |

The "Can add without a leg" group is shown under Ready to add with a distinct status sentence and a neutral badge; it is never part of bulk confirmation.

Order inside a group: soonest start first, then received time; drafts without a start sort last.

## 2. Card layout

| Region | Content |
|---|---|
| Heading | Title, outcome badge ("Trip leg" or the item type), transport mode badge for travel legs |
| Status | One sentence and an icon (`success` for ready, `info` for choice, `warning` for details) plus text; never color alone |
| Details | Route or location, start and end in the shared format with time zone, confirmation code, extraction confidence |
| Placement | The existing leg selector for ambiguous drafts, labeled "Trip leg" |
| Error | Per-draft refusal in `role="alert"` as today |
| Actions | Labeled buttons "Add to itinerary" (primary), "Edit" (secondary), "Discard" (outline danger); accessible names "Add {title} to itinerary", "Edit {title}", "Discard {title}"; stacked full width under 576px |

Dates use the application's existing display formatting for dates and times; the `MM/dd/yyyy HH:mm` format is removed. Emoji are replaced by `map-pin` and `clock` icons from 041.

## 3. Bulk confirmation

- Button "Add {n} ready items" appears above the Ready group when n is at least 2.
- Summary dialog (042 `ConfirmDialog`, Neutral tone): title "Add {n} items?", a list of "{title} to {trip}, {leg}", confirm "Add {n} items", cancel "Cancel".
- Processing: sequential calls to the existing confirm path, one per draft, with a `CancellationToken` tied to component disposal; progress is announced in a polite live region ("Adding 2 of 5").
- Results: success notice "{n} items added" with "View trips"; if any failed, a warning notice "{m} could not be added" and each failed card keeps its reason; successful drafts leave the list.
- While running: the bulk button, all card actions, and Refresh are disabled.
- Nothing is sent after disposal; items already confirmed stay confirmed.

## 4. Single confirm and discard

- "Add to itinerary" uses the existing confirm sequence (write chosen placement with `UpdateDraftAsync`, then `ConfirmDraftAsync`), extracted unchanged into `DraftConfirmationService` in `Features/EmailIngestion/` so both single and bulk paths share it.
- On success: notice "Added to {trip}" with action "View trip" that navigates to `EntryPageUrls.TripDetails(tripId)`.
- Discard opens the Danger dialog "Discard draft" naming the title; on success notice "Draft discarded".

## 5. Empty and loading states

- Loading: the existing status text with `role="status"`.
- Empty: "No items are waiting for review. Forward a booking confirmation email to your trip inbox to add items." with a link "See processed emails" to `/inbox/history`.
- Load error: existing alert with a Retry button.

## 6. Test hooks

Existing `data-testid` and `data-placement` attributes stay. New: `data-testid="draft-group-ready"`, `draft-group-choice`, `draft-group-details`, `draft-bulk-add`, `draft-bulk-summary`.

## 7. Verification

| Check | Test |
|---|---|
| Classification rules for every placement status and outcome | `DraftReadinessTests` (unit) |
| Confirmation sequence unchanged | `DraftConfirmationServiceTests` (unit, fake API client) |
| Grouping, counts, labels, status sentences | `InboxDraftsTests` (bUnit) |
| Bulk success, partial failure, disposal | `InboxBulkConfirmTests` (bUnit) |
| Discard confirmation | `InboxDraftsTests` |
| Phone layout and overflow | `InboxReviewFlowTests` (Playwright) |
| Axe in both themes with all groups | 039 scan set |
