# Feature Specification: Inbox Review Efficiency

**Feature Branch**: `044-inbox-review-efficiency` (no branch created; selection uses `.specify/feature.json`)

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `041-brand-identity-palette` (icons, tokens), `042-feedback-confirmation-patterns` (notices, Danger dialog)

**Input**: User description: "Reviewing booked items forwarded by email is one icon-only card at a time, with no message when an item is added and no confirmation on discard. Make review fast and clear. Booking is out of scope: the app only accepts booked itinerary items for review and display."

The Inbox lists draft trip items extracted from forwarded booking emails. A traveler reviews each, confirms it into a trip, edits it, or discards it. This feature groups drafts by readiness, labels the actions, adds one-step confirmation for items that are ready, and applies the 042 feedback patterns. No API, extraction, or placement rule changes.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - I can see what needs me and what is ready (Priority: P1)

The Inbox shows drafts in three groups with counts: Ready to add, Needs a choice, and Needs details. Each draft has one plain status sentence instead of a stack of alerts.

**Why this priority**: Today every draft looks the same until read, so a traveler cannot tell which are one click from done.

**Independent Test**: With five drafts (two matched, one ambiguous, one missing a date, one with no covering leg), the page shows groups with counts 2, 1, and 2, and each draft's status sentence names its next step.

**Acceptance Scenarios**:

1. **Given** a draft whose placement is matched, **When** the Inbox loads, **Then** it appears under "Ready to add" with the sentence "Goes on {trip}, {leg}".
2. **Given** a draft with several possible legs, **When** it loads, **Then** it appears under "Needs a choice" with a leg selector and the sentence "Choose where this belongs".
3. **Given** a draft without a start date or time zone, **When** it loads, **Then** it appears under "Needs details" with the sentence naming what is missing and an Edit button.
4. **Given** no drafts, **When** the page loads, **Then** the empty state explains how to forward a confirmation and links to History.

---

### User Story 2 - Confirm with a clear label and a clear result (Priority: P1)

Each draft's actions are labeled buttons: "Add to itinerary", "Edit", and "Discard". After adding, a notice says where it went and offers "View trip".

**Why this priority**: The current icon-only buttons rely on tooltips, and the draft just vanishes after confirm.

**Independent Test**: Add a ready draft; the card leaves the list, and a notice reads "Added to {trip}" with a working "View trip" action.

**Acceptance Scenarios**:

1. **Given** a ready draft, **When** the traveler selects "Add to itinerary", **Then** the draft is confirmed, leaves the list, and a notice names the trip with a "View trip" action.
2. **Given** a draft that cannot be added yet, **When** the card renders, **Then** "Add to itinerary" is disabled and the reason is stated beside it.
3. **Given** the API refuses a confirmation, **When** the result returns, **Then** the reason stays on that card and the draft remains in the list.
4. **Given** a screen reader, **When** the buttons are read, **Then** each has a visible text label and the name includes the draft title.

---

### User Story 3 - Add everything that is ready in one step (Priority: P1)

A button "Add {n} ready items" confirms all drafts in the Ready group after the traveler reviews a short summary listing each item and where it will go. The result reports successes and any that failed.

**Why this priority**: Travelers who forward a whole trip's emails otherwise repeat the same click many times.

**Independent Test**: With three ready drafts, select the bulk button, confirm the summary, and see "3 items added" with the cards gone; with one failing, see "2 items added, 1 could not be added" and the failed card stays with its reason.

**Acceptance Scenarios**:

1. **Given** at least two ready drafts, **When** the page loads, **Then** the bulk button shows the count.
2. **Given** the bulk button is selected, **When** the summary dialog opens, **Then** it lists each item with its destination and has "Add {n} items" and "Cancel".
3. **Given** the traveler confirms, **When** processing runs, **Then** items are confirmed one at a time, progress is announced, and the button and cards are disabled until it finishes.
4. **Given** some items fail, **When** processing completes, **Then** a warning notice lists the count that failed, and each failed card keeps its reason.
5. **Given** the traveler navigates away mid-run, **When** the page is disposed, **Then** no further confirmations are sent and already confirmed items remain confirmed.

---

### User Story 4 - Discarding asks first (Priority: P2)

Discard uses the 042 Danger dialog naming the draft, and a notice confirms it.

**Why this priority**: Discard is permanent and was the only destructive action with no prompt.

**Independent Test**: Select Discard; the dialog names the draft; Cancel leaves it; confirming removes it with a notice.

**Acceptance Scenarios**:

1. **Given** Discard is selected, **When** the dialog opens, **Then** it names the draft and focus starts on Cancel.
2. **Given** the traveler confirms, **When** the request succeeds, **Then** the draft disappears and "Draft discarded" appears.

---

### User Story 5 - Compact, consistent, and phone friendly (Priority: P2)

Draft cards use the same date format as the rest of the app, line icons instead of emoji, and a layout that stacks cleanly on phones with the action buttons below the details.

**Why this priority**: The cards currently use a different date format and emoji, and the right-hand icon column squeezes the details on small screens.

**Independent Test**: At 360px, a card shows title, status, details, then three labeled buttons without horizontal scrolling; dates read like "Sep 14, 2026, 9:00 AM EDT".

**Acceptance Scenarios**:

1. **Given** any card, **When** it shows a start and end, **Then** dates use the app's shared date and time format with the time zone.
2. **Given** a 320px viewport, **When** the page renders, **Then** no horizontal scrolling occurs and each button is at least 44px high.

---

### Edge Cases

- A draft changes server-side while the page is open: the next action refreshes the list and shows the updated state or a clear refusal.
- Bulk with a single ready draft: the bulk button is hidden; the single "Add to itinerary" suffices.
- A draft becomes ready after the traveler chooses a leg in "Needs a choice": it moves to Ready on the next render.
- Leg-outcome drafts (new trip legs) with no trip chosen appear under "Needs a choice" with the Edit button naming "Choose a trip".
- Duplicate drafts for the same booking: shown separately as today; de-duplication is out of scope.
- Reduced motion: moving cards between groups does not animate.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Inbox MUST group drafts into Ready to add, Needs a choice, and Needs details using the rules in `contracts/inbox-review.md`, with counts in each group heading.
- **FR-002**: Each draft MUST show one status sentence that states its next step.
- **FR-003**: Each draft MUST have labeled buttons for Add to itinerary, Edit, and Discard whose accessible names include the draft title.
- **FR-004**: Confirming a draft MUST raise a 042 notice naming the trip with a "View trip" action.
- **FR-005**: The page MUST offer "Add {n} ready items" when two or more drafts are ready, with a summary dialog and sequential confirmation.
- **FR-006**: Bulk confirmation MUST report successes and failures, keep failed drafts with their reasons, and stop sending when the page is disposed.
- **FR-007**: Discard MUST use the 042 Danger dialog and raise a notice.
- **FR-008**: Cards MUST use the shared date and time format and icon-set icons, and MUST not use emoji.
- **FR-009**: Cards MUST stack on narrow viewports with at least 44px action targets and no horizontal overflow.
- **FR-010**: Existing placement logic, confirmation requests, field validation, and API calls MUST be unchanged; grouping is derived on the client from existing draft data.
- **FR-011**: The empty state MUST link to History and explain forwarding.
- **FR-012**: All new UI MUST use tokens, meet WCAG 2.2 AA in both themes, and announce progress and results.

### Key Entities

- **Parsed item draft**: Existing record from email extraction with outcome, placement, and details; unchanged.
- **Readiness group**: A derived classification (Ready, NeedsChoice, NeedsDetails); never stored.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Adding N matched drafts takes 2 clicks (bulk button and confirm) instead of N.
- **SC-002**: A traveler can name the next step for every draft without opening it (status sentence present on 100% of cards).
- **SC-003**: Discard never fires without confirmation (test).
- **SC-004**: No emoji, no `MM/dd/yyyy` format, and no icon-only action buttons remain on the Inbox page.
- **SC-005**: Axe scans of the Inbox with drafts in all three groups pass in both themes at 1280px and 360px.
- **SC-006**: No horizontal overflow at 320px (E2E).

## Assumptions

- Grouping uses existing fields: outcome, placement status, trip and leg ids, start, end, time zones, and the existing `CanConfirm` rules.
- Bulk confirmation calls the existing per-draft confirm endpoint sequentially; no batch endpoint is added.
- Undo is not offered; confirmed items can be edited or deleted from the trip like any item.
- History remains a separate page; only a link and copy are added.
- Booking, payment, and provider integration remain out of scope.
