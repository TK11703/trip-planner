# API Contract: Trip Updates

New additive routes under the existing authenticated trip route group. Shared DTOs belong in `TripPlanner.Contracts/TripUpdates`; never expose database rows. Cancellation flows through all layers. Existing mutation routes retain their public request/response shapes.

## GET `/api/trips/{tripId}/updates`

### Query

| Parameter | Rule |
|-----------|------|
| `pageSize` | Optional integer, default 50, valid 1..100 |
| `before` | Optional opaque cursor from `nextCursor`; maximum 512 characters |

The cursor carries the previous page's final UTC timestamp and update UUID, is bound to the trip, and is strictly validated. It grants no access. Reject malformed values, invalid timestamps/UUIDs, or a different trip binding with 400 rather than ignoring them.

### Success: 200

```json
{
  "items": [
    {
      "tripUpdateId": "00000000-0000-0000-0000-000000000033",
      "tripId": "00000000-0000-0000-0000-000000000001",
      "category": "leg",
      "operation": "leg.updated",
      "subjectType": "leg",
      "subjectId": "00000000-0000-0000-0000-000000000002",
      "subjectTitle": "Flight to London",
      "subjectAvailable": true,
      "message": "Updated leg: Flight to London.",
      "actorDisplayName": "Traveler",
      "workflowSource": "application",
      "recordedAtUtc": "2026-10-20T20:15:00Z"
    }
  ],
  "nextCursor": null
}
```

- Fixed wire category tokens: `audit`, `leg`, `item`, `share`, `note`. Display labels/colors/icons are a UI mapping, not supplied by the server or user.
- UTC timestamps are absolute instants, not local date/time strings.
- `items` is non-null; an authorized empty trip returns `[]`. No fabricated entries for pre-feature history.
- Historical Notes created before the 500-character limit remain unchanged and may contain up to 4,000 characters. The new limit applies to new Note submissions, not feed reads.
- Order by `(recorded_at_utc DESC, trip_update_id DESC)`; next page uses strict tuple comparison and fetches at most `pageSize + 1` to derive the cursor.
- Concurrent new entries are shown on Refresh, not injected into an already requested older page. A newly committed action with an older transaction timestamp is discoverable on Refresh; pagination is not a historical snapshot guarantee.
- No total/unread count is required. `nextCursor` is null at the end.
- The page query enforces both resolved owner and current caller membership. Return an authorization sentinel in the same statement/query result so an empty authorized feed can be distinguished from access revoked after the endpoint resolver check.
- Raw actor user IDs, emails, share member IDs, security results, and reservation secrets are not response fields.
- `subjectAvailable` is determined by a same-trip/owner join. Construct UI links from known local routes, not message text or arbitrary URLs.

### Failures

- 401: not authenticated, through existing authentication middleware.
- 404: trip missing or caller denied, using the existing indistinguishable not-found policy.
- 400: invalid page size/cursor.
- Unexpected errors reach existing standard exception handling with sanitized ProblemDetails; never return an empty success response.

## POST `/api/trips/{tripId}/updates/notes`

### Request

```json
{
  "clientRequestId": "00000000-0000-0000-0000-000000000034",
  "message": "Meet in the hotel lobby at 08:30."
}
```

- Nonempty UUID `clientRequestId` is generated once for a new draft and retained for retries.
- Normalize line endings, remove control characters except newline/tab, trim, then require 1..500 characters. Treat and render the message as plain text; never interpret it as markup.
- No writable actor, owner, timestamp, category, workflow source, or leg/item subject properties. Server determines Note category and trip subject.
- Actor comes from validated claims; authorization is owner or current collaborator, rechecked within the transaction.

### Success

- 201 Created for a new Note, response body is the same entry DTO used by GET.
- 200 OK for an identical retry with the same `(trip, actor, clientRequestId)` and normalized text; return the original entry/time.
- Use the collection route as the Location for 201; no separate unauthenticated/update-by-ID retrieval route is added.
- Generated category is `note`, operation `note.added`, subject is the trip, workflow source `application`.

### Failures

- 400: invalid/blank/too-long text or empty request UUID.
- 401: unauthenticated.
- 404: missing/denied trip, including viewers attempting to write.
- 409: the request UUID already identifies a Note with different text; do not overwrite it.
- Unexpected persistence errors roll back and reach standard error handling; no phantom Note.

For expected 400/404/409 errors follow the repository's existing `ApiError` response convention and document typed endpoint metadata. Unhandled failures remain sanitized ProblemDetails. Do not silently migrate existing endpoints' error contracts.

## Automatic activity integration contract

| Trigger | Category / operation | Subject | Origin |
|---------|----------------------|---------|--------|
| Trip creation | Audit / `trip.created` | trip | Application |
| Actual metadata change | Audit / `trip.updated` | trip | Application |
| Leg create/update/delete | Leg / `leg.created/updated/deleted` | affected leg | Application |
| Item create/update/delete | Item / `item.created/updated/deleted` | affected item | Application |
| Share add/change/remove | Share / `share.added/updated/removed` | trip | Application |
| Accepted draft creates leg/item | Normal Leg/Item create | accepted entity | Inbox Planner |
| Manual Note | Note / `note.added` | trip | Application |

Each successful actual mutation inserts one activity using the same connection/transaction as its write. Bulk side effects, such as unassigning items when deleting a leg, are described by that initiating leg activity rather than synthesized per-row duplicate activities. Failed/no-op/read actions do not create activity.

Trip deletion removes its feed and does not create a surviving deletion event. Existing security auditing remains separate and unchanged; no additional update is created from audit or notification calls.

## Web client

Prefer a focused `ITripUpdatesApiClient` / `TripUpdatesApiClient` over expanding the already broad `ITripApiClient`. Use the existing authenticated HttpClient/challenge infrastructure, typed DTOs and explicit error handling. A null/malformed successful body is a protocol error, not an empty list. Do not introduce default interface methods that make missing implementations appear successful.

The feed component receives `TripId`, access/CanEdit state, and the existing time-zone presentation context. These are presentation hints only; the server remains authoritative. A route/trip change cancels in-flight requests, clears prior-trip entries/drafts, and ignores stale completions.
