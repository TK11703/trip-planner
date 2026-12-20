# Tasks: Inbox Review Efficiency

**Input**: `specs/044-inbox-review-efficiency/` plus the 042 contract

**Prerequisites**: 041 and 042 complete (icons, notices, `ConfirmDialog`)

**Tests**: Included. The classifier and service are unit tested; the page is covered by bUnit and Playwright.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Run `dotnet build TripPlanner.slnx` and `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~EmailIngestion"`; record the green baseline and the existing `InboxDrafts` test selectors

## Phase 2: Foundational

- [x] T002 [P] Add `tests/TripPlanner.Web.Tests/EmailIngestion/DraftReadinessTests.cs` covering every placement status (Matched, Ambiguous, InsufficientData, NoLegCovers, OutsideTripDates), both outcomes, chosen-leg overrides, and the sort order from `contracts/inbox-review.md` section 1; expect failure until T004
- [x] T003 [P] Add `tests/TripPlanner.Web.Tests/EmailIngestion/DraftConfirmationServiceTests.cs` using a fake `IEmailIngestionApiClient` to pin the existing sequence: placement written only when it differs, confirm called once, per-field refusals returned, no write when nothing changed
- [x] T004 Implement `src/TripPlanner.Web/Features/EmailIngestion/DraftReadiness.cs` (pure function) reusing the `CanConfirm`, `IsTravelLeg`, and placement logic now in `InboxDrafts.razor`
- [x] T005 Extract the confirm sequence from `InboxDrafts.razor` into `Features/EmailIngestion/DraftConfirmationService.cs` unchanged (same requests, same refusal mapping), register it scoped in `Program.cs`, and make `InboxDrafts.razor` call it; confirm the T003 tests and existing Inbox tests pass

## Phase 3: User Story 1 - See what is ready (Priority: P1) MVP

**Goal**: Groups, counts, and status sentences.

**Independent Test**: Five drafts across the groups render with counts 2, 1, 2 and correct sentences.

- [x] T006 [US1] Add `Components/EmailIngestion/DraftReviewCard.razor(.css)` per section 2: heading, status sentence with icon, details, placement selector, per-draft error, tokens only; keep `data-testid` and `data-placement` hooks
- [x] T007 [US1] Rewrite the list in `InboxDrafts.razor` to group by `DraftReadiness`, render group headings with counts (`draft-group-*` test ids), and use the new empty state with the History link
- [x] T008 [P] [US1] Add `tests/TripPlanner.Web.Tests/EmailIngestion/InboxDraftsTests.cs` cases for grouping, counts, status sentences, and the empty state; update selectors in existing tests

**Checkpoint**: The Inbox shows readiness at a glance.

## Phase 4: User Story 2 - Clear confirm and result (Priority: P1)

- [x] T009 [US2] Replace the icon-only buttons with labeled "Add to itinerary", "Edit", and "Discard" buttons whose accessible names include the draft title; show the reason beside a disabled Add
- [x] T010 [US2] On success raise the 042 notice "Added to {trip}" with a "View trip" action to `EntryPageUrls.TripDetails`; keep refusal messages on the card
- [x] T011 [P] [US2] Add bUnit tests for label and name text, the disabled-with-reason state, the notice and its action, and refusal staying on the card

## Phase 5: User Story 3 - Add everything ready (Priority: P1)

- [x] T012 [US3] Implement "Add {n} ready items" (shown at 2 or more eligible drafts), the summary `ConfirmDialog` listing each item and destination, sequential confirmation through `DraftConfirmationService`, a polite progress region, disabled state during the run, and cancellation on disposal
- [x] T013 [P] [US3] Add `tests/TripPlanner.Web.Tests/EmailIngestion/InboxBulkConfirmTests.cs` for all-success, partial failure (failed card keeps its reason, warning notice), exclusion of "no leg covers" drafts, single-eligible hides the button, and disposal stopping further calls

## Phase 6: User Story 4 and 5 - Discard and layout (Priority: P2)

- [x] T014 [US4] Route Discard through the 042 Danger `ConfirmDialog` naming the draft, raise "Draft discarded", and add a test that no discard request is sent without confirmation
- [x] T015 [US5] Replace `MM/dd/yyyy HH:mm` with the application's shared date and time format and time zone, and replace emoji with `map-pin` and `clock` icons (from 041)
- [x] T016 [US5] Stack cards and full-width labeled buttons under 576px with 44px targets and no overflow at 320px; add `tests/TripPlanner.E2E.Tests/InboxReviewFlowTests.cs` for phone layout, bulk flow, and the 039 axe scan in both themes with all three groups present

## Phase 7: Polish

- [x] T017 [P] Update `docs/design/design-system.md` if the card status pattern is reusable; update `quickstart.md` if steps changed
- [x] T018 Run the full Web and E2E suites in light, dark, and System emulation; run `quickstart.md`; attach screenshots of the three groups (desktop and 360px) in both themes to the PR

## Dependencies and order

- T002 and T003 before T004 and T005. T005 before T012.
- US1 before US2 and US3 (card and groups). US3 needs T005 and the 042 dialog.
- T014 needs the 042 dialog. T015 needs 041 icons.
- Polish last.

## MVP

Phases 1, 2, US1, and US2: readiness groups and clear confirm. Add bulk (US3), then Discard confirmation and layout.

## Implementation notes

- T002 and T003 are `DraftReadinessTests` and `DraftConfirmationServiceTests`; T008, T011, T013, and T014 are covered together in `InboxBulkConfirmTests` instead of separate `InboxDraftsTests` and `InboxBulkConfirmTests` files, and the existing `InboxReviewPageTests` selectors were updated.
- Discard already used the 042 Danger dialog and notice before this feature, so T014 only needed the added test that no request is sent without confirmation.
- A draft that already has a trip assigned stays confirmable in every placement status, as before; the classifier only blocks drafts with no trip. A draft with no trip and no covering leg reads "No leg covers these dates. Add a leg, or choose a trip." under Needs a choice.
- The matched sentence is "Goes on {trip}, {leg}"; the leg's date window that the old card printed was dropped to keep one sentence per card.
- Accessible names read "Add to itinerary (title)" instead of the contract's "Add {title} to itinerary" so the visible label stays inside the name (WCAG 2.5.3).
- Checked live at 1280px and 320px with seeded drafts: groups 2, 1, 2 with the right sentences, bulk summary and result, no horizontal overflow at 320px, 44px actions. The seeded rows were removed afterwards.
- T016 and T018: `InboxReviewFlowTests` ran signed in with five seeded drafts (two ready, one needing a choice, two needing details): the 320px layout, 44px actions, the bulk summary and cancel, Discard confirmation, and the axe scans in both themes at 1280px and 360px all pass. The seeded rows were removed afterwards. System emulation and PR screenshots were not done.
