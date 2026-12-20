# Contract: Dashboard Summary API

**Feature**: `048-dashboard-now` | Companion to [`dashboard-ui.md`](dashboard-ui.md). This file is the wire contract of the one new endpoint, its limits, its errors, and the access rules the SQL must enforce. `DashboardContracts.cs`, the endpoint, the SQL files, and `DashboardApiClient` MUST mirror it; the tests in `plan.md` fail when they disagree. Decisions and alternatives are in [`research.md`](../research.md) D1 to D12; the behavioral rules are in [`data-model.md`](../data-model.md).

## 1. Endpoint

| | |
|---|---|
| Method and route | `GET /api/dashboard/summary` |
| Endpoint name | `GetDashboardSummary` |
| Group | `MapGroup("/api/dashboard").RequireAuthorization(AuthenticatedUserPolicy).WithTags("Dashboard")` |
| Mapping | `MapDashboardEndpoints()` called from `UseTripPlannerApi`, next to `MapTripEndpoints()` |
| Handler | Thin: `ICurrentUser`, `IDashboardSummaryService`, `IAuditRepository`, `IClock`, `HttpRequest`, `CancellationToken` |
| Side effects | None except one audit insert after a successful read (section 7) |
| Idempotent and safe | Yes (GET, read-only) |

## 2. Authentication and authorization

- The group requires the same authenticated-user policy as every other API group. An unauthenticated or token-less request gets the standard **401** with no data.
- The caller's identity comes only from the validated claims: `currentUser.UserId` (object id or `sub`) and `currentUser.Email` (the email claim, used to match email-created shares case-insensitively). **No request value is read for identity.** The handler has no `userId`, `ownerId`, or `tripId` parameter; such query values and headers (other than the authentication headers the auth handler itself validates) are ignored and never reach SQL.
- Access is evaluated in SQL for every part of the response (section 6). There is no endpoint-level per-trip check because the endpoint has no trip target; a trip the caller cannot open produces no row anywhere.

## 3. Request

```text
GET /api/dashboard/summary[?limit=<integer>]
Authorization: Bearer <access token for the Trip Planner API>
```

| Parameter | Rule |
|---|---|
| `limit` (optional) | Maximum number of `otherTrips`. Absent: **6**. Exactly one value; two or more `limit=` values: **400**. Must be an optionally signed integer of digits; anything else (`abc`, ``, `1.5`, `0x10`, `6,7`, ` 6`): **400**. Parsed value below 1: the default (6). Above 12: **12**. A digit string too long for a 32-bit integer is treated as out of range (positive: 12, negative: 6), not as non-numeric |
| Anything else | Ignored. In particular no identity, owner, trip id, scope, page, or search parameter exists |

No request body. No custom headers.

## 4. Response, 200 OK

JSON, camelCase (`JsonSerializerDefaults.Web`, the API default). Dates are `yyyy-MM-dd`; instants are ISO 8601 with a zero offset (always UTC), written `+00:00` as every other endpoint of this API writes them (`System.Text.Json` for `DateTimeOffset`; clients accept `Z` as well); `startLocal` is a date-time with no offset (`2027-03-14T09:40:00`); the two enums serialize as camelCase strings; `accessLevel` is the existing numeric `TripAccessLevel` (`0` owner, `1` collaborator, `2` viewer), as in `TripSummary`.

### 4.1 Example

```json
{
  "generatedAtUtc": "2027-03-14T23:00:00+00:00",
  "nowTrip": {
    "tripId": "7a0b8d6e-...",
    "name": "Tokyo spring",
    "startDate": "2027-03-15",
    "endDate": "2027-03-22",
    "referenceTimeZoneId": "Asia/Tokyo",
    "phase": "inProgress",
    "dayNumber": 1,
    "totalDays": 8,
    "daysUntilStart": null,
    "accessLevel": 0,
    "isOwner": true,
    "canAddItems": true,
    "plannedItemCount": 7,
    "nextUp": [
      {
        "itemId": "c1f0...",
        "kind": "travelLeg",
        "typeKey": "flight",
        "title": "JFK to HND",
        "startLocal": "2027-03-14T13:25:00",
        "startTimeZoneId": "America/New_York",
        "startsAtUtc": "2027-03-14T17:25:00+00:00",
        "endsAtUtc": "2027-03-15T16:10:00+00:00"
      }
    ]
  },
  "attention": {
    "draftCount": 3,
    "unassignedItemCount": 2,
    "unassignedTripCount": 1,
    "firstUnassignedTripId": "7a0b8d6e-...",
    "firstUnassignedTripName": "Tokyo spring"
  },
  "otherTrips": [
    {
      "tripId": "...", "name": "Lisbon", "startDate": "2027-05-02", "endDate": "2027-05-09",
      "updatedAtUtc": "2027-03-01T12:00:00+00:00", "itemCount": 5, "accessLevel": 1, "isOwner": false,
      "description": "Pastel de nata research."
    }
  ],
  "totalTripCount": 4
}
```

When no trip is in progress or upcoming, `nowTrip` is `null`. `attention` is always present. An account with no trips returns `nowTrip: null`, zero counts (drafts excepted), `otherTrips: []`, `totalTripCount: 0`.

### 4.2 Types (`TripPlanner.Contracts.Dashboard`)

```csharp
public sealed record DashboardSummaryResponse(
    DateTimeOffset GeneratedAtUtc,
    DashboardNowTrip? NowTrip,
    DashboardAttention Attention,
    IReadOnlyList<TripSummary> OtherTrips,
    int TotalTripCount);

[JsonConverter(typeof(DashboardTripPhaseJsonConverter))]       // camelCase strings, the TripDataChat precedent
public enum DashboardTripPhase { InProgress, Upcoming }

[JsonConverter(typeof(DashboardNextUpKindJsonConverter))]
public enum DashboardNextUpKind { TrackedItem, TravelLeg }

public sealed record DashboardNowTrip(
    Guid TripId,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    string ReferenceTimeZoneId,
    DashboardTripPhase Phase,
    int? DayNumber,
    int TotalDays,
    int? DaysUntilStart,
    TripAccessLevel AccessLevel,
    bool IsOwner,
    bool CanAddItems,
    int PlannedItemCount,
    IReadOnlyList<DashboardNextUpItem> NextUp);

public sealed record DashboardNextUpItem(
    Guid ItemId,
    DashboardNextUpKind Kind,
    string TypeKey,
    string Title,
    DateTime StartLocal,
    string StartTimeZoneId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc);

public sealed record DashboardAttention(
    int DraftCount,
    int UnassignedItemCount,
    int UnassignedTripCount,
    Guid? FirstUnassignedTripId,
    string? FirstUnassignedTripName);
```

`TripSummary`, `TripAccessLevel`, and `ApiError` are the existing types and are not modified. No type in this namespace has a user id, an owner id, an email, or a database row shape.

### 4.3 Field guarantees

| Field | Guarantee |
|---|---|
| `nowTrip.phase` | Never past; trips whose end date has passed in their own reference zone are never returned here |
| `nowTrip.dayNumber` / `daysUntilStart` | Exactly one is non-null, matching `phase`; see `data-model.md` 4.2 |
| `nowTrip.nextUp` | 0 to 3 items; unfinished only; stay legs never; chronological by `startsAtUtc` with the tie-break in `data-model.md` 4.5 |
| `otherTrips` | At most `limit`; never contains `nowTrip.tripId`; no duplicates; order per `data-model.md` 4.7 |
| `attention.*` | Exact integers (the Web applies the "99+" display cap); the first-trip fields are null together |
| Every id, name, title, and count | Belongs to a trip the caller owns or that is shared with the caller, or is the caller's own draft count |

## 5. Bounds

| Part | Maximum |
|---|---|
| `nowTrip` | 1 |
| `nowTrip.nextUp` | 3 |
| `otherTrips` | `limit`, at most 12 (default 6) |
| `attention` | 1 record |
| Text | `description` is `left(.., 500)`; other strings as stored |
| Database commands | 1 (no trips) or 2 (otherwise) |
| Response size | Constant in the number of trips, items, and drafts the account holds |

## 6. Access rules the SQL enforces

Every read in `GetDashboardFacts.sql` and `GetDashboardNextUp.sql` is parameterized (`@UserId`, `@CallerEmail`, `@NowUtc`, `@TripId`, `@Take`) and scoped as follows. `@UserId` and `@CallerEmail` are always the validated claims.

| Data | Scope in SQL |
|---|---|
| Trips | `trips.owner_user_id = @UserId`, **or** a `trip_shares` row with `member_user_id = @UserId` or `lower(member_email) = lower(@CallerEmail)` (when the email claim is present). One row per trip: owner beats collaborator beats viewer, so an owner who also has a share, or two matching share rows, never duplicates a trip |
| Legs and items | Joined to an accessible trip row on both `owner_user_id = <that trip's owner>` and `trip_id`. They are never selected by trip id alone and never by a caller-supplied id |
| Drafts | `parsed_item_drafts.user_id = @UserId AND review_status = 'pending_review'` |
| Profile zone | `users.user_id = @UserId` |
| Next-up | The same trip-access predicate, evaluated inside the query for `@TripId`; a trip id the caller cannot open returns no rows |

Access level to attention and to `canAddItems` follows `TripAccessLevels` (owner and collaborator can edit, viewer cannot); a viewer's trips never add to `unassigned*`.

## 7. Errors and audit

| Case | Status | Body |
|---|---|---|
| No or invalid authentication | 401 | Standard challenge; no data |
| `limit` given more than once, or not an integer | 400 | `ApiError`: `{ "code": "validation_failed", "message": "limit must be a whole number.", "details": { "field": "limit" } }` (fixed text, no echo of the input) |
| Unexpected failure (database down, bug) | 500 | No exception, SQL, host, or path text from this endpoint: the handler does not catch or format exceptions. Hosted Kestrel returns an empty 500 body; the Development exception page applies in Development only, as for every endpoint. The Web shows its own fixed message |
| Caller has no trips, no drafts | 200 | The empty response in 4.1 |
| A caller-supplied `userId`, `ownerId`, or `tripId` query value | 200 | Ignored; the response is the caller's |

`ApiError` is this API's consistent problem body (used by every validation failure); the endpoint adds no other error shape.

**Audit**: after a successful read the handler records `AuditOperations.TripRead` on resource type `"trip-list"` with no resource id and result `AuditResults.Success`, at `IClock.UtcNow`, for `currentUser.UserId` (FR-036: the same event the Trips list records). The row contains no trip id, name, count, or draft data. A failed or refused request records nothing here (the existing trip-route denial middleware does not watch this path; see research D11).

## 8. Web client contract (`TripPlanner.Web/Features/Dashboard`)

```csharp
public interface IDashboardApiClient
{
    Task<DashboardSummaryResponse> GetSummaryAsync(int? limit = null, CancellationToken ct = default);
}
```

| Behavior | Rule |
|---|---|
| Request | `GET /api/dashboard/summary` with no query when `limit` is null, else `?limit=<n>` (invariant digits); the page passes null |
| Registration | `AddHttpClient<IDashboardApiClient, DashboardApiClient>` with base address `https+http://api` and `AuthenticatedApiTokenHandler`, next to the other clients |
| Success | `GetAsync`, then `EnsureSuccessStatusCode()`, then `ReadFromJsonAsync<DashboardSummaryResponse>` with the default web options (enums are strings through the contract converters) |
| Non-success status | `EnsureSuccessStatusCode()` throws `HttpRequestException` so `ApiComponentBase.CallApiAsync` can hand a lost or stale token to `IApiChallengeHandler`; the page never displays the exception text |
| Empty or `null` body on 200 | Throws `InvalidOperationException` (a failure, not an empty dashboard) |
| Cancellation | The token is passed to both `GetAsync` and `ReadFromJsonAsync` |
| Calls per page load | Exactly one (signed in); zero for a visitor. The circuit makes the call on the server, so a browser network log cannot count it; `DashboardViewStateTests` pins it with a stub client, and the E2E tests assert only that the browser never calls the API itself |

## 9. Checks that pin this contract

- `DashboardApiClientTests`: request path, `limit` forwarding and canonical digits, cancellation token passed, status-error throws, enum string round trip.
- `GetDashboardSummaryEndpointTests` and `DashboardIsolationTests` (Api, real PostgreSQL): the table in section 3 for `limit`, the 401, the 200 shapes and bounds, forged identifiers, the isolation matrix, and the audit row.
- `DashboardReadRepositoryTests` (Database, real PostgreSQL): every row of section 6.
- A source-level test (Api) that `GetDashboardSummaryEndpoint.cs` declares no `userId`, `ownerId`, `tripId`, or `email` parameter and contains no `catch` or `Exception.Message`.
