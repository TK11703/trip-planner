# Research: In-Place Editing of Legs and Items

**Feature**: `043-in-place-editing` | Source: audit of `src/TripPlanner.Web` on 2026-12-18.

## Baseline (before)

| Measure | Value |
|---|---|
| Edit paths | Timeline leg titles and item chips, the table, and the overview leg list all link to `/trips/{id}/legs/...` and `/trips/{id}/items/...` entry pages with `returnUrl` (`TripTimeline.razor` lines 66, 133, 165; `TripItineraryTable.razor` lines 217, 252; `TripDetails.razor` leg list) |
| Navigations to edit one existing item | 2 (to the form, back to the trip) |
| Navigations to add a leg then an item after creating a trip | about 4 |
| Form reuse | `TripLegForm` and `TrackedItemForm` expose `OnSaved`, `OnCancel`, `OnSubmittingChanged`, and a cascading `EntryNavigationGuard` |
| Trip data | `TripDetails` loads `GetDetailAsync` once per trip id (`_loadedTripId`); tab and view changes are query-only |
| Timeline callbacks | `OnLegSelected`, `OnItemSelected`, `OnLegSlotSelected`, `OnAddLegRequested` already exist but are not used for editing |

## Decisions

### D1 - Side panel on a native dialog

- **Decision**: Reuse the 042 `AppDialog` shell with a `Panel` presentation anchored to the inline-end edge.
- **Why**: The forms are long and include pickers, so they need height; a sheet keeps the itinerary visible and reuses focus trap, Escape, and inert from the native dialog.
- **Alternatives**: Inline row editing in the table (cannot host the favorites picker, place suggestions, and timezone fields cleanly, and does not help the timeline); centered modal (hides the itinerary, no better than a page for long forms); Bootstrap offcanvas (second dialog mechanism and extra JS state).

### D2 - Links upgraded by a delegated handler

- **Decision**: Keep `href` on every control; `tripEditor.js` intercepts plain clicks at 992px and wider and calls a `[JSInvokable]` method.
- **Why**: Keeps open-in-new-tab, copy-link, and the narrow-screen behavior for free, and keeps the full-page routes as the single source of truth.
- **Alternatives**: `@onclick` with `preventDefault` (cannot depend on viewport at click time without a round trip); replace links with buttons (loses link semantics).

### D3 - Panel state in a query parameter

- **Decision**: `edit=item:{id}` and similar values, pushed on open and replaced on save.
- **Why**: Back closes the panel, links reopen it, and nothing is stored.
- **Alternatives**: Component state only (Back would leave the trip; no deep link).

### D4 - Refresh through existing endpoints

- **Decision**: After a save, call `GetDetailAsync` and re-run `GetTimelineAsync` through a new `TripTimeline.ReloadAsync`.
- **Why**: No new API surface and the same data the page already shows.

### D5 - Dirty handling reuses 042

- **Decision**: The panel wraps the form in an `EntryNavigationGuard` and asks through `ConfirmDialog` on Close, Escape, and opening another record.
- **Why**: One mental model for unsaved changes everywhere.

### D6 - Out of scope here

- Creating or editing the trip's own fields (stays on its page); inline assignment of unassigned items (045); inbox drafts (044).

## Open items

None.
