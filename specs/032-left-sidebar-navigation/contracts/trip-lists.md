# Trip List API Contract

## Existing endpoint, additive query

`GET /api/trips?scope={scope}&page={page}&pageSize={pageSize}`

Uses existing authenticated-user policy, bearer-token handling, claims-based ICurrentUser, audit trip-read event and cancellation flow. Do not add a public owner/member/email selector. UI route `/shared` is not a new API authorization boundary.

| Query | Accepted / normalization |
|---|---|
| scope | Optional. Missing = `accessible` (existing behavior). Explicit exact tokens `accessible`, `owned`, `shared`. Empty, unknown, numeric, mixed-case or repeated scope → 400. |
| page | Existing integer binding; missing/non-positive → 1. Preserve valid positive int values. Scoped SQL offset arithmetic must not overflow int multiplication. |
| pageSize | Existing integer binding; missing/non-positive → 12; maximum 50 via QueryLimits. |

Malformed integer binding remains an HTTP 400 as under the current Minimal API. Validate explicit scope before database work. For invalid scope, return typed BadRequest of the existing `ApiError.ValidationFailed(message, "scope")` envelope (the established trip-validation convention); do not introduce a second feature-specific error schema. Preserve the application's standard authentication and scope failures (401 unauthenticated, 403 insufficient configured API scope) without invoking the repository.

## Successful response

200 `TripListResponse`, unchanged fields and existing serializer conventions:

- Trips: existing TripSummary array (TripId, Name, StartDate, EndDate, UpdatedAtUtc, ItemCount, AccessLevel, IsOwner, Description).
- Page and PageSize: effective values after existing coercion.
- TotalCount: trips in selected authorized audience before pagination.

No database entities or membership emails/IDs returned. Keep the existing enum/date serialization, rather than inventing new wire encodings.

### Audience

- **accessible**: compatibility path, existing owned-or-shared semantics. Existing default caller behavior is retained; not the request made by the new Trips/Shared screens.
- **owned**: owner equals authenticated caller. IsOwner=true and AccessLevel=Owner.
- **shared**: owner differs and current membership matches caller stable ID or claim-derived email, with existing case-insensitive/null-safe email semantics. IsOwner=false. No unrelated trip or owned trip appears, regardless of pagination parameters.

Scoped results have one record per trip; matching two membership rows cannot duplicate cards/counts. If matched share levels conflict, display Viewer conservatively; otherwise Collaborator. This is list metadata only. Detail and writes continue using the existing access resolver/owner-scoped SQL and can reject access revoked after listing.

Scoped SQL filters first, counts distinct trip rows, orders `start_date DESC, trip_id ASC`, then pages. ItemCount counts legs/items once each, Description preview remains capped to 500 characters. An empty out-of-range page returns empty Trips but retains the filtered TotalCount. No null/sentinel trip from the internal count projection reaches JSON.

### Request examples

| Request | Intended caller / outcome |
|---|---|
| `/api/trips?page=1&pageSize=12` | Existing callers, including draft placement, keep accessible behavior |
| `/api/trips?scope=owned&page=1&pageSize=12` | Trips page; owned only |
| `/api/trips?scope=shared&page=1&pageSize=12` | Shared page; non-owned membership only |
| `/api/trips?scope=shared&page=2147483647&pageSize=50` | No offset overflow; empty page with filtered total |
| `/api/trips?scope=someone-else` | 400, no SQL execution |
| `/api/trips?scope=owned&scope=shared` | 400, not arbitrary first-value selection |

## Layer contracts

- Contracts: add TripListScope vocabulary; reuse TripSummary and TripListResponse. No Web reference to Database.
- Web: retain `GetTripsAsync(page, pageSize, ct)`; add `GetOwnedTripsAsync` and `GetSharedTripsAsync` with the same paging/cancellation pattern. Build explicit canonical scope tokens. Test request URLs using an HTTP handler, not just stub return values.
- API: parse/validate scope in the existing GetTrips slice; derive caller ID/email through ICurrentUser; coerce limits and delegate. Keep endpoint thin and preserve audit behavior.
- Database: retain existing `GetPageAsync` compatibility signature; add scoped overload, routing Accessible to current query and Owned/Shared to proposed `Scripts/Queries/Trips/GetScopedTripsPage.sql`. Parameterize scope, identity, email, limit and offset; use explicit columns, CommandDefinition and cancellation. Use a private nullable count/page row mapper, not a new public database entity.
- Existing recent trips, detail, sharing, email ingestion and chat APIs are unchanged.

## Required contract proof

API tests verify auth/scope validation, claims-derived identity, query coercion, audit/cancellation forwarding and existing default behavior. Real PostgreSQL repository/API tests prove owned/shared isolation, ID/email matching, deduplication, counts/order/pagination, last-membership revocation, owner exclusion and no offset overflow. Fake-repository HTTP tests alone do not prove SQL semantics.
