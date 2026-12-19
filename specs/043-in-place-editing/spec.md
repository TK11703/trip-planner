# Feature Specification: In-Place Editing of Legs and Items

**Feature Branch**: `043-in-place-editing` (no branch created; selection uses `.specify/feature.json`)

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `041-brand-identity-palette` (tokens), `042-feedback-confirmation-patterns` (notices, dialog shell, leave guard)

**Input**: User description: "Every itinerary edit is a full-page round trip. A user can complete an itinerary edit without leaving the planning view. Keep existing functionality. Booking is out of scope."

Today the timeline, table, and leg list all link to separate edit pages and return by URL. This feature opens the existing leg and item forms in a side panel on the trip page for wide screens. The full-page entry routes remain as deep links and as the experience on narrow screens. No API, validation rule, or stored data changes.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Edit an item without leaving the trip (Priority: P1)

A traveler selects an item in the timeline or table. A panel slides in beside the itinerary with the existing item form. They change a time, save, and the panel closes with the timeline and table already showing the change.

**Why this priority**: Editing is the most common action after creating, and today it costs two page transitions each time.

**Independent Test**: On a wide screen, click an item, change its title, and save; the trip page never fully navigates away and shows the new title and an "Item saved" notice.

**Acceptance Scenarios**:

1. **Given** a trip with items on a wide screen, **When** the traveler selects an item in either view, **Then** a panel opens with the item form populated and the itinerary stays visible behind it.
2. **Given** the panel is open, **When** the traveler saves valid changes, **Then** the panel closes, the itinerary reflects the change, and a success notice appears.
3. **Given** the panel is open, **When** validation fails, **Then** errors show beside the fields exactly as on the full page and the panel stays open with the entered data.
4. **Given** the panel is open and the form is changed, **When** the traveler presses Escape or Close, **Then** the "Leave without saving?" dialog from 042 appears before anything is discarded.
5. **Given** the panel is open, **When** the traveler deletes the item, **Then** the Danger confirmation dialog appears over the panel, and on success the panel closes and the item is gone from both views.

---

### User Story 2 - Edit or add a leg in place (Priority: P1)

From the leg list, the timeline lane header, the table, or "Add leg", the traveler opens the existing leg form in the same panel and saves back to the trip page.

**Why this priority**: Legs are the structure of the itinerary and are edited as often as items while building a trip.

**Independent Test**: Click "Add leg", fill the form, save; the new leg appears in the list, table, and timeline without a page change.

**Acceptance Scenarios**:

1. **Given** the trip page, **When** the traveler selects "Add leg" from any entry point, **Then** the leg form opens in the panel with the trip's currency and date range applied.
2. **Given** a leg with items, **When** the traveler deletes it, **Then** the 042 dialog states the affected item count and the result is reflected without a reload.

---

### User Story 3 - Add an item where I am looking (Priority: P1)

From a leg's "Add item" control or a timeline slot, the traveler opens the item form already set to that leg and time.

**Why this priority**: The timeline already knows the leg and slot; making the traveler re-enter them wastes the context.

**Independent Test**: Click an empty slot in a leg lane; the panel opens with that leg and start time prefilled.

**Acceptance Scenarios**:

1. **Given** a timeline slot, **When** it is selected, **Then** the item form opens with the leg and start time from the slot.
2. **Given** a leg's "Add item" control, **When** it is selected, **Then** the form opens with the leg selected and the leg's start as the default time.

---

### User Story 4 - I keep my place (Priority: P2)

Opening and closing the panel keeps the selected tab, the table or timeline view, the visible date, and the scroll position, and returns focus to the item or control that opened it. The browser Back button closes the panel.

**Why this priority**: Losing position after each edit is the main complaint about full-page editing.

**Independent Test**: In the timeline on day 5, edit an item and save; the timeline is still on day 5 and focus is on the edited item.

**Acceptance Scenarios**:

1. **Given** the timeline on a later date, **When** the panel closes after a save, **Then** the date, tab, and view are unchanged.
2. **Given** the panel is open, **When** the traveler presses the browser Back button, **Then** the panel closes and the trip page stays.
3. **Given** a shared link to the panel URL, **When** it is opened, **Then** the trip page loads with the same panel open.

---

### User Story 5 - Phones and keyboards still work (Priority: P2)

On narrow screens the same actions open the existing full pages, and links still open full pages with modified clicks. The panel is fully keyboard and screen-reader operable.

**Why this priority**: Mobile entry pages (031) are built for phones, and accessibility is a constitutional requirement.

**Independent Test**: At 390px, selecting an item opens the full entry page as today; at 1280px with a keyboard, the panel opens, traps focus, and closes on Escape.

**Acceptance Scenarios**:

1. **Given** a viewport under 992px, **When** the traveler selects an item, **Then** the existing full-page entry route opens.
2. **Given** a wide viewport, **When** the traveler uses Ctrl or Command click or the middle button on an item, **Then** the full page opens in a new tab.
3. **Given** the panel, **When** it opens, **Then** focus moves to its heading, stays inside it, and returns to the opener on close.

---

### Edge Cases

- The trip is deleted or access is removed in another tab while the panel is open: the panel shows the existing "unavailable" state with a link back to Trips.
- A read-only viewer sees no edit links and no panel (unchanged `CanEdit` behavior).
- Opening a second item while a dirty panel is open asks the leave question first.
- Resizing from wide to narrow with the panel open keeps the data and redirects to the full page with the same record.
- A collaborator edit made elsewhere does not refresh the open panel; saving applies the existing server validation.
- Very long forms scroll inside the panel; the header and the save bar stay visible.
- The Map tab's place suggestions and favorites picker keep working inside the panel.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: On viewports 992px and wider, selecting an item, a leg, "Add item", "Add leg", or a timeline slot MUST open the existing form in a panel on the trip page instead of navigating.
- **FR-002**: On narrower viewports, and for modified clicks, those controls MUST behave as today and navigate to the existing entry routes.
- **FR-003**: The panel MUST reuse `TripLegForm` and `TrackedItemForm` unchanged in behavior, validation, and API calls.
- **FR-004**: After a successful save or delete, the panel MUST close, the trip data and both itinerary views MUST refresh, and a success notice from 042 MUST appear.
- **FR-005**: The panel state MUST be reflected in the URL so Back closes it and the URL reopens it, per `contracts/editor-panel.md`.
- **FR-006**: Tab, view, visible date, and scroll position MUST be preserved across open, save, and close.
- **FR-007**: Closing a dirty panel MUST ask through the 042 leave dialog.
- **FR-008**: The panel MUST trap focus, expose a named dialog, close on Escape, and return focus to the opener or, after a save, to the edited element.
- **FR-009**: The full-page entry routes, their breadcrumbs, and their return behavior MUST be unchanged.
- **FR-010**: Read-only viewers MUST NOT see edit controls, and the panel MUST not open for them, even by URL.
- **FR-011**: Panel styling MUST use tokens only, honor reduced motion, and work in forced-colors mode and both themes.
- **FR-012**: Authorization, ownership checks, and API contracts MUST be unchanged.

### Key Entities

- **Editor panel state**: Which record is open (leg or item, new or existing) plus prefill (leg id, start time); lives in the URL and the trip page component, not in storage.
- **Trip, leg, item**: Unchanged.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Editing an existing item or leg takes 0 page navigations (down from 2) on wide screens.
- **SC-002**: Building a trip with one leg and one item after creating it takes 0 navigations away from the trip page (down from about 4).
- **SC-003**: Tab, view, date, and scroll are identical before opening and after saving in an E2E test.
- **SC-004**: Axe scans with the panel open report no violations in both themes at 1280px.
- **SC-005**: All existing entry-page tests pass unchanged.
- **SC-006**: Keyboard-only users can open, complete, save, and close the panel (E2E).

## Assumptions

- The 992px breakpoint matches the existing sidebar breakpoint.
- The panel is a right-anchored sheet built on the 042 dialog shell, extended here with a `Panel` presentation (research D1).
- The trip page already holds the trip detail; it is refreshed with the existing `GetDetailAsync` after a change.
- The timeline gains a public refresh method; its data call is the existing `GetTimelineAsync`.
- Item color preferences are loaded once per trip page visit with the existing profile call.
- Creating a trip and editing trip fields stay on their full pages; only legs and items move into the panel.
