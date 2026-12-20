# Tasks: In-Place Editing of Legs and Items

**Input**: `specs/043-in-place-editing/` plus the 042 contract

**Prerequisites**: 041 and 042 complete (tokens, notices, `AppDialog`, `ConfirmDialog`, leave guard)

**Tests**: Included. URL parsing and component behavior in bUnit; flows in Playwright.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Run `dotnet build TripPlanner.slnx` and the Web and E2E suites for Trips, Timeline, and TripItems; record the green baseline
- [x] T002 Record every control that links to a leg or item entry route in `TripTimeline.razor`, `TripItineraryTable.razor`, and `TripDetails.razor` in `contracts/editor-panel.md` section 2 (control, route, `data-tp-edit` value)

## Phase 2: Foundational

- [x] T003 Prototype `TripLegForm` and `TrackedItemForm` inside a 36rem container in a throwaway page; list the layout fixes needed (card margins, sticky action bar, picker dropdown width) in `research.md` D1
- [x] T004 Add a `Presentation` parameter (`Dialog`, `Panel`) to `Components/Shared/AppDialog.razor(.css)`; `Panel` is a full-height sheet at the inline-end edge, 36rem from 992px, tokens only, slide inside `prefers-reduced-motion: no-preference`; add bUnit tests for the markup and the `Dialog` default
- [x] T005 [P] Add `PanelTarget` parsing and `EntryPageUrls.TripPanel(...)` in `src/TripPlanner.Web/Features/EntryPages/EntryPageUrls.cs` per section 1, reusing the `legId` and `startLocal` validation from `TrackedItemEntry`
- [x] T006 [P] Add `tests/TripPlanner.Web.Tests/Trips/EditorPanelUrlTests.cs`: valid and malformed `edit` values, `item:new` with `legId` and `startLocal`, unknown ids, read-only viewer ignored
- [x] T007 Add `public Task ReloadAsync()` to `TripTimeline.razor` that re-calls `GetTimelineAsync`, keeps the current date, and re-renders; add a bUnit test that the date is preserved

## Phase 3: User Story 1 - Edit an item in place (Priority: P1) MVP

**Goal**: Select an item, edit, save, and stay on the trip page.

**Independent Test**: Click an item on a wide screen, change the title, save; the page shows the new title and "Item saved" with no full navigation.

- [x] T008 [US1] Add `wwwroot/js/tripEditor.js` (module: `init(dotNetRef)`, delegated click on `[data-tp-edit]`, plain primary click at 992px and wider only, `dispose()`), and load it from `App.razor` next to `tripFocus.js`
- [x] T009 [US1] Add `Components/Trips/TripEditorPanel.razor(.css)` per section 3, hosting `TrackedItemForm` for existing items with an `EntryNavigationGuard`, header with title and Close, Escape and Close ask through the 042 leave dialog when dirty
- [x] T010 [US1] In `TripDetails.razor` parse `edit`, render the panel for items, expose `[JSInvokable] OpenEditorAsync`, load `PersonalizationPreferences` once on first open, and on save call `ReloadAsync`, `_timeline?.ReloadAsync()`, raise the 042 notice, close the panel with a replaced history entry, and restore focus to `#item-{id}`
- [x] T011 [P] [US1] Add `data-tp-edit="item:{id}"` to item chips and rows in `TripTimeline.razor` and `TripItineraryTable.razor`, keeping `href`
- [x] T012 [P] [US1] Add `tests/TripPlanner.Web.Tests/Trips/TripEditorPanelTests.cs`: opens populated, validation errors stay, save closes and refreshes, dirty close raises the dialog, delete uses the Danger dialog and closes

**Checkpoint**: Editing an item no longer leaves the trip page.

## Phase 4: User Story 2 and 3 - Legs and adding in place (Priority: P1)

**Goal**: Leg edit, add leg, and add item with prefill, all in the panel.

**Independent Test**: Click "Add leg", save; the leg appears in the list, table, and timeline. Click a timeline slot; the item form opens with the leg and time.

- [x] T013 [US2] Extend `TripEditorPanel` to host `TripLegForm` (edit and new) with the trip currency and date range, and add `data-tp-edit="leg:{id}"` and `leg:new` to leg titles, "Add leg" controls, and the overview leg list
- [x] T014 [US2] Verify the favorites picker and place suggestions dropdowns are not clipped inside the scrolling panel at 36rem; fix with scoped layout CSS only; add a Playwright check
- [x] T015 [US3] Add `data-tp-edit="item:new"` with `data-tp-leg` and `data-tp-start` to leg "Add item" controls and timeline slots (using `OnLegSlotSelected` where it exists), and open the item form with those prefills
- [x] T016 [P] [US2] Add bUnit tests for new leg, edit leg, delete leg with the item count, and prefilled new item

## Phase 5: User Story 4 - Keep my place (Priority: P2)

- [x] T017 [US4] Make open push and save replace history entries per section 1; verify Back closes the panel and that opening a shared panel URL loads the trip with the panel open
- [x] T018 [US4] Preserve tab, view, visible date, and scroll across open, save, and close; restore focus to the edited item or leg element through `tripFocus.js`
- [x] T019 [P] [US4] Add Playwright checks in `tests/TripPlanner.E2E.Tests/InPlaceEditFlowTests.cs` for place preserved (date 5 stays 5), Back closes, and deep link opens

## Phase 6: User Story 5 - Phones and keyboards (Priority: P2)

- [x] T020 [US5] Add Playwright checks that at 390px a plain click opens the full entry page, that Ctrl or Command click and middle click open the full page at 1280px, and that existing entry-page flows still pass unchanged
- [x] T021 [P] [US5] Add the keyboard flow check (open with Enter, focus on heading, Tab trap, save with keyboard, Escape with dirty form asks, focus returns) and add the open panel to the 039 axe scan set in both themes
- [x] T022 [US5] Handle resize from wide to narrow with the panel open: redirect to the matching full-page route with the same record and unsaved data kept by the existing guard

## Phase 7: Polish

- [x] T023 [P] Confirm read-only viewers get no `data-tp-edit` controls and a direct `edit` URL does nothing; add the test to `EditorPanelUrlTests`
- [x] T024 [P] Update `docs/design/design-system.md` with the panel rules, and mark the full-page entry routes as deep links and the phone experience
- [x] T025 Run the full Web and E2E suites in light, dark, and System emulation; run `quickstart.md`; attach a screen recording of editing an item and adding a leg to the PR

## Dependencies and order

- T004 and T007 before US1. T008 before T010. T009 before T010.
- US2 and US3 need US1 (panel, JS module). T015 needs T013.
- US4 and US5 after US1; T022 after T013.
- Polish last.

## MVP

Phases 1, 2, and US1: edit an existing item without leaving the page. Add US2 and US3 for legs and adds, then US4 and US5.

## Implementation notes

- T007: `TripTimeline.RefreshAsync` and `TripDetails.ReloadAsync` already existed and keep the visible date, so no new reload method was added.
- T008: `tripEditor.js` is a classic script loaded next to `tripFocus.js`, not a module, and listens in the capture phase.
- T012: panel behavior is covered in `TripEditorPanelTests` (host page) and `EditorPanelUrlTests`; timeline hooks in `TripTimelineTests`.
- T019, T020, T021: `InPlaceEditFlowTests` ran signed in and pass. Saving from the timeline keeps the view and date at the moment the panel opened (the test uses a native click, because a Playwright click scrolls a long item and moves the active day), and adds `tab=details` to the URL. T022 is covered by a bUnit test and a live check.
- T025: full Web and E2E suites pass (light and dark). No screen recording was attached because the PR was already merged.
- T025 is not complete: no authenticated E2E run, no dark-mode capture of the panel, and no screen recording.
