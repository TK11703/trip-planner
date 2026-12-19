# Contract: Trip Page and Navigation

**Feature**: `045-trip-page-navigation`

## 1. Trip header controls by role

| Control | Owner | Collaborator | Viewer | Behavior |
|---|---|---|---|---|
| Edit trip (labeled primary button) | Yes | Yes | No | `EntryPageUrls.TripEdit` as today |
| Add (dropdown button) | Yes | Yes | No | Items: "Leg", "Item"; with 043 these open the panel on wide screens; otherwise `LegCreate` and `ItemCreate` with the current date and return URL |
| More (dropdown button) | Yes | No | No | Items: "Share trip", "Print trip", then a divider, then "Delete trip" (danger text) |

Rules:

- Each control shows its text label; the icon is decorative and `aria-hidden`.
- The dropdowns use Bootstrap's dropdown with `aria-expanded`; items are real links or buttons with visible text.
- "Delete trip" opens the 042 Danger `ConfirmDialog` ("Delete trip" / "Delete trip").
- Under 576px the three controls wrap to a second row at full width, with at least 44px targets.
- The existing test hooks are kept where the elements remain (`Edit trip`, `Share trip`, `Print trip` labels).

## 2. Removing duplicate adds

| Location | Before | After |
|---|---|---|
| Header | none | Add menu (Leg, Item) |
| Overview, Travel Legs card header | "Add leg" button | Removed; empty state keeps "Add leg" call to action |
| Itinerary (Details) card header | "Add leg" and "Add item" buttons | Removed |
| Timeline footer, lane headers, table leg rows | in-context add controls | Kept |
| Empty trip state | call to action | Kept |

Tab label: `Details` becomes `Itinerary`. `tab=details` remains the query value and `EntryPageUrls.NormalizeTripFragment` and `TripTabHref` are unchanged, so existing links work.

## 3. Trips list scope

- A segmented switch (Bootstrap button group of links) with "My trips" and "Shared with me", `aria-label="Trip access"`, `aria-current="page"` on the active option.
- URL: `/trips?scope=owned|shared` together with `q`, `from`, `to`, `page`, `pageSize` as `EntryPageUrls.TripsList` already builds them.
- Switching scope keeps filters and resets to page 1.
- Replaces the `trip-scope` select in `TripsIndex.razor`.
- `Shared.razor` is replaced by a redirect component for `/shared`: `/shared?page=N&pageSize=M` goes to `/trips?scope=shared&page=N&pageSize=M`.
- `EntryPageUrls.SharedList(...)` returns the new URL so existing callers keep working.
- Empty states are the existing ones for each scope.

## 4. Sidebar inventory (signed in)

| Group | Items in order | Route family for active state |
|---|---|---|
| Plan | New trip (primary link), Trips, Favorites, Currency converter | Trips (also covers `?scope=shared`), Favorites, CurrencyConverter |
| Review | Inbox, Notifications (with unread badge as today) | Inbox, Notifications |
| Help | FAQ, About | Faq, About |
| Account | Profile settings, Sign out | Profile |

Signed-out inventory is unchanged: Explore (Home), Help (FAQ, About), Account (Sign in), keeping its group names.

The `Shared` route family is merged into `Trips`. Collapse, drawer, landmarks, focus behavior, and the badge are unchanged.

## 5. Assigning an unassigned item in place

Where: each row in the Unassigned section of `TripItineraryTable`, and the list inside the unassigned warning on the Itinerary tab.

| Aspect | Contract |
|---|---|
| Control | A select labeled "Leg for {item title}" and a button "Assign" (disabled until a leg is chosen) |
| Eligible legs | `CanContainItems` is true and the leg window covers the item's start; ordered by start |
| No eligible leg | Text "No leg covers this date." and a link "Add a leg" |
| Request | Existing `ITripApiClient.UpdateItemAsync(tripId, itemId, UpdateTrackedItemRequest)` with every field copied from the item and only `TripLegId` changed |
| Success | Reload trip data, notice "Item assigned to {leg}" (042), move the item under the leg |
| Refusal | Show the server message on that row in `role="alert"`; the item stays unassigned |
| Viewer | No selector or button |

Warning wording: "{n} item(s) are not on a trip leg yet. Choose a leg for each below." with tone `warning`; no exclamation marks, no "Immediate".

A `TrackedItemUpdateMapper` (small, pure, unit tested) maps `TrackedItemDto` to `UpdateTrackedItemRequest`; if a field cannot be mapped one-to-one, the task stops and the plan is revisited instead of guessing.

## 6. Test hooks

New: `data-testid="trip-add-menu"`, `trip-more-menu`, `trip-scope-switch`, `unassigned-assign-{itemId}`. Existing hooks on kept elements are unchanged.

## 7. Verification

| Check | Test |
|---|---|
| Header controls per role | `TripHeaderTests` (bUnit) |
| Duplicates removed, empty-state CTA kept, `tab=details` opens Itinerary | `TripDetailsLayoutTests` (bUnit) |
| Scope switch keeps filters; `/shared` redirect keeps paging | `TripsScopeTests` (bUnit) and `SharedRedirectTests` |
| Sidebar inventory, groups, order, active state per family | `SidebarInventoryTests` (updated) |
| Assignment mapping and eligibility | `TrackedItemUpdateMapperTests`, `UnassignedAssignmentTests` |
| Axe on trip, trips, sidebar in both themes | 039 scan set |
