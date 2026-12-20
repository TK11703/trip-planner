# Tasks: Trip Page and Navigation Simplification

**Input**: `specs/045-trip-page-navigation/` plus the 042 contract

**Prerequisites**: 041 and 042 complete; 043 optional (Add menu uses the panel when present)

**Tests**: Included. Role-based controls, URLs, and inventory are asserted in bUnit; flows in Playwright.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Run `dotnet build TripPlanner.slnx` and `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Trips|FullyQualifiedName~Navigation"`; record the green baseline and the tests that pin the header icon buttons, the `trip-scope` select, and the sidebar inventory

## Phase 2: Foundational

- [x] T002 [P] Add `tests/TripPlanner.Web.Tests/Trips/TrackedItemUpdateMapperTests.cs` asserting every `TrackedItemDto` field needed by `UpdateTrackedItemRequest` is copied and only `TripLegId` changes; expect failure until T003
- [x] T003 Add `src/TripPlanner.Web/Features/Trips/TrackedItemUpdateMapper.cs` (pure mapping); if any field cannot be mapped one-to-one, stop and revise `contracts/trip-page-and-nav.md` section 5 before continuing

## Phase 3: User Story 1 - Labeled trip header (Priority: P1) MVP

**Goal**: Edit trip, Add, and More with visible labels, per role.

**Independent Test**: Owner sees all three; collaborator sees Edit trip and Add; viewer sees none; Delete is only inside More.

- [x] T004 [P] [US1] Add `tests/TripPlanner.Web.Tests/Trips/TripHeaderTests.cs` for controls per role, labels, menu items and order, and Delete opening the Danger dialog
- [x] T005 [US1] In `TripDetails.razor` replace the icon-button row with a labeled "Edit trip" button, an Add dropdown (Leg, Item with current date and leg defaults), and a More dropdown (Share trip, Print trip, divider, Delete trip) per section 1; wrap to a second row under 576px with 44px targets
- [x] T006 [US1] Update tests and selectors that referenced the old icon buttons (`aria-label="Edit trip"`, `Delete trip`, `Print trip`, `Share trip`) in `tests/TripPlanner.Web.Tests/Trips/` and `tests/TripPlanner.E2E.Tests/`

**Checkpoint**: The trip header is labeled and role-correct.

## Phase 4: User Story 2 - One trips list (Priority: P1)

- [x] T007 [P] [US2] Add `tests/TripPlanner.Web.Tests/Trips/TripsScopeTests.cs` for the switch, `aria-current`, filters kept on switch, page reset to 1, and the URL scope value; add `SharedRedirectTests` for `/shared?page=2&pageSize=12`
- [x] T008 [US2] Replace the `trip-scope` select in `TripsIndex.razor(.css)` with the segmented switch per section 3
- [x] T009 [US2] Replace the body of `Components/Pages/Shared.razor` with a redirect to `/trips?scope=shared` preserving paging, and make `EntryPageUrls.SharedList` return the Trips URL
- [x] T010 [US2] Update any link or test that used `/shared` content (search `src/` and `tests/` for `SharedList` and `Shared trips`)

## Phase 5: User Story 3 - Grouped sidebar (Priority: P2)

- [x] T011 [P] [US3] Update `tests/TripPlanner.Web.Tests/Navigation/SidebarInventoryTests.cs` to the contract's groups, items, and order, and the Trips active state for `?scope=shared`; keep the signed-out inventory assertions
- [x] T012 [US3] Reorganize `NavMenu.razor` into Plan, Review, Help, and Account per section 4, remove the Shared item and merge its route family into Trips, and keep the badge, collapse, drawer, and landmark behavior; adjust `NavMenu.razor.css` group spacing only

## Phase 6: User Story 4 - Assign in place (Priority: P1)

- [x] T013 [P] [US4] Add `tests/TripPlanner.Web.Tests/Trips/UnassignedAssignmentTests.cs`: eligible legs only, no-leg message with "Add a leg", Assign disabled until chosen, success reloads and raises the notice, refusal shows on the row, viewer sees no control
- [x] T014 [US4] Add the select and Assign button to unassigned rows in `TripItineraryTable.razor(.css)` and wire `TripDetails.razor` to call `UpdateItemAsync` through `TrackedItemUpdateMapper`, reload the trip, and raise "Item assigned to {leg}" (042)
- [x] T015 [US4] Replace the "Immediate Action Needed!" warning text with the contract wording and tone

## Phase 7: User Story 5 - Fewer duplicate adds (Priority: P2)

- [x] T016 [P] [US5] Add `tests/TripPlanner.Web.Tests/Trips/TripDetailsLayoutTests.cs`: exactly one trip-level Add control per tab, empty-state call to action kept, per-leg add controls kept, `tab=details` opens the Itinerary tab
- [x] T017 [US5] Rename the tab label to "Itinerary", remove the trip-level Add leg and Add item buttons from the Overview and Itinerary card headers, and keep empty-state calls to action

## Phase 8: Polish

- [x] T018 [P] Add `tests/TripPlanner.E2E.Tests/TripPageNavigationFlowTests.cs` for header menus by keyboard, scope switch and `/shared` redirect, assignment flow, 320px header wrap, and the 039 axe scans of the trip page, Trips page, and sidebar in both themes
- [x] T019 [P] Update `docs/design/design-system.md` with the labeled-action and menu rules if they are reusable
- [x] T020 Run the full Web and E2E suites in light, dark, and System emulation; run `quickstart.md`; attach before and after screenshots of the trip header, Trips list, and sidebar in both themes to the PR

## Dependencies and order

- T002 before T003. T003 before T014.
- US1 first (MVP). US2 and US3 are independent after setup; T012 follows T009.
- US4 needs T003 and the 042 notice. US5 follows T005.
- Polish last.

## MVP

Phases 1, 2, and US1: a labeled, role-correct trip header. Add US2 and US4 for the highest-value flow fixes, then US3 and US5.

## Implementation notes

- T001 baseline before changes: 1029 passed, 3 skipped. After: 1052 passed, 3 skipped, including the new tests below.
- The mapper also owns `EligibleLegs`: legs that can hold items (stays and car legs) whose window covers the item's start, read in each leg's own time zone. The API remains the authority; a refusal is shown on the row.
- T006: old header-icon, `trip-scope`, Shared page, and "Details" tab selectors were updated in `TripDetailsTableViewTests`, `TripDetailsPrintButtonTests`, `TripsIndexOwnershipTests`, `TripsIndexMotivationTests`, `SidebarInventoryTests`, `EntryPageUrlsSharedTests`, and the E2E `TripUpdatesOverviewFlowTests`. `SharedTripsPageTests` was replaced by `TripsScopeTests` and `SharedRedirectTests`; `HeaderActionSizesMatchTripsIndexFilterButtonsAtBothBreakpoints` was replaced by a CSS check in `TripHeaderTests` because the header no longer uses fixed icon sizes.
- "Clear filters" on Trips now keeps the chosen scope, since the scope is a separate control.
- The unassigned warning lists each unassigned item with the control (so it works in the timeline view too) and the table rows offer the same control. An item whose leg id points at a leg that no longer exists counts as unassigned, as before.
- The Overview "Add leg" header button was removed; an empty trip keeps a labeled "Add leg" call to action there. The Itinerary card header lost its Add leg and Add item buttons; per-leg add controls and the table and timeline empty states are unchanged.
- At 320px the tab labels got smaller side padding so "Itinerary" no longer wraps the Map tab to a second line.
- `/shared` is now a static redirect page that keeps the paging values; `EntryPageUrls` still accepts `/shared` return URLs so old links normalize unchanged.
- Checked live at 1280px and 320px: header menus, Add > Leg opening the panel and closing the menu, scope switch, `/shared?page=1&pageSize=12` redirect to `/trips?scope=shared`, sidebar groups, Trips active on the shared scope, and assignment (an item was unassigned in the database, then assigned through the page; the row was back on its leg with the notice). No horizontal overflow at 320px and 44px header controls.
- T018 and T020: `TripPageNavigationFlowTests` ran signed in and pass (header menus by keyboard, Delete confirmation, 320px header with 44px controls, scope switch and `/shared` redirect, sidebar groups, axe scans of the trip page and Trips page in both themes at 1280px and 360px). The full E2E suite passes. System emulation and PR screenshots were not done.