# Research: Latest Trip Updates

**Date**: 2026-10-20  
**Scope**: Design research only; no feature implementation.

## 1. Reconcile the specification before design

**Decision**: Use the confirmed activity-feed model: Audit, Leg, Item, Share, Note. Only owners/collaborators write manual trip Notes; all current members read. Automatically record successful actual itinerary/sharing mutations. Amend [spec.md](spec.md) and its [quality checklist](checklists/requirements.md) to supersede earlier manual categories, leg/item note composers, and the prohibition on acceptance activity.

**Rationale**: The planning input and subsequent answers explicitly refine the initial specification. Recording an accepted item is not the same as automatically importing a proposal.

**Alternatives considered**: Manual category selection would not meet the confirmed automatic-activity requirement. Retaining separate per-subject note entry would contradict trip-specific Notes and expand the UI unnecessarily.

## 2. Keep the feed separate from security audit and notifications

**Evidence**:

- [AuditRepository](../../src/TripPlanner.Database/Audit/AuditRepository.cs) opens a separate connection and records generic resource identifiers/results.
- [AuditContracts](../../src/TripPlanner.Contracts/Audit/AuditContracts.cs) includes reads, denied access, and validation failures as well as mutations. It does not provide reliable trip relationships or display-safe subject snapshots.
- [ItineraryNotificationService](../../src/TripPlanner.Api/Features/Notifications/ItineraryNotificationService.cs) delivers per-recipient, preference-controlled notifications with minute-bucket deduplication and post-write failure handling.

**Decision**: Add a dedicated append-only `trip_updates` table and a small internal transactional writer. Do not expose or backfill `audit_events`, derive the feed from notifications, or create a second entry through an audit hook.

**Rationale**: The feed is shared trip content, not an owner security log or an unread recipient inbox. Failed operations and sensitive identifiers must stay out. Notification deduplication could collapse real edits.

**Alternatives considered**: Querying existing audit records cannot reliably associate deleted leg/item records with a trip. Notifications depend on recipients/preferences and cannot guarantee complete activity.

## 3. Record activity at the mutation transaction boundary

**Evidence**:

- [TripCommandRepository](../../src/TripPlanner.Database/Trips/TripCommandRepository.cs), [TripItemRepository](../../src/TripPlanner.Database/TripItems/TripItemRepository.cs), and [TripSharingRepository](../../src/TripPlanner.Database/TripSharing/TripSharingRepository.cs) own connections and parameterized mutation SQL.
- Endpoints such as [UpdateTripEndpoint](../../src/TripPlanner.Api/Features/Trips/UpdateTrip/UpdateTripEndpoint.cs) and [TripLegEndpoints](../../src/TripPlanner.Api/Features/TripItems/TripLegEndpoints.cs) record audit/index/notifications after persistence.
- [ConfirmDraftEndpoint](../../src/TripPlanner.Api/Features/EmailIngestion/ConfirmDraftEndpoint.cs) uses the item/leg repository and separately updates draft review status.

**Decision**: Extend internal mutation calls with a trusted actor/workflow context. Each repository owns a transaction that performs authorization recheck, mutation, and one activity insert. Reuse a focused `TripUpdateWriter` accepting the existing connection/transaction, never opening its own. Preserve public HTTP response shapes. Read safe subject snapshots from affected rows, including deleted rows.

For confirmation, put draft lock/review transition, accepted entity creation, and its activity in one Database-layer transaction. Reuse the internal leg/item insertion routines with that transaction; do not invoke the connection-owning public create method from inside it. A repeated confirmation returns the existing confirmed result, not another entity/activity.

**Rationale**: A post-save feed call can fail after the itinerary has committed. Recording in both endpoint and repository duplicates activity, especially for Inbox Planner acceptance.

**Alternatives considered**: Database triggers with ambient connection settings hide actor attribution and introduce pool-leak/cascade complexity. A generic unit-of-work/event bus/outbox is unnecessary for an in-database append. Existing best-effort notification handling is not suitable for this mandatory record.

## 4. Current permissions, owner scoping, and concurrent revocation

**Evidence**: [TripAccessResolver](../../src/TripPlanner.Api/Security/TripAccessResolver.cs) uses [GetTripAccess.sql](../../src/TripPlanner.Database/Scripts/Queries/TripSharing/GetTripAccess.sql), matching stable caller identity or validated email. Existing commands scope by resolved owner.

**Decision**: Keep endpoint resolver checks. In mutation transactions lock the owning trip row, then recheck current read/edit/owner permission with the same identity/email semantics before any write. All affected trip/share mutation paths take this same lock, so revocation and submission have a defined order. Preserve owner predicates in every mutation and read. New feed reads also enforce current membership in SQL, not only through a prior resolver result.

**Rationale**: An owner ID is not an actor ID, and a stale resolver result must not authorize a later write. The per-trip lock is a simple bounded serialization point for this small feature.

**Alternatives considered**: Trusting UI flags or a request-supplied owner is forbidden. Checking access outside a write transaction leaves a revocation gap. No new global permission system is needed.

## 5. Historical activity is trip-owned

**Decision**: Retain leg/item action summaries after subject deletion. Use a trip FK with cascade deletion; store historical subject ID/type/title without a restrictive child FK. Resolve live subject links using owner/trip-scoped joins at read time. Record share actions with safe display text only, without emails, tokens, member directory IDs, or access-denial details.

**Rationale**: A deletion activity disappears immediately if it cascades with its leg/item. Conversely, historical subject IDs must never become links into a different trip.

**Alternatives considered**: Preserving entire deleted entities or field-level snapshots stores unnecessary sensitive content. Backfilling old events would invent incomplete history. Trip deletion needs no surviving feed entry.

## 6. Reuse the Overview and Bootstrap presentation

**Evidence**:

- [TripDetails](../../src/TripPlanner.Web/Components/Pages/Trips/TripDetails.razor) currently renders Travel Legs in an 8-column area and Sharing, three dashboard widgets, and planning guidance in the 4-column area.
- [TripDetails styles](../../src/TripPlanner.Web/Components/Pages/Trips/TripDetails.razor.css) isolate Overview styling.
- [ActionIcon](../../src/TripPlanner.Web/Components/Shared/ActionIcon.razor) already has history, leg, item, share, and document glyphs.
- The user-shared [INSPINIA reference](https://webapplayers.com/inspinia/bootstrap/index.html), inspected in the browser, has a "Latest Project Updates" card with a leading icon, heading/category badge, timestamp, message, actor line, and separators. Its inspected card was approximately 645px tall and had no native overflow region; those dimensions are not adopted as requirements.

**Decision**: Use the reference's information hierarchy only, implemented with existing Bootstrap, theme tokens, and ActionIcon. Place the feed in the right Overview column above Sharing, beside Travel Legs. Remove the three superseded widgets and the "There's more to explore" filler. Category labels follow their update title. Do not copy reference code/assets, introduce another theme framework, or label feed size as unread notifications.

**Rationale**: The requested placement uses the existing right column while the card retains its own viewport-bounded scroll region. Travel Legs remain independently visible in the left column.

**Alternatives considered**: Replacing Travel Legs/Sharing, spreading the feed across Details/Map, or importing template assets would unnecessarily change working behavior.

Subject references use the existing [EntryPageUrls](../../src/TripPlanner.Web/Features/EntryPages/EntryPageUrls.cs) Details/table fragments rendered by [TripItineraryTable](../../src/TripPlanner.Web/Components/Trips/TripItineraryTable.razor). Do not send viewers to the edit-only leg/item entry pages.

## 7. Viewport-bound scrolling needs measured space

**Decision**: A small disposed module observes only the card's available height using its top position and the visual viewport. It sets a component-owned CSS custom property; Blazor owns all content. The card is a flex column: header and composer do not shrink, list uses `min-height: 0; overflow-y: auto`. Observe viewport resize, sidebar/layout changes, and mobile keyboard changes; coalesce measurements. Fall back to a CSS viewport bound before interop initializes. If the viewport cannot fit accessible controls and a small list, allow ordinary page scrolling instead of clipping or shrinking controls.

**Rationale**: `height: 100%` without a definite parent height and a hardcoded pixel card do not meet the requirement. Pure viewport subtraction with a guessed page-header height breaks when titles wrap.

**Alternatives considered**: Global body scroll locks interfere with navigation and mobile accessibility. DOM mutation of rows, auto-scroll on every refresh, and automatic polling are unnecessary.

## 8. Bound requests, not total history

**Decision**: Page 50 entries by default, maximum 100. Use `(recorded_at_utc DESC, trip_update_id DESC)` keyset pagination, a validated opaque cursor, and a matching trip index. Offer Load older inside the list and Refresh in the header. Refresh restarts from the newest page; successful note submission prepends/reconciles its returned entry without clearing the composer on failure. No auto-refresh requirement.

**Rationale**: The feature is expected to evolve indefinitely; a scroll box must not imply unbounded fetch/render. Timestamp alone is not a stable cursor.

**Alternatives considered**: Unbounded lists grow without limit. Offset pagination can duplicate/skip rows under concurrent inserts. Infinite scroll is not required to provide reliable accessible history.

## 9. Validation capability and observed baseline

**Decision**: Reuse xUnit/VSTest, bUnit, real PostgreSQL Testcontainers, WebApplicationFactory, and existing Microsoft.Playwright. No package additions.

**Observed 2026-10-20**:

- Docker daemon responded with server version `29.8.2`.
- Node `v22.20.0`; .NET SDK `10.0.402`.
- No `global.json` runner override; test projects use Microsoft.NET.Test.Sdk and xUnit v2, so VSTest filters apply.
- Canonical local/CI runner is `dotnet test TripPlanner.slnx` (CI uses Release/`--no-build`).
- Focused pre-implementation baseline: `dotnet test .\tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj --no-restore --filter 'FullyQualifiedName~TripDetailsTableViewTests|FullyQualifiedName~TripDetailsPrintButtonTests' --verbosity minimal` exited 0: **42 passed, 0 failed, 0 skipped**. Existing compiler/analyzer warnings were not changed.
- [TripDetailsTableViewTests](../../tests/TripPlanner.Web.Tests/Trips/TripDetailsTableViewTests.cs) explicitly assert the old widgets/top-row structure; update those assertions intentionally while preserving permission/link/timeline tests.
- [TripTableViewFlowTests](../../tests/TripPlanner.E2E.Tests/TripTableViewFlowTests.cs) contains skipped placeholders. Those do not constitute browser evidence.

**Alternatives considered**: SQLite/mocks cannot establish PostgreSQL transaction, constraint, lock, or keyset semantics. Browser reference inspection and bUnit cannot prove the implemented viewport behavior.

No unresolved design questions remain. New-feature runtime validation and a full-suite baseline have not been executed in this planning phase.
