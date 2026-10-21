# Tasks: Latest Trip Updates

**Input**: Design documents from `specs/033-trip-detail-updates/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: Tests are included because the feature specification, project standards, and plan require acceptance, permission, persistence, and browser coverage. Use the existing xUnit/VSTest, real PostgreSQL, bUnit, WebApplicationFactory, and Microsoft.Playwright infrastructure.

**Organization**: Phases follow the four prioritized user stories. All implementation tasks run the smallest relevant existing test suite and report its exit code and pass/fail/skip counts.

## Phase 1: Setup

The solution, test projects, PostgreSQL/Testcontainers fixtures, API factories, and browser-test project already exist. No project scaffolding, packages, or global test configuration are required; proceed directly to shared prerequisites.

---

## Phase 2: Foundational (Shared Contracts and Persistence)

**Purpose**: Add the shared DTO vocabulary and trip-owned persistence boundary required by every user story.

- [X] T001 [P] Add the `TripUpdateCategory`, `TripUpdateOperation`, `TripUpdateSubjectType`, `TripUpdateWorkflowSource`, safe entry/page response, and note request contracts under `src/TripPlanner.Contracts/TripUpdates/`.
- [X] T002 [P] Add forward-only migration `src/TripPlanner.Database/Scripts/Schema/026_trip_updates.sql` with the constrained trip-owned `trip_updates` table, trip deletion cascade, bounded text, allowed category/operation combinations, Note idempotency constraint, and keyset index. Preserve its original applied content; add `src/TripPlanner.Database/Scripts/Schema/027_trip_note_length.sql` for the new 500-character Note limit without truncating historical Notes.
- [X] T003 Implement `src/TripPlanner.Database/TripUpdates/ITripUpdateRepository.cs` and `src/TripPlanner.Database/TripUpdates/TripUpdateRepository.cs` with trusted non-wire actor/workflow context, append-only transaction-aware writer, bounded feed read projection, validated tuple-cursor support, same-trip subject availability, and current-member/owner-scoped SQL files under `src/TripPlanner.Database/Scripts/Queries/TripUpdates/` and `src/TripPlanner.Database/Scripts/Commands/TripUpdates/`.
- [X] T004 [P] Add real-PostgreSQL migration, constraint, stable-order, owner/member-scope, safe-subject-join, and deletion-lifecycle tests in `tests/TripPlanner.Database.Tests/TripUpdates/TripUpdateRepositoryTests.cs` using the existing `SharedPostgres` fixture. Verify original checksum preservation, upgrade with a 4,000-character historical Note, new 500/501-character boundaries, fresh install, and repeat initialization in `tests/TripPlanner.Database.Tests/TripUpdates/TripNoteLengthMigrationTests.cs`.
- [X] T005 Complete DI/SQL path verification for the repository in `src/TripPlanner.Api/Program.cs` and `src/TripPlanner.Database/Sql/SqlFileProvider.cs`; run `dotnet test .\tests\TripPlanner.Database.Tests\TripPlanner.Database.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates" --verbosity minimal` and verify an existing-schema migration run as well as a clean-schema run.

**Checkpoint**: Contracts and append-only storage are ready. No story endpoint or UI should bypass the shared repository boundary.

---

## Phase 3: User Story 1 - Record a General Trip Note (Priority: P1)

**Goal**: An owner or collaborator can add a trip-specific Note from Overview; its authenticated actor and submission time persist, and writing it never changes itinerary data.

**Independent Test**: As an owner and collaborator, post a Note, reopen/read it, verify exactly one Note with the authenticated actor and recorded UTC instant, and verify trip/leg/item fields are unchanged. Blank, oversized, viewer, and retry-conflict requests fail without creating or replacing a Note.

### Tests for User Story 1

- [X] T006 [P] [US1] Add API contract and endpoint tests for authenticated Note creation, validation, owner/collaborator/viewer behavior, actor/category/subject spoofing, and response shape in `tests/TripPlanner.Api.Tests/TripUpdates/CreateTripNoteEndpointTests.cs`.
- [X] T007 [P] [US1] Add real-PostgreSQL Note persistence/idempotency tests for new, identical-retry, different-text conflict, and unchanged itinerary state in `tests/TripPlanner.Database.Tests/TripUpdates/TripNotePersistenceTests.cs`.
- [X] T008 [P] [US1] Add client serialization/status and Note-composer bUnit tests for valid submission, blank/500-character boundary, plain-text sanitization, retained input after failure, and visible success in `tests/TripPlanner.Web.Tests/TripUpdates/TripNoteComposerTests.cs`.

### Implementation for User Story 1

- [X] T009 [US1] Implement request validation and typed POST/initial GET handlers for `/api/trips/{tripId}/updates/notes` and `/api/trips/{tripId}/updates` in `src/TripPlanner.Api/Features/TripUpdates/`; derive actor from `ICurrentUser`, apply indistinguishable 404 authorization, create UTC Note entries through the transactional repository, and return the created entry.
- [X] T010 [US1] Register `TripUpdates` endpoint routes and repository/service/validator dependencies in `src/TripPlanner.Api/Features/TripUpdates/TripUpdateEndpointRouteBuilderExtensions.cs` and `src/TripPlanner.Api/Program.cs`; run the focused API and database tests.
- [X] T011 [US1] Implement the focused authenticated web client and explicit API error mapping in `src/TripPlanner.Web/Features/TripUpdates/ITripUpdatesApiClient.cs` and `src/TripPlanner.Web/Features/TripUpdates/TripUpdatesApiClient.cs`; verify request/response serialization through the focused Web.Tests.
- [X] T012 [US1] Implement the labeled, keyboard-accessible, plain-text Note composer with a 500-character limit and saving/validation/error/success states in `src/TripPlanner.Web/Components/Trips/TripNoteComposer.razor` and `src/TripPlanner.Web/Components/Trips/TripNoteComposer.razor.css`; retain the same request ID and draft on retry.
- [X] T013 [US1] Add the initial latest-page view and integrate the composer/feed shell in Overview through `src/TripPlanner.Web/Components/Trips/TripUpdatesCard.razor` and `src/TripPlanner.Web/Components/Pages/Trips/TripDetails.razor`; successful Notes appear once, existing Overview sections remain intact during this increment, and route changes discard prior-trip state.
- [X] T014 [US1] Run `dotnet test .\tests\TripPlanner.Api.Tests\TripPlanner.Api.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates" --verbosity minimal` and `dotnet test .\tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates" --verbosity minimal`; resolve failures before marking this story complete.

**Checkpoint**: Note creation is a usable, independently testable vertical slice for owners and collaborators.

---

## Phase 4: User Story 2 - Read Latest Trip Updates in Overview (Priority: P1)

**Goal**: All current trip members can read a correctly ordered, categorized activity feed in the right column above Sharing, with subject context, accessible scrolling, and a visible Note composer.

**Independent Test**: Seed at least 30 entries across the five categories, multiple legs, and items. Verify newest-first stable pagination, subject links only for live same-trip subjects, right-column placement above Sharing, internal list scrolling, composer outside the scroll region, title-before-category order, five distinguishable treatments in light/dark themes, and continued Travel Legs/Sharing/Details/Map behavior.

### Tests for User Story 2

- [X] T015 [P] [US2] Add real-PostgreSQL keyset pagination and API tests for page-size bounds, stable equal-time ordering, malformed/cross-trip cursors, concurrent inserts, authorized-empty versus denied trips, and owner/viewer reads in `tests/TripPlanner.Api.Tests/TripUpdates/GetTripUpdatesEndpointTests.cs` and `tests/TripPlanner.Database.Tests/TripUpdates/TripUpdatePaginationTests.cs`.
- [X] T016 [P] [US2] Add bUnit card tests for loading/empty/populated states, category labels/icons, subject-availability links, Refresh/Load older, duplicate suppression, focus/status accessibility, and preserved Overview sections in `tests/TripPlanner.Web.Tests/TripUpdates/TripUpdatesCardTests.cs`.
- [X] T017 [P] [US2] Add runnable Microsoft.Playwright flows and measured-layout assertions for widths 360/768/1440px, >=30 entries, internal overflow, persistent composer, both themes, sidebar resize, keyboard flow, and Details/Map navigation in `tests/TripPlanner.E2E.Tests/TripUpdatesOverviewFlowTests.cs`.

### Implementation for User Story 2

- [X] T018 [US2] Complete bounded keyset paging and authorization-aware `GET /api/trips/{tripId}/updates` behavior in `src/TripPlanner.Api/Features/TripUpdates/GetTripUpdatesEndpoint.cs`, `src/TripPlanner.Api/Features/TripUpdates/TripUpdateService.cs`, `src/TripPlanner.Database/TripUpdates/TripUpdateRepository.cs`, and `src/TripPlanner.Database/Scripts/Queries/TripUpdates/GetTripUpdates.sql`; return a validated cursor and distinguish access revocation from an empty feed.
- [X] T019 [US2] Implement stable feed refresh, older-page loading, trip-change cancellation, scoped subject summaries/links, and separate loading/refresh/page error states in `src/TripPlanner.Web/Components/Trips/TripUpdatesCard.razor` and `src/TripPlanner.Web/Features/TripUpdates/TripUpdatesApiClient.cs`.
- [X] T020 [US2] Complete the Overview layout in `src/TripPlanner.Web/Components/Pages/Trips/TripDetails.razor`: place Latest Trip Updates in the right column above Sharing, remove the Legs/Travel Items/Estimated total widgets and the "There's more to explore" filler, and preserve Travel Legs, Details/Map routes, print, costs in other views, and return URLs.
- [X] T021 [US2] Add the five theme-aware icon/color/text treatments using existing `ActionIcon` glyphs, category-safe messages, readable actor/source/timestamp, local live-subject links, and responsive card/list/footer styling in `src/TripPlanner.Web/Components/Trips/TripUpdatesCard.razor` and `src/TripPlanner.Web/Components/Trips/TripUpdatesCard.razor.css`; place category labels after titles and preserve contrast in light and dark themes.
- [X] T022 [US2] Implement the component-scoped height measurement and disposal-safe viewport/resize handling in `src/TripPlanner.Web/wwwroot/js/tripUpdates.js` and `src/TripPlanner.Web/Components/Trips/TripUpdatesCard.razor`; keep only the entry region vertically scrollable, keep the composer outside it, support the mobile visual viewport, and allow page scrolling when controls cannot fit.
- [X] T023 [US2] Update superseded Overview assertions and add category/theme/client behavior coverage in `tests/TripPlanner.Web.Tests/Trips/TripDetailsTableViewTests.cs` and `tests/TripPlanner.Web.Tests/TripUpdates/TripUpdatesCardTests.cs`; preserve existing permission, table/timeline, URL, and print assertions.
- [ ] T024 [US2] Run `dotnet test .\tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates|FullyQualifiedName~TripDetailsTableViewTests|FullyQualifiedName~TripDetailsPrintButtonTests"` and `dotnet test .\tests\TripPlanner.E2E.Tests\TripPlanner.E2E.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdatesOverviewFlowTests"`; assert measured geometry and computed category colors rather than relying only on CSS class or file-presence checks.

**Checkpoint**: Readers can see the latest bounded, contextual trip activity in the requested Overview card; Notes remain available to editors.

---

## Phase 5: User Story 3 - See Activity as the Trip Evolves (Priority: P1)

**Goal**: Record exactly one safe, attributable activity for each successful actual trip, leg, item, and share mutation, including explicit Inbox Planner acceptance.

**Independent Test**: Perform create/change/delete actions in each category and explicit draft acceptance. Verify operation, actor, workflow source, timestamp, and safe subject summary. Confirm failed/no-op/read/rejected actions produce zero activity, append failures roll back the business mutation, and accepted items/legs produce one entity and one normal activity.

### Tests for User Story 3

- [X] T025 [P] [US3] Add real-PostgreSQL trip command tests for created/changed versus unchanged metadata, actor attribution, atomic Audit entry, deletion cascade, and rollback on activity failure in `tests/TripPlanner.Database.Tests/TripUpdates/TripActivityRepositoryTests.cs`.
- [X] T026 [P] [US3] Add real-PostgreSQL leg/item activity tests for create/update/delete, safe historical snapshot after deletion, actual-change/no-op distinction, failed eligibility, and rollback in `tests/TripPlanner.Database.Tests/TripUpdates/ItineraryActivityRepositoryTests.cs`.
- [X] T027 [P] [US3] Add real-PostgreSQL sharing activity tests for add/access change/remove, no-op changes, safe display text with no member email/ID, and same-transaction persistence in `tests/TripPlanner.Database.Tests/TripUpdates/TripShareActivityRepositoryTests.cs`.
- [X] T028 [P] [US3] Add API/database acceptance tests for item and leg Inbox Planner confirmation, same actor/source as the accepted action, repeated/concurrent confirmation, accepted reference persistence, and zero activity for parsing/rejection in `tests/TripPlanner.Api.Tests/TripUpdates/ConfirmDraftActivityTests.cs`.

### Implementation for User Story 3

- [X] T029 [P] [US3] Record initial trip-created and actual metadata-change Audit entries atomically in `src/TripPlanner.Database/Trips/TripCommandRepository.cs`; pass a claims-derived actor context from `src/TripPlanner.Api/Features/Trips/CreateTrip/CreateTripEndpoint.cs` and `src/TripPlanner.Api/Features/Trips/UpdateTrip/UpdateTripEndpoint.cs`, without changing public request/response contracts.
- [X] T030 [P] [US3] Record actual leg/item create/update/delete entries from affected-row snapshots in the same transaction as their mutations in `src/TripPlanner.Database/TripItems/TripItemRepository.cs`; pass the authenticated actor/workflow context from `src/TripPlanner.Api/Features/TripItems/TripLegEndpoints.cs` and `src/TripPlanner.Api/Features/TripItems/TrackedItemEndpoints.cs`.
- [X] T031 [P] [US3] Record share addition/access-change/removal entries atomically and only for actual changes in `src/TripPlanner.Database/TripSharing/TripSharingRepository.cs`; pass authenticated owner context from `src/TripPlanner.Api/Features/TripSharing/UpsertTripShareEndpoint.cs`, `src/TripPlanner.Api/Features/TripSharing/UpdateTripShareAccessEndpoint.cs`, and `src/TripPlanner.Api/Features/TripSharing/DeleteTripShareEndpoint.cs`.
- [X] T032 [US3] Make explicit accepted draft, created item/leg, and exactly one normal activity commit together in `src/TripPlanner.Database/EmailIngestion/ParsedItemDraftRepository.cs` and `src/TripPlanner.Api/Features/EmailIngestion/ConfirmDraftEndpoint.cs`; mark source as `inbox-planner`, preserve the accepting actor and existing validation/notification/index behavior, and make repeated confirmation return the original result.
- [X] T033 [US3] Add integrated API acceptance tests for every mutation route and verify no activity for reads, validation/authorization failures, unchanged saves, rejected/unaccepted drafts, or rolled-back actions in `tests/TripPlanner.Api.Tests/TripUpdates/TripActivityEndpointTests.cs`.
- [X] T034 [US3] Run `dotnet test .\tests\TripPlanner.Database.Tests\TripPlanner.Database.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates|FullyQualifiedName~TripCommandTests|FullyQualifiedName~TripLegModeInvariantTests|FullyQualifiedName~TripSharingRepositoryTests"` and `dotnet test .\tests\TripPlanner.Api.Tests\TripPlanner.Api.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates|FullyQualifiedName~TripLegEndpointTests|FullyQualifiedName~TrackedItem"`; verify each mutation has exactly one matching activity and resolve regressions before story completion.

**Checkpoint**: The feed evolves with successful changes only; every itinerary/share action and accepted proposal is atomic with its activity.

---

## Phase 6: User Story 4 - Respect Shared Access and Recover From Failure (Priority: P2)

**Goal**: Existing owner/collaborator/viewer permissions apply on every feed request and write, including concurrent revocation; failures never appear successful or discard an authorized draft.

**Independent Test**: Verify owner/collaborator/viewer/unrelated/signed-out/revoked behavior on read and write. Race revoke versus Note/mutation and confirm a deterministic authorized-before-or-denied-after result. Inject persistence, transport, stale-load, and route-change failures; verify no unauthorized data, phantom entries, lost authorized draft, or stale-trip feed.

### Tests for User Story 4

- [X] T035 [P] [US4] Add PostgreSQL/API permission matrix and per-trip-lock concurrency tests for Note writes, feed reads, share revocation, and trip mutations in `tests/TripPlanner.Api.Tests/TripUpdates/TripUpdateAuthorizationTests.cs` and `tests/TripPlanner.Database.Tests/TripUpdates/TripUpdateConcurrencyTests.cs`.
- [X] T036 [P] [US4] Add failure, access-loss, retry, cancellation, and stale-trip-result tests for the Note composer and feed component in `tests/TripPlanner.Web.Tests/TripUpdates/TripUpdatesFailureTests.cs`.

### Implementation for User Story 4

- [X] T037 [US4] Apply the same per-trip row-lock and current membership recheck to every trip, leg, item, share, Note, and feed mutation/read boundary in `src/TripPlanner.Database/Trips/TripCommandRepository.cs`, `src/TripPlanner.Database/TripItems/TripItemRepository.cs`, `src/TripPlanner.Database/TripSharing/TripSharingRepository.cs`, `src/TripPlanner.Database/TripUpdates/TripUpdateRepository.cs`, and `src/TripPlanner.Database/EmailIngestion/ParsedItemDraftRepository.cs`; resolve permission revocation races without global locks.
- [X] T038 [US4] Complete explicit sanitized validation/409/404/save/load/older-page failure behavior and authorized-draft/request-ID retention in `src/TripPlanner.Api/Features/TripUpdates/` and `src/TripPlanner.Web/Components/Trips/TripUpdatesCard.razor`; clear prior-trip content/drafts on access loss and ignore canceled stale completions.
- [X] T039 [US4] Run `dotnet test .\tests\TripPlanner.Api.Tests\TripPlanner.Api.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates"`, `dotnet test .\tests\TripPlanner.Database.Tests\TripPlanner.Database.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates"`, and `dotnet test .\tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj --no-restore --filter "FullyQualifiedName~TripUpdates"`; verify every command exit code and test count.

**Checkpoint**: Current server-side permission decisions and explicit recovery behavior hold under retries, races, and access loss.

---

## Phase 7: Polish and Cross-Cutting Validation

**Purpose**: Verify documentation, whole-feature visual behavior, and cross-project regression after all stories are integrated.

- [X] T040 [P] Update the feature overview in `README.md` to describe the Latest Trip Updates activity categories, trip Notes, and Overview widget replacement without altering unrelated documentation.
- [ ] T041 Run all scenarios in `specs/033-trip-detail-updates/quickstart.md`, including both themes, keyboard/mobile viewport, 30-entry scrolling, all category colors/icons, workflow-source attribution, and retained Details/Map/print behavior; record actual measured results.
- [X] T042 Run `dotnet test TripPlanner.slnx --no-restore --verbosity minimal` and resolve all feature-caused failures while preserving existing unrelated tests; report exact exit code and passed/failed/skipped counts.
- [X] T043 Verify `specs/033-trip-detail-updates/spec.md` FR-001 through FR-023 and SC-001 through SC-009 against implemented behavior and test evidence; update only feature design/acceptance artifacts if implementation decisions legitimately differ, and report any remaining gaps rather than claiming unverified success.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: Existing projects and test infrastructure are already available; no scaffolding changes are required.
- **Foundational (Phase 2)**: No user-story work begins until the contracts, migration, and repository boundary in T001-T005 are complete.
- **US1 (Phase 3)**: Depends on the shared DTO and Note/feed persistence boundary. Delivers the first usable note-taking slice.
- **US2 (Phase 4)**: Depends on US1's feed API/client and composer shell; completes the full card, paging, subject links, viewport behavior, and presentation.
- **US3 (Phase 5)**: Depends on the append writer and feed surface; adds atomic event producers. T029, T030, and T031 modify independent repository/endpoint groups and may be done in parallel; T032 also uses the shared append boundary and item/leg transaction routines from T030.
- **US4 (Phase 6)**: Depends on all mutation routes existing in US1/US3; hardens shared concurrency, permissions, and recovery across those paths.
- **Polish (Phase 7)**: Depends on all desired stories and their focused tests.

### User Story Dependencies

- **US1 (P1)**: Depends on the shared contracts/schema/repository. Independently verifies authorized Note creation and persistence.
- **US2 (P1)**: Depends on US1's initial Overview card and Note/feed response. Seeded-entry UI and list pagination can be independently tested; final user-visible behavior also consumes US3-generated rows.
- **US3 (P1)**: Depends on the foundational append writer. Repository integrations are independent across trip, item, and sharing slices; Inbox Planner acceptance follows item/leg transaction support.
- **US4 (P2)**: Depends on US1 and US3 mutation surfaces because its revocation lock and failure tests cover the complete write set.

### Within Each User Story

- Write or update the specified feature tests before the implementation tasks they validate; require tests to fail for the missing behavior before resolving them.
- Keep shared Contracts and Database foundation ahead of API and Web consumers.
- Complete a story's focused project tests before declaring its checkpoint complete.
- Preserve current public contracts; add behavior only through specified API routes and internal trusted mutation context.

### Parallel Opportunities

- **Foundation**: T001 shared contracts and T002 migration are independent. T004 tests can be authored in parallel with T003 repository work; run them after both are ready.
- **US1**: T006 API tests, T007 Database tests, and T008 Web tests touch separate test files/projects and can be authored concurrently.
- **US2**: T015 (API/Database), T016 (bUnit), and T017 (browser flow) are independent test files; category styling T021 can proceed independently of query/service T018 once the shared response types exist.
- **US3**: T025-T028 test suites can be authored concurrently. T029 trip, T030 item/leg, and T031 sharing integrations touch separate repository and endpoint files and are parallelizable after the shared writer is stable. T032 waits for the item/leg transaction routines in T030.
- **US4**: T035 API/Database security tests and T036 component failure tests use separate test projects and can be authored concurrently; implementation T037 is followed by T038 UI recovery.
- Do not parallelize tasks that modify the same files, the same trip mutation transaction path, or depend on an incomplete task.

## Parallel Examples

### User Story 1

```text
Run in parallel: T006 API contract tests, T007 PostgreSQL Note tests, T008 bUnit/client tests.
Then implement: T009 -> T010 -> T011 -> T012 -> T013 -> T014.
```

### User Story 2

```text
Run in parallel: T015 API/PostgreSQL paging tests, T016 bUnit card tests, T017 browser tests.
Implement the cursor/API path (T018) before paging client behavior (T019).
Then complete independent Overview/category/measurement work (T020-T022), update regression tests (T023), and validate (T024).
```

### User Story 3

```text
Write T025-T028 in their separate test projects in parallel.
After the append writer is stable, implement trip (T029), itinerary (T030), and sharing (T031) transaction integrations in parallel.
Then implement Inbox Planner confirmation (T032), endpoint matrix (T033), and focused regression tests (T034).
```

## Implementation Strategy

### MVP First

1. Complete Phase 2 shared contracts and PostgreSQL persistence.
2. Complete Phase 3 US1 and prove owner/collaborator Notes persist and reappear without altering itinerary data.
3. Stop for review: this delivers a functional note-taking MVP, but it is not the complete Latest Trip Updates feature until US2 and US3 populate and present the activity feed.

### Incremental Delivery

1. Foundation -> transactional contracts and repository, migrations/tests green.
2. US1 -> owner/collaborator Note composition and initial persisted Overview feed.
3. US2 -> right-column scrollable five-category card above Sharing, stable paging, accessible category/subject presentation.
4. US3 -> atomic trip/leg/item/share activity and single Inbox Planner acceptance event.
5. US4 -> serialized revocation, retries, and recoverable errors.
6. Polish -> quickstart browser acceptance and full solution regression.

Each checkpoint can be tested before proceeding; do not claim complete activity coverage before US3 or complete UI/viewport acceptance before US2.
