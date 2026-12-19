# Feature Specification: Feedback and Confirmation Patterns

**Feature Branch**: `042-feedback-confirmation-patterns` (no branch created; selection uses `.specify/feature.json`)

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `035` (tokens, motion), `041-brand-identity-palette` (icons by tone, palette)

**Input**: User description: "Saving gives no confirmation, the leave-page guard is an unstyled browser dialog, delete confirmations are hand-built in seven places, and sharing says it autosaves without showing it. Make feedback and confirmation consistent. Booking is out of scope."

This feature adds one feedback system (transient notices) and one confirmation dialog, and applies them where the audit found gaps. It changes presentation and feedback only; no route, API, or stored data changes.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - I always know my save worked (Priority: P1)

After a traveler saves, creates, or deletes a trip, leg, item, favorite, or inbox draft, a short notice says what happened, for example "Leg saved" or "Item deleted". It is announced to screen readers, goes away on its own for successes, and stays until dismissed for errors.

**Why this priority**: Entry pages navigate back silently after a save, so the traveler must open the result to confirm it. This is the most frequent action in the product.

**Independent Test**: Edit an item and save; the trip page shows "Item saved" and the item reflects the change, without opening it again.

**Acceptance Scenarios**:

1. **Given** a traveler saves an item on the full-page entry route, **When** they return to the trip, **Then** a success notice reads "Item saved" and the notice is announced politely.
2. **Given** a save fails because of the network, **When** the failure is reported, **Then** an error notice stays until dismissed, names what failed, and the form keeps the entered data.
3. **Given** a success notice is showing, **When** the traveler hovers or focuses it, **Then** it does not disappear until the pointer or focus leaves.
4. **Given** several notices, **When** more than three arrive, **Then** the oldest success notices are removed first and errors are never dropped.
5. **Given** reduced-motion preference, **When** a notice appears or leaves, **Then** it does not animate.

---

### User Story 2 - Leaving with unsaved changes asks clearly (Priority: P1)

When a traveler starts to leave a form with unsaved edits, an in-app dialog says "Leave without saving?" and names what will be lost, with "Keep editing" and "Discard changes" choices, instead of the browser's plain confirm box.

**Why this priority**: The browser box cannot be themed, is inconsistent across browsers, and is jarring next to the redesigned interface.

**Independent Test**: Change a field on an item form and click a breadcrumb; the in-app dialog appears, focus is on "Keep editing", Escape keeps the traveler on the page, and "Discard changes" continues the navigation.

**Acceptance Scenarios**:

1. **Given** a dirty form, **When** the traveler follows an in-app link, **Then** the dialog appears and navigation waits for the choice.
2. **Given** the dialog is open, **When** the traveler presses Escape, **Then** it closes and they stay on the page with focus returned to where it was.
3. **Given** a clean form, **When** the traveler leaves, **Then** no dialog appears.
4. **Given** the traveler closes the tab or follows an external link, **When** the form is dirty, **Then** the browser's own prompt still appears, because the page cannot replace it.

---

### User Story 3 - Every destructive action asks the same way (Priority: P2)

Deleting a trip, leg, item, draft, or favorites, and discarding an inbox draft, use one dialog that names the thing, states the consequence, and labels the red button with the action ("Delete leg", not "OK"). Cancel is the default focus.

**Why this priority**: Six hand-built confirmation dialogs differ in wording and behavior, and inbox Discard has no confirmation at all.

**Independent Test**: Trigger each destructive action; each opens the same dialog pattern with its own wording and the focus lands on Cancel.

**Acceptance Scenarios**:

1. **Given** a leg that still has items, **When** the traveler deletes it, **Then** the dialog states how many items would be affected and that the action cannot be undone.
2. **Given** a dialog is open, **When** the traveler presses Tab, **Then** focus stays inside the dialog and the page behind is inert.
3. **Given** a delete request is in progress, **When** the dialog is open, **Then** both buttons are disabled and a busy state is announced.
4. **Given** a delete fails, **When** the server refuses it, **Then** the dialog stays open and shows the reason in an alert.
5. **Given** an inbox draft, **When** the traveler selects Discard, **Then** the same dialog appears first.

---

### User Story 4 - Autosaving and background actions show their state (Priority: P2)

On the sharing page, each change shows "Saving...", then "Saved", or "Couldn't save. Retry". Adding a note and other quick actions use the same notices.

**Why this priority**: The page promises that changes save automatically but gives no visible proof, and failures can be silent.

**Independent Test**: Change a collaborator's access level; the row shows "Saving..." then "Saved" and a screen reader hears the result; with the network off it shows a retry control.

**Acceptance Scenarios**:

1. **Given** a sharing change, **When** the request starts, **Then** the affected row shows a "Saving..." status.
2. **Given** the request succeeds, **When** it completes, **Then** the status reads "Saved" and clears after five seconds.
3. **Given** the request fails, **When** it completes, **Then** the status reads "Couldn't save" with a Retry control and an error notice.

---

### Edge Cases

- A notice raised just before an in-app navigation still appears on the destination page.
- Browser back after a save does not replay the notice.
- Two rapid saves show two distinct notices, not one merged message.
- Forced-colors mode keeps notices and the dialog bordered and readable.
- Very long names in a delete dialog wrap and truncate safely.
- Mobile: notices sit above the safe area and never cover a primary action on 320px screens; the dialog fits within the viewport and scrolls inside itself.
- Signed-out users see no notices from authenticated actions.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST provide a feedback service that queues success, info, warning, and error notices per user session and a host component that renders them in the application layout.
- **FR-002**: Success and info notices MUST auto-dismiss after five seconds unless hovered or focused; warning and error notices MUST persist until dismissed.
- **FR-003**: Notices MUST be announced (`role="status"` for success and info, `role="alert"` for warning and error), show an icon and text (never color alone), and have a visible dismiss control with an accessible name.
- **FR-004**: At most three notices MUST be visible; success and info are dropped first.
- **FR-005**: A notice raised before an in-app navigation MUST be shown on the destination page.
- **FR-006**: Every successful create, update, delete, confirm, and discard of a trip, leg, item, favorite, draft, note, and sharing change MUST raise a success notice naming the object.
- **FR-007**: Every failed mutation that the page cannot show beside a field MUST raise an error notice; field-level validation stays inline.
- **FR-008**: The system MUST provide one confirmation dialog with a title, a message that names the object and consequence, a confirm label with the action, a tone (danger or neutral), a busy state, and an error area.
- **FR-009**: The dialog MUST trap focus, make the page behind inert, close on Escape, put initial focus on the cancel control for danger tone, return focus to the invoking control on close, and never confirm by clicking the backdrop.
- **FR-010**: The six hand-built confirmation dialogs (trip delete, leg delete, item delete, draft delete, favorite delete, favorites bulk delete) MUST be replaced by the shared confirmation dialog, preserving their test hooks; the favorite map modal MUST use the shared dialog shell.
- **FR-011**: The unsaved-changes guard MUST use the shared dialog for in-app navigation and MUST keep the browser prompt for tab close and external navigation.
- **FR-012**: Discarding an inbox draft MUST ask for confirmation.
- **FR-013**: The sharing page MUST show per-change saving, saved, and failed states with a retry.
- **FR-014**: Notices and the dialog MUST use tokens only, honor `prefers-reduced-motion`, work in forced-colors mode, and meet WCAG 2.2 AA in both themes.
- **FR-015**: No browser `alert`, `confirm`, or `prompt` call MAY remain except the unavoidable `beforeunload` prompt.
- **FR-016**: Existing validation, routes, API behavior, and data MUST be unchanged.

### Key Entities

- **Feedback notice**: A transient message with kind, text, optional action, and lifetime; per session, never persisted.
- **Confirmation request**: A title, message, confirm label, tone, and result; never persisted.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of create, update, delete, confirm, and discard actions listed in `contracts/feedback-components.md` section 4 raise a notice, verified by tests.
- **SC-002**: 0 uses of browser `confirm`, `alert`, or `prompt` in application code.
- **SC-003**: 0 hand-built `modal d-block` dialogs remain; all use the shared dialog shell.
- **SC-004**: A keyboard user can open, operate, and dismiss every dialog and notice without a mouse (E2E).
- **SC-005**: Axe scans of a page with a notice and with an open dialog report no violations in both themes.
- **SC-006**: A traveler can tell a save succeeded within one second of returning to the trip page (notice visible on arrival).

## Assumptions

- The feedback service is scoped to the user circuit and lives in the Web project; it holds no server or database state.
- Undo for deletes is out of scope for this feature; delete keeps its confirmation. An undo action slot exists in the notice for later use by 044.
- Native `<dialog>` with a small interop module provides focus trap, Escape, and inert behavior (see research D2).
- Copy for each notice and dialog is listed in the contract and reviewed with the spec.
- The browser `beforeunload` prompt remains for tab close and external navigation.
