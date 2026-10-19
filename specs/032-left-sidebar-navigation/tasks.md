# Tasks: Left Sidebar Navigation

**Input**: Design documents in `specs/032-left-sidebar-navigation/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`, and `.specify/memory/constitution.md`

**Organization**: Tasks are grouped by the three P1 user stories. The implementation order within and across phases follows the plan's scoped-read → owned/shared UI → shell → responsive-proof dependencies. Tests are included because the repository guidelines and `quickstart.md` require tests for observable behavior and real PostgreSQL proof where SQL semantics matter.

## Phase 1: Setup

**Purpose**: Confirm the existing stack and test infrastructure used by the implementation; this feature adds no project, package, service, migration, or deployment infrastructure.

- [X] T001 Confirm the .NET 10 solution and existing PostgreSQL/API test fixtures are available in `TripPlanner.slnx`, `tests/TripPlanner.Database.Tests/Infrastructure/PostgresFixture.cs`, and `tests/TripPlanner.Api.Tests/Infrastructure/PostgresApiFactory.cs`

## Phase 2: Foundational

**Purpose**: No new shared blocking infrastructure is required. Reuse the existing Contracts → API/Database → Web dependency direction, Dapper/PostgreSQL setup, authenticated-user policy, and test fixtures described in `specs/032-left-sidebar-navigation/plan.md`.

## Phase 3: User Story 1 - Navigate from a left-side menu (Priority: P1) 🎯 MVP

**Goal**: Preserve global navigation and account behavior, separate owned Trips from Shared through an authenticated scoped read, add the Shared destination, and present a left-side grouped navigation shell.

**Independent Test**: At a wide viewport, verify that the left-side menu replaces the top navigation, every contracted destination is available under the correct authentication state, active pages are identified, New Trip uses the existing create URL, and Trips/Shared show exactly their authorized owned/non-owned trip sets.

### Tests for User Story 1

- [X] T002 [P] [US1] Add real-PostgreSQL scoped-list tests for owner exclusion including anomalous self-shares, stable-ID and case-insensitive email matching, missing-email behavior, duplicate-match de-duplication, conservative Viewer metadata, legs/items counted once, description cap, stable ordering, partial/empty/out-of-range pages, filtered totals, revocation, deletion, and maximum-page offsets in `tests/TripPlanner.Database.Tests/Trips/TripScopedListTests.cs`
- [X] T003 [P] [US1] Add API tests for default/explicit accessible compatibility, exact/empty/unknown/numeric/mixed-case/repeated scope tokens, 401/403 behavior, claim-derived identity rather than request identity, pagination coercion, cancellation/audit forwarding, and rejection before repository access in `tests/TripPlanner.Api.Tests/Trips/TripListScopeEndpointTests.cs`
- [X] T004 [P] [US1] Add HTTP-handler tests asserting canonical `scope=owned` and `scope=shared` request URLs plus page, page-size, and cancellation forwarding in `tests/TripPlanner.Web.Tests/Trips/TripApiClientScopeTests.cs`
- [X] T005 [P] [US1] Add Trips page tests proving it requests the owned list and preserves owned-list loading, error, empty, pagination, and motivational states in `tests/TripPlanner.Web.Tests/Trips/TripsIndexOwnershipTests.cs`
- [X] T006 [P] [US1] Add Shared page tests for authorization, Shared-scoped requests, Home > Shared breadcrumb, loading/error/empty/list states, pagination anchors, and absence of owned-trip empty-state copy in `tests/TripPlanner.Web.Tests/Trips/SharedTripsPageTests.cs`
- [X] T007 [P] [US1] Add URL-helper tests for canonical Shared list URLs and safe `/shared` return-path acceptance/rejection, including bounded page parameters and duplicate/unknown query keys, in `tests/TripPlanner.Web.Tests/EntryPages/EntryPageUrlsSharedTests.cs`
- [X] T008 [P] [US1] Add navigation inventory tests for visitor versus signed-in destinations, account identity and unread badge states, active route families, prominent New Trip, and absence of an account dropdown in `tests/TripPlanner.Web.Tests/Navigation/SidebarInventoryTests.cs`; verify the visitor Home sign-in CTA remains usable with navigation closed in `tests/TripPlanner.Web.Tests/Home/HomeSignInTests.cs`
- [X] T009 [US1] Extend breadcrumb regressions to prove page-owned trails remain first in right-side content and ancestor destinations remain normal anchors in `tests/TripPlanner.Web.Tests/EntryPages/EntryBreadcrumbTests.cs`

### Implementation for User Story 1

- [X] T010 [P] [US1] Add the `TripListScope` vocabulary for `accessible`, `owned`, and `shared` without changing response DTOs in `src/TripPlanner.Contracts/Trips/TripContracts.cs`
- [X] T011 [P] [US1] Add parameterized scoped count/page SQL that filters before count and pagination, de-duplicates matching shares, preserves stable ordering and item counts, uses long offset arithmetic, and returns a count row for empty out-of-range pages in `src/TripPlanner.Database/Scripts/Queries/Trips/GetScopedTripsPage.sql`
- [X] T012 [US1] Add the scoped repository overload and private nullable count/page-row mapping while retaining `GetPageAsync` accessible behavior and forwarding cancellation in `src/TripPlanner.Database/Trips/TripReadRepository.cs`
- [X] T013 [US1] Parse and validate the optional exact scope tokens before repository access, derive caller ID/email from `ICurrentUser`, retain accessible as the default, and preserve typed errors, limits, audit, and cancellation in `src/TripPlanner.Api/Features/Trips/GetTrips/GetTripsEndpoint.cs`
- [X] T014 [US1] Add named owned/shared client methods with canonical scope tokens while retaining the existing unscoped `GetTripsAsync` behavior for draft-placement callers in `src/TripPlanner.Web/Features/Trips/TripApiClient.cs`
- [X] T015 [US1] Update TripsIndex to request the owned list explicitly while retaining its existing owned-trip content, pagination, breadcrumb, and loading/error behavior in `src/TripPlanner.Web/Components/Pages/Trips/TripsIndex.razor`
- [X] T016 [US1] Add the authorized `/shared` page using the Shared client method, existing TripCard and breadcrumb patterns, pagination anchors, and distinct loading/error/empty states in `src/TripPlanner.Web/Components/Pages/Shared.razor`
- [X] T017 [US1] Add `SharedList(page, pageSize)` and allow only canonical `/shared` paths with bounded page parameters in both return-path and fallback validation in `src/TripPlanner.Web/Features/EntryPages/EntryPageUrls.cs`
- [X] T018 [US1] Replace the top-nav contents with BrandMark/Home; Trips (primary New Trip via `EntryPageUrls.TripCreate("/trips")`, Trips, Shared, Favorites); Account (identity, Profile, Inbox, Notifications badge, Sign out or visitor Sign in); Help (FAQ, About); and signed-in Appearance (one ThemeSelector), including route-family `aria-current`, stale-badge clearing, and no account dropdown as specified in `specs/032-left-sidebar-navigation/contracts/navigation.md` and implemented in `src/TripPlanner.Web/Components/Layout/NavMenu.razor`
- [X] T019 [US1] Place NavMenu beside the page Body in a visually distinct left/right shell while keeping MainLayout static and preserving TripDataChat and error/reconnect UI in `src/TripPlanner.Web/Components/Layout/MainLayout.razor`
- [X] T020 [US1] Add only the wide-shell layout rules needed for a left navigation region and flexible right-side content in `src/TripPlanner.Web/Components/Layout/MainLayout.razor.css`; remove only superseded top-navbar rules from `src/TripPlanner.Web/wwwroot/css/app.css`

**Checkpoint**: The wide-screen navigation, owned/shared discovery, public/account destination inventory, and page-owned breadcrumbs work independently of narrow-screen drawer behavior.

## Phase 4: User Story 3 - Use the application without a footer (Priority: P1)

**Goal**: Remove standard-page footer chrome without losing About, FAQ, theme selection, or other useful footer capabilities.

**Independent Test**: Visit representative public and signed-in standard pages and verify no footer/copyright region is rendered, while About, FAQ, and the single authorized ThemeSelector remain reachable from the left menu.

### Tests for User Story 3

- [X] T021 [US3] Add layout tests asserting standard pages render no footer/copyright and that About, FAQ, and exactly one signed-in-only ThemeSelector remain reachable from navigation in `tests/TripPlanner.Web.Tests/Navigation/FooterlessLayoutTests.cs`

### Implementation for User Story 3

- [X] T022 [US3] Remove the footer and copyright region from MainLayout after verifying About/FAQ and the existing signed-in-only ThemeSelector are reachable in the menu, with exactly one ThemeSelector mounted, in `src/TripPlanner.Web/Components/Layout/MainLayout.razor` and `src/TripPlanner.Web/Components/Layout/NavMenu.razor`

**Checkpoint**: Standard pages have no footer, while footer-only capabilities remain available under their existing access conditions.

## Phase 5: User Story 2 - Keep navigation usable on narrow screens (Priority: P1)

**Goal**: Keep all destinations reachable at narrow widths and short heights, provide accessible wide collapse and a narrow modal drawer, and correctly manage focus and responsive state.

**Independent Test**: At 360×800 and 768×600, verify no shell-induced horizontal scrolling, all items are reachable, the drawer overlays rather than squeezes content, keyboard dismissal and navigation move focus correctly, and the desktop collapsed rail restores all menu items.

### Tests for User Story 2

- [X] T023 [P] [US2] Add component tests for named controls, `aria-expanded`/`aria-controls`, closed-control focusability, desktop collapsed rail, and open/closed menu state in `tests/TripPlanner.Web.Tests/Navigation/SidebarResponsiveStateTests.cs`
- [X] T024 [P] [US2] Add executable Playwright scenarios for 360px and 768px widths, short viewport menu scrolling, wide collapse width recovery, drawer open/close, Escape/backdrop/Close focus restoration, destination focus, and viewport crossing at 992px in `tests/TripPlanner.E2E.Tests/SidebarNavigationTests.cs`

### Implementation for User Story 2

- [X] T025 [US2] Add a narrowly scoped disposable browser module for focus movement/trapping, background inertness, Escape handling, viewport transitions, and cleanup in `src/TripPlanner.Web/wwwroot/js/sidebarNavigation.js`
- [X] T026 [US2] Make NavMenu the sole owner of expanded/collapsed and drawer state in a narrowly scoped InteractiveServer island, initialize/dispose the focus module, and retain usable semantic navigation before interactive attachment in `src/TripPlanner.Web/Components/Layout/NavMenu.razor`
- [X] T027 [US2] Implement the 992px breakpoint, 17.5rem expanded/3rem rail widths, viewport-height scrolling, narrow overlay bounds, unobscured main content, visible focus, touch-sized opener, and reduced-motion behavior in `src/TripPlanner.Web/Components/Layout/NavMenu.razor.css`
- [X] T028 [US2] Run the browser scenarios in `tests/TripPlanner.E2E.Tests/SidebarNavigationTests.cs` against the Aspire Web URL from `specs/032-left-sidebar-navigation/quickstart.md` and correct any measured overflow, focus, or breakpoint failures in `src/TripPlanner.Web/Components/Layout/NavMenu.razor.css`

**Checkpoint**: Desktop collapse and narrow drawer behavior pass browser-level geometry and keyboard/focus checks; bUnit markup assertions alone do not count as browser proof.

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Verify page chrome boundaries, print behavior, existing navigation compatibility, and the focused/full solution validation path.

- [X] T029 Add browser regressions for direct-load/new-tab breadcrumb order, normal anchor behavior, and print-emulated standard-page chrome in `tests/TripPlanner.E2E.Tests/SidebarChromeRegressionTests.cs`; verify the dedicated protected `PrintLayout` remains chrome-free in `tests/TripPlanner.Web.Tests/Navigation/FooterlessLayoutTests.cs`.
  - Validation note: the protected print route was not opened in a signed-in browser session; the dedicated layout contract is verified by its component test, and standard-page print behavior by Playwright.
- [X] T030 Hide the sidebar, rail, drawer/backdrop, and fixed chat launcher in print media and reset shell width offsets while preserving the chrome-free PrintLayout in `src/TripPlanner.Web/wwwroot/css/app.css`
- [X] T031 Run the focused Web, Database, and API test commands followed by the full solution test command in `specs/032-left-sidebar-navigation/quickstart.md`; report failures and skipped E2E cases separately without treating skipped signed-in placeholders as passing proof

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: T001 confirms reuse of the existing solution and real PostgreSQL fixtures; there are no new infrastructure tasks.
- **Foundational (Phase 2)**: No code task is needed; the current architecture and fixtures already provide the prerequisites.
- **User Story 1 (Phase 3)**: Scoped SQL/API work precedes the owned/Shared UI implementation. The shell itself has no SQL dependency; its Shared item is integrated after the Shared destination is complete.
- **User Story 3 (Phase 4)**: Depends on the US1 menu shell; removes its footer only after Help and Appearance destinations are covered by navigation tests.
- **User Story 2 (Phase 5)**: Depends on the integrated menu and footerless shell; responsive interaction is implemented and proved after shell/UI integration.
- **Polish (Phase 6)**: Depends on the desired stories being complete.

### User Story Dependencies

- **US1 (P1)**: Starts after setup; within the story, the database/API scope contract and client methods precede the owned/Shared UI, and the Shared page precedes the final navigation item integration.
- **US3 (P1)**: Depends on US1's grouped menu so footer capabilities can be moved without becoming unreachable.
- **US2 (P1)**: Depends on US1 and US3 shell integration so mobile focus, footer suppression, and layout measurements cover the final chrome.

### Within Each User Story

- Write the listed tests before their corresponding implementation and preserve the existing accessible-list and permissions regressions.
- Database/API scoped-read implementation must retain the old accessible query path, public response JSON, identity derivation, cancellation, and server-side authorization.
- The Shared UI must consume the proposed scoped API contract; it must not client-filter accessible results or assume the new scope endpoint already exists.
- Browser tests are required for geometry, keyboard, focus, viewport transitions, and print behavior; do not count skipped or placeholder E2E cases as proof.

### Dependency Graph

```text
T001
 └─ US1: (T002, T003, T004) → (T010, T011) → T012 → T013
                      T004 + T010 → T014
                      (T013, T014, T005) → T015
                      (T013, T014, T006) → T016
                      T006 → T016; T007 → T017
                      (T015, T016, T017, T008, T009) → T018 → T019 → T020
      US1 complete → US3: T021 → T022
      US1 + US3 complete → US2: (T023, T024) → T025 → T026 → T027 → T028
      US1 + US3 + US2 → Polish: T029 → T030 → T031
```

### Parallel Opportunities

- T002, T003, and T004 target separate Database, API, and Web test files and can be authored independently.
- T010 (Contracts vocabulary) and T011 (scoped SQL) touch separate files and can proceed in parallel; T012 joins them.
- T005, T006, T007, and T008 are distinct story-specific test files and can be authored in parallel.
- T023 and T024 can be authored in parallel because component semantics and browser behavior are separate test files.
- T029 can be authored independently from the print CSS implementation, then used to verify T030.

## Parallel Examples

```text
# US1 contract and persistence tests (separate test projects/files)
T002 tests/TripPlanner.Database.Tests/Trips/TripScopedListTests.cs
T003 tests/TripPlanner.Api.Tests/Trips/TripListScopeEndpointTests.cs
T004 tests/TripPlanner.Web.Tests/Trips/TripApiClientScopeTests.cs

# US1 independent page and URL test files
T005 tests/TripPlanner.Web.Tests/Trips/TripsIndexOwnershipTests.cs
T006 tests/TripPlanner.Web.Tests/Trips/SharedTripsPageTests.cs
T007 tests/TripPlanner.Web.Tests/EntryPages/EntryPageUrlsSharedTests.cs
T008 tests/TripPlanner.Web.Tests/Navigation/SidebarInventoryTests.cs

# US2 component and browser tests
T023 tests/TripPlanner.Web.Tests/Navigation/SidebarResponsiveStateTests.cs
T024 tests/TripPlanner.E2E.Tests/SidebarNavigationTests.cs

# US3 has no safe parallel implementation pair: prove the footerless expectation, then remove the footer.
T021 tests/TripPlanner.Web.Tests/Navigation/FooterlessLayoutTests.cs
T022 src/TripPlanner.Web/Components/Layout/MainLayout.razor
```

## Implementation Strategy

### MVP First (User Story 1)

1. Confirm the existing infrastructure with T001.
2. Complete scoped-read tests (T002–T004), then the Contracts/database/API/client path (T010–T014).
3. Complete owned/Shared page and URL tests (T005–T007), then their implementations (T015–T017).
4. Complete shell inventory and breadcrumb tests (T008–T009), then the wide grouped shell (T018–T020).
5. Stop and validate US1 independently before moving the footer or implementing the responsive drawer.

### Incremental Delivery

1. Deliver US1 as the first useful increment: wide left-side navigation plus correctly separated owned and Shared trip discovery.
2. Deliver US3 next: remove the footer only after Help and Appearance are available in the menu.
3. Deliver US2 after the integrated shell: collapse/drawer, focus lifecycle, narrow-screen and browser proof.
4. Complete print and full-suite checks in Phase 6.

### Validation Notes

- Preserve the existing accessible trips behavior for callers without `scope`, including draft-placement callers.
- Use real PostgreSQL for membership, deduplication, counts, ordering, revocation, and pagination semantics.
- Do not change trip-sharing permissions, add schema migrations, accept client-supplied identity, or add a custom TripDetails returnUrl flow.
- Keep PrintLayout chrome-free, keep page-owned breadcrumbs first in the right content area, and do not invent sidebar content beyond `contracts/navigation.md`.
