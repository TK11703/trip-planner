# Data Model: Latest Trip Updates

## New table: `trip_updates`

| Column | Type / nullability | Meaning and constraint |
|--------|--------------------|------------------------|
| `trip_update_id` | uuid, PK | Server-generated immutable identity; stable ordering tie-break |
| `trip_id` | uuid, required | FK to `trips`, `ON DELETE CASCADE`; authorization boundary |
| `category` | text, required | Check: `audit`, `leg`, `item`, `share`, `note` |
| `operation` | text, required | Fixed server vocabulary; `note.added`, `trip.created`, `trip.updated`, `leg.created/updated/deleted`, `item.created/updated/deleted`, `share.added/updated/removed` |
| `subject_type` | text, required | `trip`, `leg`, or `item`; Share/Note/Audit use trip |
| `subject_id` | uuid, required | Trip ID or historical leg/item ID; not a permission grant |
| `subject_title` | text, required | Safe bounded title snapshot, max 200 characters; no private reservation details |
| `message` | text, required | Sanitized, trimmed nonblank plain text; new Notes max 500 characters, historical messages retain their original 4,000-character bound |
| `actor_user_id` | text, required | Actual authenticated caller, never substituted with owner ID |
| `actor_display_name` | text, nullable | Snapshot from validated identity; bounded to 200 characters; UI uses "Traveler" if unavailable, never exposes raw account ID/email |
| `workflow_source` | text, required | Server-set `application` or `inbox-planner`; no public arbitrary process claim |
| `recorded_at_utc` | timestamptz, required | Absolute submission/action instant, mapped as UTC DateTimeOffset |
| `client_request_id` | uuid, nullable | Required for Note submission, null for generated activity |

### Constraints and indexes

- Index `(trip_id, recorded_at_utc DESC, trip_update_id DESC)` supports bounded newest-first page queries.
- Unique partial index `(trip_id, actor_user_id, client_request_id)` where request ID is non-null prevents duplicate Notes on a retried submission.
- Check category/operation/subject combinations: Audit = trip creation/update; Leg = leg actions; Item = item actions; Share = share actions with trip subject; Note = `note.added` with trip subject and request ID.
- Trip-subject rows require `subject_id = trip_id`. Leg/item membership is verified from the affected owner/trip-scoped row during insertion, not trusted from request fields.
- `client_request_id` is null for non-Note entries. A Note's workflow is `application`.
- Note text is normalized to LF line endings, trimmed, and stripped of control characters except newline and tab before persistence. Safe text bounds are enforced before persistence and reflected in database constraints. Existing unbounded itinerary titles are shortened for summaries only, never rejected or changed by this feature.
- Do not FK `subject_id` to leg/item tables: deletion history must survive. A scoped join determines whether the subject can still be linked.
- Generated summaries MUST NOT copy arbitrary JSON payloads, field-level before/after values, email addresses, confirmation codes, raw email content, or security-audit identifiers. User Notes remain explicitly shared plain text and are not silently redacted; never log their contents.

## Migration

The original `Scripts/Schema/026_trip_updates.sql` creates the table, constraints, and indexes with its original 4,000-character message bound. Preserve its applied content and checksum.

`Scripts/Schema/027_trip_note_length.sql` adds a Note-only 500-character check using `NOT VALID`. PostgreSQL enforces this check on new writes without scanning or modifying append-only historical Notes longer than 500 characters. Existing Notes remain readable and are never truncated. Do not edit applied scripts or modify migration ledger checksums.

The existing ledger/checksum/advisory-lock initialization governs application. Validate both fresh-database and existing-data upgrades. No seed data is part of the migration.

## Trusted mutation context

Use a typed, immutable non-wire context containing caller user ID, validated caller email, display name, and workflow source. Define the repository argument type in Database with accessibility for API callers; "internal" here means application-owned, not a C# accessibility modifier on that argument type. API code constructs it from `ICurrentUser`; it is not a request contract and cannot be deserialized from the client. The append writer itself can remain C# internal.

The resolved owner remains a separate parameter for SQL scoping. `application` applies to ordinary actions, `inbox-planner` to explicit accepted draft creation. No anonymous/system actor fallback is introduced.

### Persistence boundary

For trip metadata, leg/item mutations, share mutations, and Notes:

1. Open the repository's connection and start a transaction.
2. Lock the trip row by actual trip/owner identity; recheck the relevant caller permission in SQL using the existing stable-ID/email semantics. Share management/deletion of a trip remains owner-only.
3. Perform the guarded mutation using explicit columns and parameters.
4. Insert exactly one corresponding activity with the same connection/transaction when an actual change occurred.
5. Commit. Exceptions roll back both; zero/denied results produce no activity.

Trip creation inserts its initial Audit entry in the transaction that creates the trip; the new owner must equal the authenticated caller. Trip deletion cascades feed rows, not a new permanent deletion activity.

All trip mutation and share-revocation paths use the same per-trip lock. A submission linearized before revocation may commit; one linearized after revocation must fail. Avoid global locks. Reads use a current-membership SQL predicate and resolved owner scoping, with no unguarded follow-up fetch.

An internal `TripUpdateWriter` only appends rows using a supplied connection/transaction; it is not a second repository connection or a generic unit-of-work framework.

### No-change results

Compare meaningful persisted fields using PostgreSQL `IS DISTINCT FROM`, excluding maintenance timestamps. An unchanged save returns the endpoint's existing successful response but creates no activity. Internal outcomes distinguish `Applied`, `Unchanged`, and `NotFoundOrDenied` so an unchanged save cannot accidentally become 404.

Share upsert distinguishes add, access/display change, and unchanged state under the transaction lock. Display-only persisted changes count as `share.updated`, with a general safe summary. Existing notification/audit behavior is not repurposed as the activity writer.

### Inbox Planner confirmation

Lock the caller-owned draft, recheck its review status, then lock/authorize the target trip. Reuse internal item/leg insert routines on that same connection/transaction; record a single Leg/Item activity and the confirmed entity reference together. A repeated confirmation of the same accepted draft returns its original result without a second creation. A rejected or unaccepted draft generates no trip activity.

The Database layer owns this transaction; focused API confirmation orchestration retains validation and permission policy. Do not expose database connection/transaction types through public contracts. Keep notification/audit/index behavior outside the new feed writer, preserving existing supported behavior.

## State transitions

### Manual Note

`draft -> validating -> persisted` or `draft -> failed (draft retained)`.

- New Note uses a new `client_request_id`.
- Retry after uncertain transport failure reuses that ID.
- An existing ID with identical normalized text returns the original Note; different text returns conflict.
- No editing/deleting an individual saved Note; a correction is another Note.

### Generated activity

`authorized action -> mutation + activity committed` or `no mutation + no activity`.

- No entry for reads, failed operations, no-change saves, or a second audit hook.
- Actor and subject snapshots are immutable after recording.
- Notes do not also generate an Audit activity.

## Lifecycle and visibility

- Every current trip member sees the same trip feed; viewers have no Note write permission.
- Removed members lose the feed immediately on their next request; no independent update-by-ID route bypasses trip access.
- Leg/item deletion keeps safe historical text but yields `subjectAvailable = false`.
- Trip deletion removes all feed entries by cascade.
- No cross-trip move is added. If existing reassignment changes a subject's trip, history remains a past action of its original trip, and live-link resolution must not reveal the new trip.

## Public read model

Map internal rows to the response in [API contract](contracts/trip-updates.md). Return display-safe actor labels, not raw actor IDs or sharing identifiers. Resolve subject availability with scoped joins in the page query to avoid N+1 lookups.
