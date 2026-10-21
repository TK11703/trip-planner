# Implementation Plan: Latest Trip Updates

**Branch**: `main` | **Date**: 2026-10-20 | **Spec**: [spec.md](spec.md)

**Feature**: `033-trip-detail-updates` selected through `.specify/feature.json`. Setup returned `BRANCH=""`; Git reports `main`. No branch was created or switched.

**Input**: Reconciled specification, Overview placement request, the shared INSPINIA reference, and confirmation of automatic activity / editor-only Notes / viewport-bounded height. Planning only; no application implementation or tasks.md.

## Summary

Replace Overview's Legs, Travel Items, and Estimated total widgets with **Latest Trip Updates**, placed above Sharing in the right column beside Travel Legs. Remove the "There's more to explore" planning-tip card. The list scrolls within available viewport space; an integrated trip-note composer stays below the list for owners/collaborators. Readers are existing viewers and cannot post.

Automatically record successful actual actions as Audit (trip create/update), Leg, Item, or Share. Manual messages are Note. Each entry has a distinct category color/icon/label, actor and UTC instant displayed in the viewer's time-zone context, a safe subject summary, and an established workflow source where relevant.

Use the existing .NET/Blazor/Minimal API/PostgreSQL/Dapper architecture. Add an append-only trip-owned table, read/Note endpoints, focused contracts/client/component, and a scoped sizing module. Mutation repositories append activity in their own database transaction; Inbox Planner confirmation reuses the same insertion path and atomically records its accepted reference, preventing duplicates. Security audit and recipient notifications remain separate.

Design evidence and decisions are in [research.md](research.md), [data-model.md](data-model.md), [API contract](contracts/trip-updates.md), [UI contract](contracts/overview-widget.md), and [validation guide](quickstart.md).

## Technical Context

**Language/Version**: C# 14 / repository `LangVersion=latest`, .NET 10 (`net10.0`); observed SDK 10.0.402.

**Primary Dependencies**: Existing Blazor InteractiveServer trip page, ASP.NET Core Minimal API, Bootstrap 5.3, Microsoft.Identity.Web 4.15.0, Aspire 13.5.4. No new packages, UI framework, jQuery, or event bus.

**Storage**: PostgreSQL via Dapper 2.1.86 / Npgsql 10.0.3. Original schema migration `026_trip_updates.sql` remains unchanged; `027_trip_note_length.sql` adds the 500-character limit for new Notes while preserving historical Notes. No historical backfill.

**Testing**: xUnit 2.9.3/VSTest, bUnit 2.11.3, WebApplicationFactory, real PostgreSQL Testcontainers 4.15.0, Microsoft.Playwright 1.63.0. Focused existing UI baseline: 42 passed, 0 failed, 0 skipped.

**Target Platform**: Desktop/mobile browsers, existing container deployments and Aspire development orchestration.

**Project Type**: Existing multi-project web application; preserve Contracts, Database, API, and Web dependency direction.

**Performance Goals**: One bounded page query per feed load, no per-entry lookups, default 50 / maximum 100 rows plus one cursor sentinel. Indexed keyset ordering, no polling or unbounded history fetch. One in-transaction activity insert per actual mutation. Note entry under 60 seconds; geometry verified at 360/768/1440px, not inferred from classes.

**Constraints**: Claims-derived actor; resolved-owner SQL scoping plus current membership recheck; parameterized cancellable commands; atomic write/feed; UTC instants; explicit safe errors; no private sharing/email/reservation data in feed; accessible right-column/scroll behavior; 500-character plain-text Notes; preserve public mutation contracts. No external process ingestion.

**Scale/Scope**: One Overview widget, five categories, 24 FRs, 9 SCs, two new API routes, one table, transactional integration across trip/item/share repositories and explicit draft confirmation. Existing four test projects. No deployment, theme replacement, permission redesign, live providers, rich text, or individual-entry edit/delete.

## Constitution Check

| Gate | Before research | After design | Evidence |
|------|-----------------|--------------|----------|
| I. Trip-planning domain | PASS | PASS | Contextual itinerary activity and trip Notes |
| II. .NET / Blazor / Aspire | PASS | PASS | Existing stack and InteractiveServer boundary retained |
| III. Minimal API vertical slices | PASS | PASS | Dedicated TripUpdates slice; thin endpoint, focused validation/service |
| IV. PostgreSQL / Dapper | PASS | PASS | Database-owned SQL, migration, transactions; no second ORM |
| V. Container readiness | PASS | PASS | Existing configuration/dependencies; no local-only runtime service |
| Independently testable slices | PASS | PASS | Persistence/activity, API/authorization, component/layout tested separately |
| Project permission/privacy rules | PASS | PASS | Claims-derived actor; owner and current-member SQL guards; safe snapshots |
| Scope/behavior consistency | PASS | PASS | Specification reconciled with confirmed activity/Note model |

No violations require justification. These are design gates, not implemented runtime sign-off.

## Phase 0: Research Decisions

Research is complete in [research.md](research.md). Direct repository inspection and browser reference inspection resolved the design without delegated agents. Key decisions:

1. Dedicated trip feed, not exposure of audit/security/notification rows.
2. Generated category comes from the actual operation; manual composer only posts trip Notes.
3. Same-transaction mutation and activity, one writer, no post-commit best-effort append.
4. Final SQL permission check under a shared per-trip mutation lock, including revocation paths.
5. Explicit Inbox Planner confirmation shares the mutation transaction and records one activity.
6. Historical safe summaries survive child deletion; current trip membership controls visibility.
7. Right-column Overview placement above Sharing and measured viewport bound; preserve the rest of Overview.
8. Bounded keyset pages and retry-safe Note IDs; no auto polling or invented unread counters.

No unresolved design clarifications remain.

## Phase 1: Design

### Persistence and automatic activity

Add `trip_updates` and a focused internal append writer. Extend the three mutation repositories with trusted actor/workflow context and explicit transactions. Keep connection/transaction types inside Database. Initial endpoint access checks remain, followed by an authoritative SQL recheck at the write boundary. Every affected mutation and sharing revocation acquires the same trip-row lock before checking permissions.

Use explicit applied/unchanged/denied internal outcomes so no-op updates preserve existing HTTP success without an activity. Do not treat an unchanged save as not found. Safe bounded snapshots come from affected rows. Trip creation records Audit; trip deletion cascades the entire feed.

Cover all relevant call sites: CreateTrip, UpdateTrip, DeleteTrip; TripLegEndpoints create/update/delete; TrackedItemEndpoints create/update/delete; UpsertTripShare, UpdateTripShareAccess, DeleteTripShare; and both ConfirmDraft branches. Do not record through `IAuditRepository`, notification callbacks, or database triggers.

Refactor only the confirmation persistence boundary necessary to lock a draft, prevent repeated acceptance, and commit entity + activity + draft reference together. Reuse internal connection-taking insertion routines; keep validation/API orchestration focused and preserve existing notification/index behavior. No changes to unaccepted draft processing.

### Contracts and endpoints

Add shared TripUpdate/TripUpdatePage/CreateTripNote contracts with explicit category/operation wire tokens. New GET updates and POST notes endpoints use existing authentication/route registration and expected ApiError semantics; unexpected failures remain sanitized ProblemDetails. Do not introduce another error format or alter existing mutation response DTOs.

Provide a focused `TripUpdateService` for feed/cursor and Note orchestration and a small validator. Map internal data to safe public DTOs. GET enforces current access in SQL and distinguishes denied from an authorized empty feed. POST permits only current owner/collaborator, fixes the subject/category/source, and deduplicates on caller/trip/client request ID.

### Web and presentation

Add a focused authenticated `ITripUpdatesApiClient`, `TripUpdatesCard.razor`/isolated CSS, and a small disposed `tripUpdates.js` module. Reuse existing challenge handling without surfacing raw exception text. The parent passes trip/access/time-zone context; backend remains authoritative.

The widget loads only in Overview, cancels/discards stale requests on trip changes, separates list/loading/save errors, and clears only the successfully saved draft. Header Refresh restarts keyset history; Load older preserves current rows and scroll position. Hidden Details/Map do not start duplicate feed polling.

Use Bootstrap subtle/emphasis palette plus existing ActionIcon mappings. Validate actual color differences in light/dark themes; use visible category labels and decorative SVGs. Keep textarea/status/footer outside the scrolling region. Size with visual viewport/card-top measurements, and allow page scrolling when very small screens cannot fit usable controls.

### Documentation and agent context

Artifacts in this directory are the binding design. During implementation update README's feature overview for the new activity/Note behavior and removed widgets, without changing unrelated operational documentation. Run the configured agent-context script after completing these planning artifacts; it refreshes only the managed plan pointer.

## Requirement Mapping

| Requirement | Design location / implementation surface | Acceptance evidence |
|-------------|------------------------------------------|---------------------|
| FR-001 | Note endpoint and integrated composer | Owner/collaborator Note flow, SC-001 |
| FR-002 | Trip-owned rows and scoped subject snapshots | Cross-trip rejection and historical-subject tests |
| FR-003 | Fixed operation/category map, Note-only request | Five-category tests and spoofed category input |
| FR-004 | Trusted mutation context and UTC instant | Actor/time persistence and spoofing tests |
| FR-005 | Server-established workflow source | Accepted draft actor + Inbox Planner label |
| FR-006 | Append-only table and read DTO mapping | Save/reopen field verification, SC-002 |
| FR-007 | Combined trip query and Overview card | At least 30 entries across five categories |
| FR-008 | Scoped live-subject join | Correct local link; deleted/other-trip subject unlinked |
| FR-009 | Tuple ordering, zone-aware presentation | Equal-time ordering and timezone cases |
| FR-010 | Returned Note reconciliation and Refresh | New collaborator action appears on reload |
| FR-011 | Resolver + in-transaction membership guard | Owner/collaborator/viewer/unrelated/revoked matrix |
| FR-012 | Note-only append and no entry update/delete route | Itinerary unchanged, follow-up correction |
| FR-013 | Separate failure states and retained draft | Validation/transport/load/commit failure recovery |
| FR-014 | Empty state and accessible controls | bUnit + keyboard/screen-reader semantics |
| FR-015 | Text-only rendering and bounded input | Script-like/long-message regression cases |
| FR-016 | Shared confirmation mutation transaction | Accepted leg/item once; proposal/rejection zero |
| FR-017 | Transactional appends and Note request key | Concurrent independent writes/retry cases |
| FR-018 | Trip cascade, historical summary, scoped links | Subject/trip deletion and access-loss cases |
| FR-019 | Repository actual-change integration | Full operation/no-op/failed/read matrix |
| FR-020 | Single mutation/activity transaction | Injected append failure rolls back business write |
| FR-021 | Right-column card above Sharing; remove planning-tip filler | Old widgets/tip absent, preserved navigation/content |
| FR-022 | Measured flex-column/list region | Actual viewport bounds, scroll, composer reachability |
| FR-023 | Five icon/color/text mappings | Theme screenshots/computed styles + text assertions |
| FR-024 | Sanitized plain-text Note, 500-character cap, title/category order | Control characters removed, exact limit, safe rendered text |

Every requirement is mapped; the [quickstart](quickstart.md) expands the SC-001 through SC-009 validation checks.

## Testing Strategy

### App type, capabilities, and baseline

- **appType**: Mixed authenticated Minimal API + Blazor server-rendered/InteractiveServer HTML.
- **primaryValidationStack**: xUnit/VSTest + real PostgreSQL Testcontainers + WebApplicationFactory + bUnit + Microsoft.Playwright against the running app.
- **Observed environment**: Docker daemon 29.8.2 available, Node v22.20.0, SDK 10.0.402. Browser binaries/authenticated local app have not been provisioned or verified in this planning run.
- **Canonical command**: `dotnet test TripPlanner.slnx`; CI uses Release and `--no-build`. Keep all new tests reachable through the existing test projects.
- **Baseline executed**: focused TripDetailsTableViewTests and TripDetailsPrintButtonTests: exit 0, 42 passed, 0 failed, 0 skipped. Full-solution baseline deferred to implementation validation; do not represent 42 as the full suite.

### Critical journeys and acceptance

1. Owner/collaborator posts a trip Note, sees it once, reloads it; ordinary text under 60 seconds, correct actor/time, unchanged itinerary (SC-001/002/006).
2. Trip/leg/item/share actions populate all five categories; no-op/failed/read actions do not, acceptance creates exactly one normal activity (SC-002/003/006).
3. Viewer reads without composing; unrelated/signed-out/revoked users cannot read/write; in-flight revocation is serialized with submission (SC-004).
4. Save/reload failure retains the authorized draft/old data with explicit failure, including identical request retry (SC-005).
5. A 30-entry Overview fills the right column, is stable newest-first and internally scrolling, and keeps its accessible composer; all category treatments work in both themes and preserved tabs still function (SC-003/007/008/009).

### Independent capability fallback matrix

| Axis | Primary / prerequisite | Fallback on documented failure | Gap / gate |
|------|------------------------|--------------------------------|------------|
| Infrastructure | Existing PostgreSQL Testcontainers; functional Docker | Use an explicitly approved disposable real PostgreSQL instance with the same migrations | SQLite/in-memory is not acceptable evidence for SQL locks, constraints, RETURNING, timestamptz or tuple pagination; DB sign-off remains blocked without real PostgreSQL |
| Browser | Existing .NET Microsoft.Playwright, compatible browser/runtime and reachable app | bUnit + framework HTTP integration only while remedying browser setup | Geometry, visual distinctions, mobile keyboard and real navigation remain UNVERIFIED; not a browser PASS |
| Authentication | Existing isolated API test auth; configured test identities for running app | API test auth for HTTP tier, component role stubs for bUnit | These cannot prove real OIDC/browser access; record browser identity blocker separately |

Docker and browser availability are independent. Do not drop browser testing because Docker is unavailable, or replace PostgreSQL because browser binaries are missing. Reuse the installed .NET Playwright package; do not create an unrelated Node test toolchain. Browser installation, if missing, follows the existing generated Playwright script.

### Test infrastructure and external boundaries

- Database: reuse PostgresFixture/SharedPostgres and migration fixtures in Database.Tests; disposable unique trip/user/draft IDs, transaction rollback or scoped deletion cleanup. No production DB/test-user data.
- API: reuse PostgresApiFactory and TestAuthHandler. Use real PostgreSQL for authorization/atomicity acceptance; dependency substitutes only for isolated validator/orchestration tests and failure injection.
- Web: bUnit + typed client fakes, verifying request/response contracts, route/access states, retry IDs, safe errors and challenge handling. Use an HttpMessageHandler test for actual client serialization and status mapping.
- Browser: reuse Microsoft.Playwright in E2E.Tests; add executable feature flows rather than skipped placeholders. Running app uses normal API/PostgreSQL. Configure isolated owner/collaborator/viewer identities without adding production authentication bypasses.
- Inbox/notifications/index: seed owned drafts directly in test setup; stub external parsing, directory, outbound email, and AI/index provider calls. Confirm through the real acceptance route for both outcomes; no live external services or sensitive email content.
- No broker/cache is introduced. Module skeletons are feature test classes inside the existing projects, not a new test framework or blanket fixtures.

### Legacy assets and execution discipline

**legacyTestAssets**: Discovered xUnit/bUnit trip detail tests, real PostgreSQL repository fixtures, API auth factories, and E2E placeholder flows. No user-provided test suite.

**migrationDecision**: Reuse-with-edits. Update only assertions intentionally superseded by the removed widgets/right-column placement. Preserve existing table/timeline/return-link/permission/print tests. Add runnable browser flows; skipped placeholder files are not runtime evidence.

Each implementation unit runs focused tests and reports exit code/pass/fail/skip counts; failure blocks completion. Validate SQL on real PostgreSQL, then component/HTTP behavior, then browser geometry and authenticated journeys. Escalate to the full canonical suite after these cross-cutting mutation integrations, not after every small edit.

Reviewers must inspect real test results, no-op/rollback and confirmation coverage, all FR mappings, actual viewport/color assertions, and any per-axis gaps. Expected failures must be tested explicitly; no silent fallback to an empty successful list. Do not claim new-feature PASS based on this planning baseline.

## Project Structure

### Documentation (this feature)

```text
specs/033-trip-detail-updates/
  spec.md
  plan.md
  research.md
  data-model.md
  quickstart.md
  checklists/requirements.md
  contracts/trip-updates.md
  contracts/overview-widget.md
```

`tasks.md` is intentionally deferred to `/speckit.tasks`.

### Source Code (repository root)

```text
src/
  TripPlanner.Contracts/TripUpdates/                 new shared wire contracts
  TripPlanner.Database/
    TripUpdates/                                   new repository, internal writer/context
    Scripts/Schema/026_trip_updates.sql             original immutable schema migration
    Scripts/Schema/027_trip_note_length.sql         forward-only limit for new Notes
    Scripts/Queries/TripUpdates/                    bounded, authorized feed SQL
    Scripts/Commands/TripUpdates/                   append and authorization SQL
    Trips/TripCommandRepository.cs                  transactional activity integration
    TripItems/TripItemRepository.cs                 shared transactional leg/item mutations
    TripSharing/TripSharingRepository.cs            activity and serialized revocation
    EmailIngestion/ParsedItemDraftRepository.cs      atomic confirmation persistence
  TripPlanner.Api/
    Features/TripUpdates/                           new endpoint/validator/service slice
    Features/Trips/                                pass trusted actor context
    Features/TripItems/                             pass trusted actor context
    Features/TripSharing/                           pass trusted actor context
    Features/EmailIngestion/ConfirmDraftEndpoint.cs  focused confirmation orchestration
  TripPlanner.Web/
    Features/TripUpdates/                           focused authenticated client
    Components/Trips/TripUpdatesCard.razor          new feed/composer
    Components/Trips/TripUpdatesCard.razor.css       narrow layout styles
    Components/Pages/Trips/TripDetails.razor         Overview integration
    Components/Pages/Trips/TripDetails.razor.css     remove obsolete widget-only rules
    wwwroot/js/tripUpdates.js                       scoped measured-height interop
tests/
  TripPlanner.Database.Tests/TripUpdates/
  TripPlanner.Api.Tests/TripUpdates/
  TripPlanner.Web.Tests/TripUpdates/
  TripPlanner.E2E.Tests/TripUpdates*FlowTests.cs
```

**Structure Decision**: Preserve existing projects and dependency direction. New code sits beside comparable vertical slices. Persistence/SQL remains in Database; DTOs in Contracts; API owns authentication/orchestration; Web owns presentation. Existing DI and route extension registration points are extended, not replaced.

## Complexity Tracking

No constitution violations. The dedicated feed table, shared internal transactional writer, confirmation boundary, and measured-height module are the minimum distinct responsibilities needed for complete activity, accurate attribution, and the requested viewport behavior. No generic event framework, background worker, or second audit system is introduced.
