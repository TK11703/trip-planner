# Feature Specification: Trip Page and Navigation Simplification

**Feature Branch**: `045-trip-page-navigation` (no branch created; selection uses `.specify/feature.json`)

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `041-brand-identity-palette` (icons, tokens), `042-feedback-confirmation-patterns` (notices, dialog). Works with `043-in-place-editing` when present: the Add menu opens the panel on wide screens; otherwise it links to the entry pages.

**Input**: User description: "The trip header has four unlabeled icon buttons, 'Add leg' appears in several places, Shared duplicates a scope already on the Trips list, unassigned items need a trip to an edit page each, and the sidebar has eleven items in loosely named groups. Simplify. Booking is out of scope."

This feature reorganizes controls and navigation. It adds no data, endpoint, or rule. Existing routes keep working.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The trip header says what each action does (Priority: P1)

On a trip, the header shows a labeled "Edit trip" button, an "Add" menu (Leg, Item), and a "More" menu with Share, Print, and Delete for the owner. No action is icon-only.

**Why this priority**: Four unlabeled icon buttons make the most important page hard to learn, and "Delete" sits beside "Edit" with no separation.

**Independent Test**: As an owner, the header shows "Edit trip", "Add", and "More"; as a collaborator, "Edit trip" and "Add"; as a viewer, none of these. Delete appears only inside "More".

**Acceptance Scenarios**:

1. **Given** an owner on any tab, **When** the page loads, **Then** the header shows Edit trip, Add, and More with visible text labels.
2. **Given** the Add menu, **When** the traveler selects Leg or Item, **Then** the matching creation experience opens (panel on wide screens if 043 is present, entry page otherwise) with the current date and leg prefilled where known.
3. **Given** the More menu, **When** the owner selects Delete, **Then** the 042 Danger dialog appears.
4. **Given** a collaborator or viewer, **When** the header renders, **Then** controls they cannot use are absent, as today.
5. **Given** a keyboard user, **When** they open a menu, **Then** arrow keys, Enter, and Escape work and focus returns to the menu button on close.

---

### User Story 2 - My trips and shared trips are one list (Priority: P1)

The Trips page offers "My trips" and "Shared with me" as a visible switch. The separate Shared page and sidebar item go away, and old links keep working.

**Why this priority**: The scope already exists as a hidden dropdown on Trips, so Shared duplicates it and adds a navigation item.

**Independent Test**: Open Trips, switch to "Shared with me" and see shared trips with filters intact; open `/shared` and land on the same view.

**Acceptance Scenarios**:

1. **Given** the Trips page, **When** it loads, **Then** a two-option switch shows the current scope and exposes it to assistive technology.
2. **Given** the traveler switches scope, **When** the list reloads, **Then** search and date filters are kept and the URL carries the scope.
3. **Given** a bookmark to `/shared`, **When** it is opened, **Then** the traveler lands on Trips with the shared scope.
4. **Given** the sidebar, **When** it renders, **Then** it has no Shared item and the Trips item is active for both scopes.

---

### User Story 3 - The sidebar is grouped by what I am doing (Priority: P2)

The sidebar has Plan (New trip, Trips, Favorites, Currency converter), Review (Inbox, Notifications), Help (FAQ, About), and Account (Profile settings, Sign out).

**Why this priority**: Inbox sits under Account and Currency converter beside trips, which hides the review flow and misnames the groups.

**Independent Test**: The signed-in sidebar shows four groups with ten items; the route-family active states still work for every page.

**Acceptance Scenarios**:

1. **Given** a signed-in user, **When** the sidebar renders, **Then** groups and items match the contract in order.
2. **Given** a page in any route family, **When** it loads, **Then** its sidebar item is marked current as today.
3. **Given** unread notifications or pending inbox drafts, **When** the sidebar renders, **Then** the notification badge behaves as today and no new data call is added.
4. **Given** a signed-out visitor, **When** the sidebar renders, **Then** it is unchanged.

---

### User Story 4 - I can fix unassigned items on the spot (Priority: P1)

When items are not related to a leg, the table row and the warning list them with a leg selector and an "Assign" button. The warning wording is calm and specific.

**Why this priority**: The warning says "Immediate Action Needed!" and then requires opening each item's edit page.

**Independent Test**: With two unassigned items, choose a leg for one and select Assign; the item moves into that leg, a notice confirms, and the warning count drops to one.

**Acceptance Scenarios**:

1. **Given** an unassigned item, **When** the row renders, **Then** it offers only legs that can hold items and cover its start time.
2. **Given** the traveler selects a leg and Assign, **When** the request succeeds, **Then** the item appears under that leg and a notice reads "Item assigned to {leg}".
3. **Given** no leg covers the item, **When** the row renders, **Then** it says so and offers "Add a leg".
4. **Given** the server refuses the assignment, **When** the result returns, **Then** the reason shows on that row and the item stays unassigned.
5. **Given** a viewer, **When** the table renders, **Then** no selector is shown.

---

### User Story 5 - Trip sections have one clear way in (Priority: P2)

The tab named "Details" is renamed "Itinerary", duplicate "Add leg" and "Add item" buttons in the card headers are removed in favor of the header Add menu and the in-context add controls, and empty states keep their call to action.

**Why this priority**: Two level-nested controls and repeated buttons make travelers hunt for the same action.

**Independent Test**: On every tab there is exactly one trip-level Add control, and per-leg add controls remain inside legs.

**Acceptance Scenarios**:

1. **Given** the trip page, **When** it renders on any tab, **Then** only the header contains trip-level Add leg and Add item controls.
2. **Given** a trip with no legs, **When** the Itinerary or Overview tab renders, **Then** the empty state still offers a labeled "Add leg" call to action.
3. **Given** existing deep links with `tab=details`, **When** they are opened, **Then** they open the Itinerary tab.

---

### Edge Cases

- A viewer-only trip shows no Add, Edit, or More controls but keeps Print if the current rules allow it (owner-only today, so none).
- The shared scope with no trips shows the existing "No trips have been shared with you yet" message.
- Pagination on the shared scope keeps the same page-size and ordering behavior as `/shared` had.
- Redirecting `/shared?page=2&pageSize=12` keeps paging values.
- Menus work with touch, keyboard, and screen readers, and do not clip on small screens.
- A leg that can hold items but ends before the item's start time is not offered for assignment.
- Narrow viewports: header actions wrap into two rows without overflow.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The trip header MUST show visible-text controls only: Edit trip, Add (menu), and More (menu), shown per role as in `contracts/trip-page-and-nav.md`.
- **FR-002**: Delete, Share, and Print MUST live in the More menu for the owner, and Delete MUST use the 042 Danger dialog.
- **FR-003**: Add MUST offer Leg and Item and pass the current date and active leg as defaults where known.
- **FR-004**: The Trips page MUST show a visible scope switch with the options My trips and Shared with me, keep other filters on switch, and carry the scope in the URL.
- **FR-005**: `/shared` MUST redirect to the Trips page with the shared scope, preserving paging parameters; the Shared page content MUST be removed.
- **FR-006**: The sidebar MUST be reorganized into Plan, Review, Help, and Account with the items in the contract; the Shared item MUST be removed; route-family active state, badges, collapse, and drawer behavior MUST be unchanged.
- **FR-007**: Unassigned items MUST offer in-place assignment to an eligible leg with a success notice and an inline refusal reason.
- **FR-008**: The unassigned warning MUST use calm, specific wording and MUST no longer say "Immediate Action Needed!".
- **FR-009**: The tab label "Details" MUST become "Itinerary", and `tab=details` MUST continue to work.
- **FR-010**: Duplicate trip-level Add leg and Add item controls in card headers MUST be removed; in-context add controls inside legs and empty states MUST remain.
- **FR-011**: All new controls MUST be keyboard operable, have accessible names, use tokens, and meet WCAG 2.2 AA in both themes.
- **FR-012**: Authorization, API requests, ownership rules, and data MUST be unchanged; assignment uses the existing update-item call.

### Key Entities

- **Trip list scope**: Owned or Shared; already exists as `TripListScope`.
- **Unassigned item**: A tracked item with no leg; unchanged.
- **Navigation inventory**: The ordered groups and items of the sidebar.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 icon-only trip-level action buttons remain in the trip header.
- **SC-002**: Sidebar items for a signed-in user go from 11 to 10 and groups from 3 to 4, with every item in the group its name implies.
- **SC-003**: Assigning an unassigned item takes 2 interactions (choose leg, Assign) and 0 page navigations (down from 2 navigations).
- **SC-004**: Every previously valid URL (`/shared`, `tab=details`) still resolves to the equivalent view.
- **SC-005**: Axe scans of the trip page, Trips page, and sidebar pass in both themes at 1280px and 360px.
- **SC-006**: Existing route-family active-state tests pass with only the Shared family updated.

## Assumptions

- The Shared route family is merged into Trips for active state.
- Print stays owner-only and Share stays owner-only, matching current behavior.
- The Add menu is a Bootstrap dropdown; Bootstrap's JavaScript is already loaded for the timeline jump menu.
- Inbox pending counts are not added to the sidebar; the badge pattern for notifications is unchanged.
- The view toggle (Table, Timeline) and Map tab keep their behavior.
