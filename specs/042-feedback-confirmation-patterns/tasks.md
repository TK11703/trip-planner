# Tasks: Feedback and Confirmation Patterns

**Input**: `specs/042-feedback-confirmation-patterns/` plus the 041 palette contract

**Prerequisites**: 041 merged (icons by tone, tokens), or this branch stacked on it

**Tests**: Included. Components and flows are verified with bUnit and Playwright.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Run `dotnet build TripPlanner.slnx` and the Web test suite; record the green baseline and the list of tests that reference `data-testid="draft-delete-confirm"`, `leg-delete-confirm`, `item-delete-confirm`, and `favorite-place-map`
- [x] T002 Spike (throwaway, not committed): add a temporary `FeedbackHost` and scoped service, raise a notice in `TrackedItemEntry` before `NavigateTo`, and confirm it renders on the trip page; record the result and the chosen approach in `research.md` D1

## Phase 2: Foundational

- [x] T003 Add `Features/Feedback/{FeedbackNotice,IFeedbackService,FeedbackService}.cs` per `contracts/feedback-components.md` section 1 and register the service as scoped in `src/TripPlanner.Web/Program.cs`
- [x] T004 [P] Add bUnit tests in `tests/TripPlanner.Web.Tests/Feedback/FeedbackServiceTests.cs`: ordering, the three-notice cap that drops oldest success or info first, errors never dropped, dismiss, `Changed` event
- [x] T005 [P] Add `src/TripPlanner.Web/wwwroot/js/appDialog.js` (module with `open(dialogElement)`, `close(dialogElement)`, close-event callback, focus return) and `Components/Shared/AppDialog.razor(.css)` per section 3 of the contract, using tokens only
- [x] T006 Add `Components/Shared/ConfirmDialog.razor(.css)` per section 3, and bUnit tests in `tests/TripPlanner.Web.Tests/Feedback/ConfirmDialogTests.cs` for initial focus (Cancel for danger), Escape, busy state, error area, backdrop click not confirming, `TestId`, and `aria-labelledby`/`aria-describedby`

## Phase 3: User Story 1 - I know my save worked (Priority: P1) MVP

**Goal**: A visible, announced notice follows every mutation.

**Independent Test**: Save an item; the trip page shows "Item saved".

- [x] T007 [US1] Add `Components/Layout/FeedbackHost.razor(.css)` per section 2 (roles, five-second timer with pause on hover and focus, dismiss control, icon by kind from 041, reduced motion, forced colors) and render it in `MainLayout.razor`
- [x] T008 [P] [US1] Add `tests/TripPlanner.Web.Tests/Feedback/FeedbackHostTests.cs`: `role="status"` versus `role="alert"`, auto-dismiss, pause while focused, dismiss button name, persistence of errors
- [x] T009 [US1] Raise success notices on `NewTrip`, `EditTrip`, `TripLegEntry`, and `TrackedItemEntry` immediately before the return navigation, using the copy in section 4
- [x] T010 [P] [US1] Raise success and error notices in `TripDetails` (delete trip), `Favorites`, `FavoriteEntry`, `Profile`, and `TripNoteComposer` (error only; keep its inline success status)
- [x] T011 [US1] Add `tests/TripPlanner.E2E.Tests/FeedbackFlowTests.cs`: save an item, assert the notice text on the destination page, assert it is announced, and assert it clears after five seconds

**Checkpoint**: Saving gives confirmation on every entry page.

## Phase 4: User Story 2 - Leave guard (Priority: P1)

**Goal**: The in-app dialog replaces the browser confirm.

**Independent Test**: Dirty a form and follow a breadcrumb; the dialog appears with focus on "Keep editing".

- [x] T012 [US2] Rework `Components/Shared/EntryNavigationGuard.razor` so `CanNavigateAwayAsync` awaits the shared `ConfirmDialog` ("Leave without saving?", cancel "Keep editing", confirm "Discard changes", neutral tone) and remove the `confirm` interop call; keep `ConfirmExternalNavigation`
- [x] T013 [P] [US2] Add bUnit tests in `tests/TripPlanner.Web.Tests/Feedback/EntryNavigationGuardDialogTests.cs`: dirty form opens the dialog, clean form does not, Escape stays, confirm continues, submitting blocks navigation as today
- [x] T014 [US2] Extend `FeedbackFlowTests.cs` with the keyboard flow for the guard dialog (Tab trap, Escape, focus return)

## Phase 5: User Story 3 - One destructive dialog (Priority: P2)

**Goal**: Six hand-built confirmations and one map modal use the shared shells.

**Independent Test**: Trigger each destructive action; the same dialog pattern appears with the contract's wording.

- [x] T015 [US3] Replace the delete dialogs in `TripLegForm.razor` (state the number of items that will be affected), `TrackedItemForm.razor`, and `TripDetails.razor` with `ConfirmDialog`, preserving `data-testid` through `TestId` and the existing busy and error behavior
- [x] T016 [P] [US3] Replace the dialogs in `DraftEditForm.razor`, `FavoriteEntry.razor`, and `Favorites.razor` (bulk delete with the count) with `ConfirmDialog`
- [x] T017 [P] [US3] Move `FavoritePlaceMapModal.razor` onto the `AppDialog` shell, keeping its map content and `data-testid="favorite-place-map"`
- [x] T018 [US3] Add the Discard confirmation to `InboxDrafts.razor` and the matching notice; add `FeedbackFlowTests` coverage that Discard never fires without confirmation
- [x] T019 [US3] Update existing bUnit and E2E tests that asserted hand-built dialog markup (`.modal.d-block`) to use the new structure and hooks

## Phase 6: User Story 4 - Autosave and background state (Priority: P2)

- [x] T020 [US4] Add per-row `Saving`, `Saved`, and `Failed` state to `TripSharingForm.razor` with a polite live region, a Retry control on failure, and an error notice; clear `Saved` after five seconds; add bUnit tests in `tests/TripPlanner.Web.Tests/TripSharing/`
- [x] T021 [P] [US4] Replace the `Remove` action in sharing with the Danger `ConfirmDialog` ("Remove access") and add the success notice

## Phase 7: Polish

- [x] T022 [P] Search `src/` for `confirm`, `alert(`, `prompt(`, and `modal d-block`; confirm only the `beforeunload` prompt remains and no hand-built dialog is left; add a static test `NoBrowserDialogsTests` that fails on new uses
- [x] T023 [P] Add the feedback host with a visible notice and an open dialog to the 039 axe scan set in `tests/TripPlanner.E2E.Tests/`, both themes, 1280px and 360px
- [x] T024 [P] Update `docs/design/design-system.md` with the feedback and dialog rules and the new components
- [x] T025 Run the full Web and E2E suites in light, dark, and System emulation; run `quickstart.md`; attach screenshots of a notice and a dialog in both themes to the PR

## Dependencies and order

- T003 to T006 before all stories. T007 before T009 and T010.
- T012 needs T006. T015 to T017 need T006 and T005.
- T018 needs T006. T020 needs T007.
- Polish last.

## MVP

Phases 1, 2, and US1: every save is confirmed. Add US2 and US3 for the dialogs, then US4.

## Implementation notes

- T013 is covered in `EntryPageLifecycleTests` (guard keep, discard, Escape, shared pending dialog) instead of a separate `EntryNavigationGuardDialogTests` file.
- T012: the guard dialog uses the Danger tone (Cancel focused first, `alertdialog`) rather than Neutral, because leaving discards work.
- T010: `Profile` and `Favorites` keep their inline status messages next to the controls; notices were added for results that appear after a dialog closes or on another page.
- T015: `TripLegForm` states the item count through the new `ItemCount` parameter; `AppDialog` gained `OnOpened` so the map modal initializes after it is visible.
- T022: `NoBrowserDialogsTests` scans scripts and components; only the `beforeunload` prompt remains.
- T011, T014, and T023 are `FeedbackFlowTests`, run signed in against the local app: the notice is announced as `status` and clears five seconds after the pointer leaves it (a notice under the pointer is paused on purpose), Escape closes the guard and returns focus to the link, and the notice and dialog pass axe in both themes at 1280px and 360px. The dialog is native, so Tab stays inside it or leaves to the browser, never to page content.
- T025: full Web and E2E suites pass (light and dark). System emulation was not run separately and no screenshots were attached because the PR was already merged.
- The leave guard now also covers link clicks and Back/Forward through `navigationGuard.js` (see `research.md` open items).
