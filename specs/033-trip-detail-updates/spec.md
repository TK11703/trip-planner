# Feature Specification: Trip Detail Updates

**Feature Branch**: `main` (existing working branch; no branch created)

**Feature Directory**: `specs/033-trip-detail-updates`

**Created**: 2026-10-20

**Status**: Draft

**Input**: User description: "The trip details needs to be able to capture and display up to date information. The information can come from a user or from an automated process."

## Clarifications

### Session 2026-10-20

- Q: What information should be captured? -> A: General updates associated with trips, legs, and items, rather than changes to individual fields. Capture the person/process, date/time, and category. A general note is also a valid update.
- Q: What automated capability belongs in this feature? -> A: Skip automated ingestion. Users accept items proposed by Inbox Planner into their trip; the process does not automatically import them.
- Q: How should automated information overwrite user-entered information? -> A: Skip this concern. Updates are general entries, not automated replacements of itinerary fields.

### Planning refinement 2026-10-20 (updated 2026-10-21)

- The Overview tab will feature a "Latest Trip Updates" card replacing the Legs, Travel Items, and Estimated total summary widgets. Place it in the right column above Sharing, beside Travel Legs. Its entry list is bounded to the available viewport height and scrolls independently, with an integrated trip-note composer below it.
- Remove the "There's more to explore" planning-tip card. Update titles precede their category labels. Notes are plain text, limited to 500 characters, and sanitized to remove control characters except line breaks and tabs.
- The initial categories are **Audit, Leg, Item, Share, and Note**, each with its own color and icon. These supersede the original assumed Note/Status/Change/Alert categories.
- Q: What generates the non-Note categories? -> A: Successful trip, leg, item, and sharing actions generate activity entries automatically; people add Notes.
- Q: Who may add Notes? -> A: Owners and contributors add them; readers can only view. Contributors/readers map to existing collaborator/viewer roles.
- Q: How should height and scrolling behave? -> A: Bound the card to the available viewport height, scroll entries inside it, and keep the note box visible.
- Automatic activity recording is not automatic ingestion. Inbox Planner proposals still require acceptance; an accepted leg or item generates the same activity as a manually created one.
- The refinements below supersede the initial manual category-selection and subject-note assumptions. Manual Notes belong to the trip; automatically generated Leg/Item entries identify their subject. Audit describes successful trip-level changes, not security/access logs.
- User refinement 2026-10-21: place the card above Sharing in the right column, remove the planning-tip filler, append category labels after titles, and cap sanitized plain-text Notes at 500 characters.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Record a General Update or Note (Priority: P1)

A trip owner or collaborator records a general trip Note using the integrated composer at the bottom of Latest Trip Updates. The saved note identifies who recorded it and when, without changing the planned itinerary.

**Why this priority**: Capturing useful information at the correct level is the foundation for keeping trip details current.

**Independent Test**: As an owner and then a collaborator, add a trip Note from Overview. Reopen the trip and verify that the message, Note category, author, and recorded date/time persist while all existing itinerary fields remain unchanged.

**Acceptance Scenarios**:

1. **Given** an owner or collaborator is viewing Overview, **When** they save a message in the integrated note box, **Then** a Note belongs to that trip and displays the authenticated recorder and recorded date/time.
2. **Given** the traveler only wants to leave a general note, **When** they enter a message, **Then** they can save it without selecting a category, itinerary subject, or external source.
3. **Given** a traveler submits an empty or whitespace-only message, **When** they attempt to save, **Then** the system explains the validation failure, preserves their other input, and creates no update.
4. **Given** a traveler records information that differs from the planned itinerary, **When** the Note is saved, **Then** the Note does not itself modify trip, leg, or item fields.

---

### User Story 2 - Read the Latest Information in Context (Priority: P1)

A traveler viewing Overview can read the newest updates across the trip and identify which trip, leg, or item each update concerns. Distinct category labels, colors, and icons help distinguish activity from Notes without relying on color alone.

**Why this priority**: Captured information only helps travelers if it is discoverable, current as of the last successful load, and clearly associated with the right itinerary detail.

**Independent Test**: Populate a trip with all five categories. Open Overview, verify newest-first ordering, subject attribution, right-column placement above Sharing, independently scrolling entries, and the visible composer; save another note and reload to verify it appears.

**Acceptance Scenarios**:

1. **Given** a trip has updates at trip, leg, and item level, **When** a permitted traveler opens its trip details, **Then** they can read a combined newest-first list with each update's subject, category, message, recorder, and recorded date/time.
2. **Given** an update concerns a leg or item, **When** the traveler reads it, **Then** its subject is distinguishable from other itinerary subjects and is navigable only while that subject exists and is accessible.
3. **Given** an update has been successfully saved, **When** the author returns to its update list, **Then** the saved update is visible without requiring them to leave and reopen the trip.
4. **Given** another collaborator saves an update after a traveler loaded the trip, **When** the traveler reloads the updates, **Then** the newly saved update is included.
5. **Given** two updates share the same recorded date/time, **When** the list is loaded repeatedly without new changes, **Then** their relative order remains consistent.
6. **Given** a trip has no updates, **When** its Overview is viewed, **Then** a clear empty state is shown and permitted editors can discover how to add the first Note.
7. **Given** the traveler opens Overview, **When** Latest Trip Updates is rendered, **Then** it occupies the right column above Sharing and the former three summary widgets and planning-tip card are absent, while Travel Legs and Details/Map behavior remain available.
8. **Given** the list exceeds its available height, **When** the traveler scrolls through entries, **Then** the list scrolls vertically inside the card and the note box remains outside that scrolling list.
9. **Given** any supported category is displayed, **When** the traveler reads its entry, **Then** the category has a distinct icon, color, and visible text label in both themes.

---

### User Story 3 - See Activity as the Trip Evolves (Priority: P1)

A traveler sees general activity entries when authorized people create or change the trip, its legs or items, or its sharing. Each entry identifies the actual actor and time. Inbox Planner acceptance produces normal leg/item activity, not an automatic import or a duplicate entry.

**Why this priority**: Automatic activity keeps the Overview useful without requiring people to manually describe every action.

**Independent Test**: Create and edit a trip, create/edit/delete a leg and item, and add/change/remove a share. Verify one matching activity per actual change, correct categories and actors, no entries for failed actions or reads, and a single entry for an accepted Inbox Planner proposal.

**Acceptance Scenarios**:

1. **Given** a traveler successfully creates or changes trip metadata, **When** the action completes, **Then** the trip has an Audit activity identifying the actor and time without exposing security logs.
2. **Given** a traveler successfully creates, changes, or deletes a leg or item, **When** the action completes, **Then** a Leg or Item activity identifies the action and subject, including a readable summary after deletion.
3. **Given** the owner successfully adds, changes, or removes sharing access, **When** the action completes, **Then** a Share activity describes the action without revealing private email addresses or directory identifiers.
4. **Given** an action fails validation or authorization, rolls back, only reads data, or saves no actual change, **When** updates are loaded, **Then** no successful activity is shown for that action.
5. **Given** Inbox Planner proposes an itinerary item or leg, **When** the traveler accepts it, **Then** exactly one normal Item or Leg activity identifies the accepting person and Inbox Planner source; unaccepted proposals and rejected drafts create no trip activity.
6. **Given** activity cannot be saved, **When** an itinerary or sharing mutation is attempted, **Then** neither the change nor its activity is committed.

---

### User Story 4 - Respect Shared Trip Permissions and Recover From Failure (Priority: P2)

Owners and collaborators can contribute updates, while viewers can read them. A traveler receives clear feedback if saving or loading fails, without losing the existing itinerary or being shown a false success.

**Why this priority**: Updates must preserve the same trust and collaboration boundaries as the trip itself.

**Independent Test**: Exercise reading and submission as an owner, collaborator, viewer, unrelated user, and signed-out visitor. Revoke access during entry and simulate a failed save and failed reload to verify denial and recovery behavior.

**Acceptance Scenarios**:

1. **Given** a signed-in viewer can access a shared trip, **When** they view its updates, **Then** they can read them but cannot submit updates.
2. **Given** a signed-out visitor or unrelated user attempts to read or submit an update, **When** access is checked, **Then** no trip content is disclosed and no update is saved.
3. **Given** a collaborator loses edit access while composing, **When** they submit the update, **Then** the current permissions are enforced and the update is not saved.
4. **Given** saving fails while the traveler retains access, **When** the failure is displayed, **Then** the unsaved text remains available for retry and the update is not presented as saved.
5. **Given** reloading updates fails, **When** previously loaded information remains visible, **Then** the failure is clearly indicated and the information is not presented as successfully refreshed.

### Edge Cases

- A trip has no legs or items but still supports trip-level notes.
- An item is not assigned to a leg; its creation, changes, and deletion still generate Item activity.
- A trip is deleted or becomes inaccessible while a Note is being composed; submission fails clearly and creates no orphaned update.
- A user attempts to submit a Note with another actor, category, timestamp, or leg/item identity; the system does not accept those values as authoritative.
- Multiple collaborators submit updates concurrently; each successful submission is retained without replacing another.
- Two updates have identical recorded timestamps; a consistent tie-break preserves ordering.
- Message or subject text contains markup or script-like content; it is displayed as text and cannot execute.
- A workflow label resembles an actor's name; presentation still distinguishes the person from the source.
- A viewer or former collaborator attempts submission outside the visible controls; the same permissions apply.
- An old update remains in the history; its recorded date/time must remain visible rather than implying the information was freshly verified.
- An update is inaccurate; an authorized editor can add a correcting follow-up without silently replacing the original record.
- A deleted leg/item leaves a historical activity summary, not a broken link. Deleting the whole trip removes access to its entire activity.
- An update's subject is renamed; its historical action remains understandable without being rewritten as a new event.
- A long message, zoomed display, small viewport, sidebar toggle, or mobile keyboard changes available space; controls remain reachable and long content does not widen the page.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST allow trip owners and current collaborators to add trip-specific general Notes through the integrated composer in Overview.
- **FR-002**: Every entry MUST belong to exactly one trip. Leg/Item activities MUST also identify the affected subject; manual Notes MUST be trip-level. Cross-trip subject associations MUST be rejected.
- **FR-003**: Each entry MUST have nonblank text and exactly one category from Audit, Leg, Item, Share, or Note. Manual submissions MUST always be Note; other categories MUST be generated from successful actions.
- **FR-004**: The system MUST record the authenticated person who submitted the update and the actual submission date/time. The recorder and recorded time MUST NOT be replaceable by user-supplied source attribution.
- **FR-005**: Generated entries MUST distinguish the actual actor from a server-established workflow source when relevant, including Inbox Planner acceptance. User text MUST NOT be treated as a verified process identity.
- **FR-006**: The system MUST persist each entry's trip/subject, message, category, actor, recorded date/time, and established workflow source so that they remain available on subsequent authorized visits.
- **FR-007**: Overview MUST provide a combined list of the trip's activity and Notes, including historical Leg/Item actions. Each entry MUST identify its subject when applicable, message, category, actor, recorded date/time, and workflow source when present.
- **FR-008**: Leg/Item activities MUST identify the relevant subject and provide a navigable reference only while the subject exists in the accessible trip. Separate subject-specific composers or update screens are not required.
- **FR-009**: Update lists MUST show newest recorded entries first and use a consistent ordering when recorded times are equal. Displayed dates and times MUST include sufficient time-zone context to identify when an update was recorded.
- **FR-010**: A successful Note submission MUST appear in the submitting traveler's update list. Reloading MUST show the latest successfully recorded entries, with older history reachable through further pages; live push, automatic polling, and external verification are not required.
- **FR-011**: The system MUST allow current owners, collaborators, and viewers to read updates only for trips they can currently view. Only owners and collaborators may submit updates, and permissions MUST be checked at submission time, not only when entry controls are shown.
- **FR-012**: Saving a Note MUST NOT modify itinerary fields. Feed entries MUST be append-only; corrections are additional Notes rather than edits or deletions of earlier entries.
- **FR-013**: Input validation failures and save/load failures MUST be clearly reported without false success. Failed saves MUST preserve the traveler's draft while access remains valid; failed reloads MUST distinguish previously loaded information from a successful refresh.
- **FR-014**: Empty update lists MUST have a clear empty state. Entry controls, categories, source labels, and validation feedback MUST be usable with keyboard navigation and assistive technology on supported desktop and mobile layouts.
- **FR-015**: The system MUST treat messages and source names as untrusted text and MUST NOT execute content supplied within them. Notes MUST be rendered as text, never interpreted as markup.
- **FR-016**: This feature MUST preserve explicit Inbox Planner acceptance and MUST NOT introduce automated ingestion. A successfully accepted leg or item MUST generate exactly one ordinary Leg or Item activity; parsing, proposing, and rejecting drafts MUST NOT generate trip activity.
- **FR-017**: Concurrent successful submissions MUST each be retained as separate updates. Adding one update MUST NOT replace another update or change another subject's history.
- **FR-018**: Entries MUST inherit their trip's current access and lifecycle. Deleted leg/item actions MUST retain a safe historical summary without a live subject link; deleting the trip MUST remove access to all its entries. Entries MUST NOT expose another trip's data through reassignment.
- **FR-019**: The system MUST automatically record one activity per successful actual trip creation/metadata change, leg/item creation/change/deletion, and share addition/access change/removal. Failed actions, access/read logs, unchanged saves, and note submission MUST NOT create an additional non-Note entry.
- **FR-020**: Itinerary/sharing mutations and their corresponding activity MUST commit atomically; a failure MUST NOT leave either a phantom activity or a successful change missing its activity.
- **FR-021**: Overview MUST replace its Legs, Travel Items, and Estimated total summary widgets with a card titled "Latest Trip Updates" that fills the right column above Sharing. The "There's more to explore" planning-tip card MUST be removed; Travel Legs, Sharing, and existing Details/Map capabilities remain available.
- **FR-022**: The card MUST bound the entry list to the available viewport space, scroll overflowing entries vertically, and keep the integrated note composer outside the scrolling list. On very small/zoomed displays, page scrolling MUST preserve access to all controls rather than clipping them.
- **FR-023**: Audit, Leg, Item, Share, and Note MUST each have a distinct color and icon plus a visible category label, supporting both themes and not relying on color alone.
- **FR-024**: New manual Notes MUST be sanitized as plain text, preserve line breaks and tabs, remove other control characters, and be limited to 500 characters after sanitization and trimming. Existing longer Notes MUST remain readable and unchanged. The category label MUST follow the update title.

### Key Entities *(include if feature involves data)*

- **Trip Update**: An append-only Note or generated activity with a trip, category, message, actor, recorded date/time, and optional workflow source.
- **Update Subject**: The trip or historical leg/item involved in an action; a safe descriptive snapshot remains readable after leg/item deletion.
- **Update Category**: One of Audit, Leg, Item, Share, or Note, each with its own label, color, and icon.
- **Actor**: The authenticated person responsible for the action or Note, distinct from the workflow used.
- **Workflow Source**: A server-established origin such as the application or Inbox Planner acceptance; not an arbitrary claimed process identity.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In an acceptance exercise, an owner and a collaborator can each record a general trip Note within 60 seconds, starting from Overview.
- **SC-002**: In every successful save-and-reopen acceptance case, the message, category, correct trip/subject, actor, recorded date/time, and workflow source match the saved entry.
- **SC-003**: Across at least 30 entries spanning all five categories, multiple legs, and multiple items, the combined list shows exactly the eligible entries in stable newest-first order.
- **SC-004**: In all permission acceptance cases, viewers can read but cannot submit, and unrelated users, signed-out visitors, and users with revoked access cannot obtain unauthorized information or save unauthorized updates.
- **SC-005**: In all save-failure and reload-failure acceptance cases, the traveler receives explicit failure feedback, no failed operation appears successful, and an authorized traveler's unsaved message remains available after a failed save.
- **SC-006**: In every Note-submission case itinerary fields remain unchanged. Every successful actual mutation has exactly one matching activity; failed and rolled-back changes have zero, including concurrent and Inbox Planner acceptance cases.
- **SC-007**: A traveler using only a keyboard can add a categorized note and read its subject, recorder, and timestamp on both supported desktop and mobile layouts.
- **SC-008**: At 360px, 768px, and 1440px viewport widths, Latest Trip Updates fills its right-column width without horizontal page overflow; with 30 entries its list scrolls and its composer remains outside that scroll region. At 200% zoom and with the mobile keyboard open, all controls remain reachable.
- **SC-009**: All five categories have distinct icons, colors, and readable text labels in both light and dark themes. The three replaced widgets are absent and Travel Legs, Sharing, Details, and Map remain usable.

## Assumptions

- "Up to date" means showing the latest successfully recorded information when loaded or reloaded. Updates are dated reports, not a guarantee that external conditions have been independently verified.
- This feature adds general activity summaries and trip Notes alongside existing itinerary data. It is not a field-level change log, itinerary editing redesign, or replacement for existing trip, leg, or item notes.
- Audit, Leg, Item, Share, and Note are the fixed initial categories. Audit means successful trip-level activity, not access-denied, failed-validation, directory, or read events. Managing categories, rich text, attachments, notifications, and advanced search are outside scope.
- The recorded date/time is the submission time, not a separately entered occurrence time. Existing application time-zone preferences govern presentation while the absolute recorded instant remains unambiguous.
- Existing trip sharing determines access: owners and collaborators contribute, and viewers read. There is no new update-specific permission model.
- Actor identity and workflow source come from the authenticated action, not the note form. Direct external process submission, scheduling, live information providers, and automated conflict resolution are deferred.
- Inbox Planner continues to propose items/legs for explicit user acceptance. Accepted entities use the normal mutation activity path; no second acceptance-specific entry is needed.
- Update records are append-only for this feature. Corrections can be recorded as follow-up entries; editing, deleting, or moderating individual updates is deferred.
- Leg/item deletion preserves safe action summaries in the trip feed but not live subject links or deleted itinerary records. Trip deletion removes its feed. Cross-trip movement is not introduced.
- Existing trips begin collecting activity when the feature is enabled; historical events are not reconstructed from security logs.
- Latest Trip Updates is placed in the right column above Sharing, beside Travel Legs. The former planning-tip filler is removed.
- Dependencies are existing trip/leg/item identities, authenticated user identity, sharing permissions, and time-zone presentation conventions.
