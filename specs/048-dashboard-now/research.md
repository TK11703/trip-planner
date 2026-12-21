# Research: Signed-in Dashboard ("Home") Rework

**Feature**: `048-dashboard-now` | Source: audit of `src/TripPlanner.Api` (trips endpoints, `TripAccessResolver`, `CurrentUser`, DI and endpoint mapping), `src/TripPlanner.Database` (SQL files, repositories, schema scripts 000-029, `TimelineRepository`), `src/TripPlanner.Contracts` (`TripContracts`, `QueryLimits`, `TimezoneContracts`, `IClock`, `ApiError`), `src/TripPlanner.Web` (`Home.razor`, `RecentTripsList`, `TripCard`, `TripApiClient`, `ApiComponentBase`, `QuickNav`, `quickNavigation.js`, `tripFocus.js`, `tokens.css`, `app.css`, `components.css`, `MainLayout`), `tests/*` (Api, Database, Web, E2E), and `docs/design` on 2026-12-20, with `main` at `d281112` (046 and 047 merged).

## Baseline (before)

| Measure | Value |
|---|---|
| Home page | `Components/Pages/Home.razor`, `@rendermode InteractiveServer`, `EntryPageHeading "Home"` (the page's `h1`), a photo hero (`.hero-welcome`, `home-hero.jpg`, 626 KB, CC BY-SA) with an eyebrow, an `h2` headline, a lead, two actions ("Plan a trip" and "Review recent trips" signed in; "Sign in to begin" and "See how it works" for visitors) and four transport cues; then `RecentTripsList` (signed in); then three planning-tip cards (everyone); then three value cards (visitors) |
| Recent list | `RecentTripsList.razor` loads in `OnInitializedAsync` through `ITripApiClient.GetRecentAsync(3)` -> `GET /api/trips/recent?limit=3`. The endpoint is **owner-only** (`GetRecentTrips.sql` filters `t.owner_user_id`), ordered by `updated_at_utc`. The error branch prints `ex.Message` (`CallApiAsync` forwards it) |
| Trips list | `GetTripsPage.sql`: access is `trips` owned **UNION ALL** `trip_shares` matched by `member_user_id = @OwnerUserId` or `lower(member_email) = lower(@CallerEmail)`; item count is legs (all kinds) plus tracked items; description is `left(.., 500)`. The two arms are not de-duplicated (a trip both owned and shared to its owner, or two matching share rows, repeats) |
| Access checks | `TripAccessResolver` -> `GetTripAccess.sql` (`owner`, `collaborator`, `viewer`, no row = no access). Items and legs are always written with the **trip owner's** `owner_user_id` (`TrackedItemEndpoints`: `access.OwnerUserId`), which is why `GetTripTimeline.sql` filters `owner_user_id = @OwnerUserId AND trip_id = @TripId` with the resolved owner |
| Schema | `trips(owner_user_id, start_date date, end_date date)`; `trip_legs(owner_user_id, trip_id, leg_kind 'stay'/'travel', transportation_mode, start_at, end_at, start_local, start_time_zone_id, end_local, end_time_zone_id, sort_order)`; `tracked_items(owner_user_id, trip_id, trip_leg_id NULL, item_type, starts_at, ends_at, start_local, start_time_zone_id, sort_order)`; `trip_shares(trip_id, member_user_id, member_email, access_level)`; `parsed_item_drafts(user_id, review_status 'pending_review')`; `users(user_id, time_zone_id NOT NULL DEFAULT 'UTC')`. No trip time-zone column exists |
| Indexes | `trips (owner_user_id, trip_id)`; `trip_legs (owner_user_id, trip_id, start_at, sort_order)`; `tracked_items (owner_user_id, trip_id, starts_at, sort_order)`, `(owner_user_id, trip_id, trip_leg_id, starts_at, sort_order)`; `trip_shares (member_user_id, trip_id)` and `(trip_id)`; `parsed_item_drafts (user_id, created_at_utc DESC) WHERE review_status = 'pending_review'`. No index on `lower(member_email)`; no `trip_id`-only index on legs or items |
| Time zones | One catalog: `TimezoneOptions` (BCL `TimeZoneInfo`, canonical IANA ids; `FindTimeZone` returns null for an unsupported or missing id). "Today in a zone" already exists in `AskTripDataEndpoint` (`TimeZoneInfo.ConvertTime(clock.UtcNow, tz)` with a UTC fallback) and the timeline uses `TimezoneOptions.FindTimeZone`. No NodaTime. Items and legs store local wall clock + zone id + UTC instant (`TripInstant.ToInstant`). The Web formats `MMM d, yyyy, h:mm tt` + short zone name with `TripPrintFormatting.GetShortZoneName` (`DraftReviewCard.FormatWhen`) |
| Clock | `IClock` (`SystemClock`) is a singleton in the API DI; tests substitute it through `ConfigureTestServices` |
| API conventions | One static `Map*Endpoints` per feature, one file per operation, thin handler with `ICurrentUser`, repository, `IAuditRepository`, `IClock`, `CancellationToken`; validation failures are `TypedResults.BadRequest(ApiError.ValidationFailed(..))`; reads record `AuditOperations.TripRead` on resource `"trip-list"`. There is no `AddProblemDetails` or exception handler; denied-access audit middleware only watches `/api/trips` |
| DB conventions | SQL in `Scripts/Queries/<Feature>/*.sql`, loaded by `ISqlFileProvider`, run with `CommandDefinition(.., cancellationToken)`; `TimelineRepository` already reads **two result sets in one command** through `QueryMultipleAsync` |
| Web conventions | One `I<Feature>ApiClient` per feature with `AddHttpClient<..>().AddHttpMessageHandler<AuthenticatedApiTokenHandler>()`; components call the API through `ApiComponentBase.CallApiAsync` (challenge-aware); module-based JS interop (`QuickNav`) |
| Bottom bar (047, merged) | `.app-content` already pads its bottom by `1.25rem + var(--tp-bottom-nav-offset)`; `html` has `scroll-padding-block-end`; the chat button and notices lift by the same variable; the bar is `position: fixed` at `--tp-z-bottom-nav` |
| Styling homes | Global token-driven sheets: `components.css`, `trip-surfaces.css` (038), `app.css`; scoped `*.razor.css` for shell chrome. `TripCard` styles live in `components.css` and `app.css` |
| Tests | Api: `PostgresApiFactory` (Testcontainers `pgvector/pgvector:pg16`, `X-Test-User` and `X-Test-Email` headers, collection `ApiPostgres`); Database: `PostgresFixture` (collection `Postgres`); Web: bUnit, twelve hand-written `ITripApiClient` fakes (so adding a member to `ITripApiClient` would touch them), `Theme/*` static CSS tests (`WebAssets`), E2E `SignedInAppUnderTest*` attributes that skip without a storage state |

## Decisions

### D1 - One read-only slice: `GET /api/dashboard/summary`

- **Decision**: New feature folder `Features/Dashboard` in the Api project, mapped by `MapDashboardEndpoints()` (group `/api/dashboard`, `.RequireAuthorization(AuthenticatedUserPolicy)`, tag `Dashboard`), one operation `GET /api/dashboard/summary` named `GetDashboardSummary`. Files: `DashboardEndpointRouteBuilderExtensions`, `GetDashboardSummaryEndpoint` (thin handler), `DashboardSummaryService` (orchestration), `DashboardTimeRules` and `DashboardSelection` (pure static rules). Database project: `Dashboard/IDashboardReadRepository` + `DashboardReadRepository` and two SQL files. Contracts project: `Dashboard/DashboardContracts.cs`. DI: two lines in `AddTripPlannerApi` (`IDashboardReadRepository`, `IDashboardSummaryService`); one line in `UseTripPlannerApi` (`MapDashboardEndpoints`).
- **Why**: FR-031 asks for a vertical slice with a thin handler, a focused service, and database access in the Database project. A new folder rather than a Trips operation because the response spans trips, items, and inbox drafts; `Notifications` and `TripUpdates` are the same shape (own group, own service). `/summary` leaves room for sibling reads without renaming. Keeping it out of `/api/trips` keeps `/api/trips/{tripId}` route semantics (and the trip-only denied-access audit filter) from applying to a call that has no trip id.
- **Alternatives**: `GET /api/trips/dashboard` (rejected: couples to the trip route group and the trip-only denial middleware for a non-trip resource; the Trips slice would own inbox data); extending `/api/trips/recent` (rejected: FR-037 requires it unchanged); several smaller endpoints (rejected: FR-003 and SC-004 require one request).

### D2 - Response shape is a bounded DTO tree, with no database entity

- **Decision**: `DashboardSummaryResponse(GeneratedAtUtc, NowTrip?, Attention, OtherTrips, TotalTripCount)`. `NowTrip` carries identity, name, dates, `ReferenceTimeZoneId`, `Phase` (`inProgress` or `upcoming`), `DayNumber` (in progress), `TotalDays`, `DaysUntilStart` (upcoming), `AccessLevel`, `IsOwner`, `CanAddItems`, `PlannedItemCount`, and `NextUp` (at most 3). `Attention` carries `DraftCount`, `UnassignedItemCount`, `UnassignedTripCount`, and the first affected trip's id and name. `OtherTrips` reuses the existing `TripSummary` unchanged. Phase and next-up kind serialize as camelCase strings (`JsonStringEnumConverter<T>` subclass, the `TripDataChat` precedent); `AccessLevel` stays the existing numeric `TripAccessLevel`, as in `TripSummary`. Full contract in [`contracts/dashboard-summary-api.md`](contracts/dashboard-summary-api.md).
- **Why**: FR-032 and FR-035. The Web needs numbers, not sentences (status text is presentation and belongs with the other formatting); returning numbers keeps the API testable without string coupling. Reusing `TripSummary` satisfies "existing trip-summary shape" and lets `TripCard` stay untouched in content.
- **`PlannedItemCount` rather than "item count"**: the spec's empty states need "no items at all" versus "items exist but none remain", and a trip with only stay legs must read "Nothing planned yet". The existing `ItemCount` (all legs plus tracked items) would call such a trip non-empty. `PlannedItemCount` is tracked items plus **travel** legs (the pool next-up draws from) and is not displayed; the card's visible count is unaffected.
- **Alternatives**: returning pre-rendered status strings (rejected: couples API to copy and to culture); returning all items (rejected: unbounded, FR-035); returning `Today` for the trip (rejected: not needed by the UI and day numbers are testable without it).

### D3 - Trip "today" and phase are computed in C#, not SQL

- **Decision**: SQL returns facts; `DashboardTimeRules` (pure, static, unit-tested) resolves the reference zone and computes today, phase, and day numbers.
  - **Zone**: candidates in order are the earliest **stay** leg's `start_time_zone_id`, the earliest **travel** leg's `end_time_zone_id`, the earliest tracked item's `start_time_zone_id` (SQL returns one candidate per step), then the profile `time_zone_id`, then `UTC`. Each non-blank candidate is trimmed and resolved with `TimezoneOptions.FindTimeZone`; a null result skips to the next step (FR-006). Earliest means smallest UTC start (`start_at` or `starts_at`), then `sort_order`, then id.
  - **Today**: `DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime)` with `nowUtc` from the injected `IClock` (FR-007), the same expression `AskTripDataEndpoint` already uses.
  - **Days**: `DateOnly.DayNumber` differences. `total = end - start + 1`; in progress `day = today - start + 1`; upcoming `daysUntil = start - today`; past when `end < today`. Calendar-day arithmetic on `DateOnly` cannot skip or repeat across a 23- or 25-hour day (FR-009).
- **Why**: "Resolvable zone" is already defined by `TimezoneOptions`; a SQL implementation would have to use PostgreSQL's own zone catalog, where an unknown id raises an error instead of being skipped, and its tzdata can differ from the app's. Putting the rule in C# gives one definition, a fixed clock, and table-driven unit tests for every fallback step and DST edge without a database. The only cost is that the first query returns the lightweight facts for every accessible trip (about 15 columns per trip) rather than a pre-filtered set; D4 shows this is bounded by trips the account holds and measured against SC-005.
- **Alternatives**: `AT TIME ZONE` in SQL (rejected as above); NodaTime (rejected: new dependency for arithmetic `DateOnly` already does; the repository does not use it); converting trip dates to instants (rejected: DST makes "days" depend on hours).
- **Platform note**: `TimezoneOptions` is built from the OS zone data (`GetSystemTimeZones`). Tests that name zones (`Asia/Tokyo`, `America/New_York`, `Pacific/Kiritimati`, `Etc/GMT+12`, `Pacific/Auckland`) first assert `TimezoneOptions.IsSupported(id)` so a runner without that zone fails with a clear message instead of a wrong result.

### D4 - Two commands, three result sets, fixed

- **Decision**: `DashboardReadRepository` issues exactly two commands, each one round trip:
  1. `Queries/Dashboard/GetDashboardFacts.sql` run with `QueryMultipleAsync` (the `TimelineRepository` precedent), three result sets: (a) one row per accessible trip, (b) the caller's pending draft count, (c) the caller's profile time zone.
  2. `Queries/Dashboard/GetDashboardNextUp.sql`, run only when a Now trip exists, returns at most `@Take` (3) next-up rows for that trip, re-checking the caller's access inside the SQL.
  The number of commands is 1 for an account with no trips and 2 otherwise, whatever the numbers of trips, items, and drafts (FR-034, SC-004).

  **Facts, result set (a)** (parameters `@UserId`, `@CallerEmail`, `@NowUtc`; explicit columns aliased to PascalCase like the neighbouring queries; snake_case in SQL):

  ```sql
  WITH access_rows AS (
      SELECT t.trip_id, t.owner_user_id, t.name, left(t.description, 500) AS description,
             t.start_date, t.end_date, t.updated_at_utc, 'owner'::text AS access_level, 0 AS access_rank
      FROM trips t
      WHERE t.owner_user_id = @UserId
      UNION ALL
      SELECT t.trip_id, t.owner_user_id, t.name, left(t.description, 500),
             t.start_date, t.end_date, t.updated_at_utc, s.access_level,
             CASE s.access_level WHEN 'collaborator' THEN 1 ELSE 2 END
      FROM trip_shares s
      JOIN trips t ON t.trip_id = s.trip_id
      WHERE s.member_user_id = @UserId
         OR (@CallerEmail IS NOT NULL AND s.member_email IS NOT NULL
             AND lower(s.member_email) = lower(@CallerEmail))
  ),
  accessible AS (            -- one row per trip, strongest access wins
      SELECT DISTINCT ON (trip_id) *
      FROM access_rows
      ORDER BY trip_id, access_rank
  )
  SELECT a.trip_id AS "TripId", a.name AS "Name", a.description AS "Description",
         a.start_date AS "StartDate", a.end_date AS "EndDate", a.updated_at_utc AS "UpdatedAtUtc",
         a.access_level AS "AccessLevel",
         c.item_count AS "ItemCount", c.planned_item_count AS "PlannedItemCount",
         c.unassigned_item_count AS "UnassignedItemCount",
         z.stay_zone AS "StayStartZoneId", z.travel_zone AS "TravelEndZoneId", z.item_zone AS "ItemStartZoneId",
         n.next_unfinished_utc AS "NextUnfinishedStartUtc"
  FROM accessible a
  CROSS JOIN LATERAL (SELECT ... counts ...) c
  CROSS JOIN LATERAL (SELECT ... three single-row zone lookups ...) z
  CROSS JOIN LATERAL (SELECT LEAST(min(item starts_at where unfinished), min(travel leg start_at where unfinished))) n
  ORDER BY a.trip_id;
  ```

  Every lateral joins legs and items on **both** `owner_user_id = a.owner_user_id` and `trip_id = a.trip_id`, so PostgreSQL uses the existing `(owner_user_id, trip_id, ..)` indexes; the Trips list's trip-only join has no such index. This is correct because items and legs always carry the trip owner's id (baseline). `item_count` is `count(trip_legs) + count(tracked_items)` (identical to the Trips list, so a card shows the same number on both pages); `planned_item_count` is tracked items plus legs with `leg_kind = 'travel'`; `unassigned_item_count` counts tracked items with `trip_leg_id IS NULL` (the state the trip page lists under "needs a leg", where an item whose leg id matches no leg cannot exist because the foreign key is `ON DELETE SET NULL`). An item or leg is unfinished when `COALESCE(end, start) >= @NowUtc`.

  **Result sets (b) and (c)**:

  ```sql
  SELECT COUNT(*)::int AS "PendingDraftCount"
  FROM parsed_item_drafts
  WHERE user_id = @UserId AND review_status = 'pending_review';   -- partial index

  SELECT time_zone_id AS "TimeZoneId" FROM users WHERE user_id = @UserId;
  ```

  **Next-up** (parameters `@UserId`, `@CallerEmail`, `@TripId`, `@NowUtc`, `@Take`): an `access` CTE resolves the trip's `owner_user_id` only when the caller owns the trip or holds a matching share (the `GetTripAccess.sql` predicate), then a `UNION ALL` of unfinished tracked items and unfinished **travel** legs joined to that owner, ordered by `start_utc, kind_rank (travel leg 0, item 1), sort_order, title, id`, `LIMIT @Take`. A trip id the caller cannot open returns no rows. Columns: id, kind, type key (`item_type` or `transportation_mode`), title, `start_local`, `start_time_zone_id`, `starts_at`/`start_at`, `ends_at`/`end_at`.
- **Why**: Two commands is the smallest fixed number that respects the dependency (which trip is "Now" depends on zone-aware phase, FR-010, so its next-up cannot be selected before the facts are in C#). A third query for the rail or attention is unnecessary because all of it derives from the same fact rows. One extra property worth the repetition: the next-up SQL does not trust the trip id it is handed (defence in depth against a service bug).
- **Safety**: all values are parameters; no string concatenation; `@Take` is a parameter, not interpolated. `@NowUtc` is passed as `DateTimeOffset` with offset zero (`clock.UtcNow.ToUniversalTime()`), which Npgsql requires for `timestamptz`.
- **Alternatives**: one giant statement with `jsonb_agg` (rejected: opaque, harder to test and to read); a next-up lateral for every trip (rejected: response and rows would grow with trips); computing phase in SQL so only six trips come back (rejected: D3); a temp table or CTE shared across statements (rejected: not needed at this size).

### D5 - No schema change; an index only if the plan proves it

- **Decision**: No table, column, migration, or index is added. The implementation records `EXPLAIN (ANALYZE, BUFFERS)` for both queries on the SC-005 data set (200 trips, 5,000 items, a few hundred shares) in the PR description (and the quickstart's measured-values table). A new index is added **only** if that plan shows a sequential scan whose cost exceeds the 500 ms budget; the candidate is a new additive script `030_trip_shares_member_email_idx.sql` creating `trip_shares (lower(member_email)) WHERE member_email IS NOT NULL` with `CREATE INDEX IF NOT EXISTS`. Expected plan without it: `trips_owner_trip_idx` for the owner arm, `trip_shares_member_idx` plus a filter scan of `trip_shares` for the share arm (the table is the smallest in the schema and the Trips list scans it the same way), index probes on the three leg and item indexes per trip, the partial draft index for the count.
- **Why**: FR-037. Every per-trip lookup is an index probe because of the owner-and-trip join in D4; the only unindexed predicate is the email OR, which the list already pays.
- **Alternatives**: pre-emptive email index (rejected by FR-037: not justified by a plan); materialized counts (rejected: write-path change).

### D6 - The Now trip and the tie-break rules

- **Decision** (`DashboardSelection.PickNow`): among **in-progress** trips order by (has an unfinished item first; then `NextUnfinishedStartUtc` ascending; then `StartDate` descending; then `EndDate` ascending; then trip id). If none is in progress, take the **upcoming** trip with the earliest `StartDate`, then trip id. Past trips are never chosen. "Trip id" ordering compares `TripId.ToString("D")` with `StringComparison.Ordinal`.
- **Why the id rule**: .NET's `Guid.CompareTo` orders by a mixed-endian field layout, PostgreSQL's `uuid` order is the byte order of the canonical text, and the owner asked for the same answer on every load; ordinal comparison of the canonical lowercase text matches PostgreSQL and is stable. A unit test pins two ids for which the .NET and ordinal orders disagree.
- **Overlap behaviour**: two trips in progress at once pick the one whose next unfinished item starts earliest; the other leads the rail (D9).

### D7 - "Next up" items

- **Decision**: the pool is the trip's tracked items (every type) and **travel** legs; stay legs never; an item is finished when `COALESCE(end, start) < now` and unfinished otherwise (equal means unfinished); ordered by UTC start, then travel leg before item, then `sort_order`, title, id; first three. Each carries kind, type key, title, local start, zone id, UTC start and end. The Web shows the local start in its own zone with the short zone name when the zone resolves and the plain local time when it does not (FR-015), never the device or profile zone.
- **Why**: FR-014, FR-015. UTC order makes the list immune to the skipped and repeated local hours of a DST change (US3 scenario 4).
- **Accepted quirk** (spec Assumptions): an item with no end that has started is finished at its start instant.

### D8 - Attention counts

- **Decision**: `DraftCount` is the pending drafts of the caller (the Inbox drafts page's own set). Unassigned items count only for trips where the caller is owner or collaborator **and** whose phase is not past (phase from D3, so the "ended" test uses each trip's own zone). `UnassignedTripCount` is the number of such trips with at least one unassigned item; the first affected trip is chosen in-progress first, then earliest start date, then trip id (the D6 id rule). Counts are exact integers; the "99+" cap is presentation.
- **Why**: FR-019, FR-020. A viewer must never be asked to fix what they cannot change; ended trips must not nag forever; notifications are on the sidebar badge already.
- **Known limit**: an item may be unassignable until a leg covers its date; the link lands on the trip page's unassigned area, which offers the leg action. No special case.

### D9 - The trips area

- **Decision**: `OtherTrips` is every accessible trip except the Now trip, sorted in groups: in progress by start date ascending, upcoming by soonest start, past by most recent end first, each with the D6 id tie-break, then truncated to the limit and projected to the existing `TripSummary` (access level and owner flag from the access row, item count as the Trips list defines it). `TotalTripCount` counts all accessible trips including the Now trip.
- **Why**: FR-023, FR-024, FR-032. "In progress by start date" is read as oldest start first, so a long-running trip precedes a newer one; it matters only for overlap.
- **Both counts exclude duplicates** because the `accessible` CTE returns one row per trip (D4).

### D10 - `limit` handling

- **Decision**: `limit` is read from the query string exactly like the other manual query parsers (`GetTripsEndpoint`): missing means 6; more than one value is a 400; a value that is not an optionally signed integer made of digits is a 400 `ApiError.ValidationFailed("limit must be a whole number.", "limit")`; a parsed value below 1 means the default, above 12 means 12; digits too long for `int` are treated as an overflow (positive means 12, negative means the default). The coercion lives in `QueryLimits` (`DefaultDashboardTripLimit = 6`, `MaxDashboardTripLimit = 12`, `CoerceDashboardTripLimit`) with the existing pattern, and a small `DashboardLimit.TryParse` wraps the query parsing. The endpoint binds no identity or trip identifier; forged `userId`, `ownerId`, or `tripId` query values are ignored.
- **Why**: FR-033, FR-005. Declaring `int? limit` would let ASP.NET answer a bad value with an empty 400 body and a log line instead of the repository's error envelope.
- **Note on "ProblemDetails"**: in this API the consistent problem body is `ApiError` (`code`, `message`, `details`), used by every validation failure; the dashboard uses it too rather than introducing a second shape (see D11).

### D11 - Failures, leakage, and audit

- **Decision**: the handler has no `try`/`catch` and never formats an exception; validation uses `BadRequest<ApiError>` with fixed text; unauthenticated requests are refused by the group's authorization (401, no body data). After a successful read it records `AuditOperations.TripRead` on resource `"trip-list"` with no resource id, exactly like the Trips list (FR-036), so no trip content or id reaches the audit table. In hosted environments Kestrel answers an unhandled exception with an empty 500; the developer exception page exists only in Development, as for every other endpoint. The Web never shows an exception message (D13).
- **Why**: FR-030, FR-036. An API-wide `AddProblemDetails`/exception handler would change every endpoint and is out of scope; the leak this feature controls is the one it can reach, which is the page.
- **Not extended**: the denied-access audit middleware only watches `/api/trips`. The dashboard has no trip id and no cross-user target, so a 401 here is the ordinary challenge; extending the path filter would be a one-line follow-up if the owner wants unauthenticated attempts recorded (open question 3).

### D12 - Web API client: a separate `IDashboardApiClient`

- **Decision**: `Features/Dashboard/IDashboardApiClient` and `DashboardApiClient` (`GET /api/dashboard/summary`, optional `?limit=`), registered with `AddHttpClient<IDashboardApiClient, DashboardApiClient>` and `AuthenticatedApiTokenHandler` like every other client. A non-success status throws through `EnsureSuccessStatusCode` so `CallApiAsync` can route a lost token to the challenge handler; a 200 with an empty body is an error, not an empty dashboard.
- **Why**: FR-003 wants one request and FR-031 wants the slice self-contained. Twelve test classes hand-implement `ITripApiClient`; a new member there would touch all of them for no behavioural reason, whereas the repository pattern is already one client per feature (`IInboxHistoryApiClient`, `INotificationApiClient`). A separate client also lets the visitor test hand the page a client that throws if it is ever called.
- **Alternatives**: a default interface member on `ITripApiClient` (rejected: hides a different slice behind the trip client); reusing `GetRecentAsync` (rejected: owner-only, no items, no counts).

### D13 - Loading model: one request, after the first interactive render

- **Decision**: `DashboardView` starts the single call from `OnAfterRenderAsync(firstRender: true)`, not `OnInitializedAsync`. States are `Loading`, `Loaded`, `Failed`. The prerendered HTML and the first interactive render both show the skeleton; data replaces it once. Retry repeats the call and is disabled while in flight. A `CancellationTokenSource` is cancelled on dispose so leaving Home abandons the request (`CallApiAsync` already swallows `OperationCanceledException`). The error branch shows a fixed message and never the exception text (a deliberate change from `RecentTripsList`, which printed `ex.Message`); a challenge keeps the skeleton while the browser leaves for sign-in.
- **Why**: `Home` is `@rendermode InteractiveServer` and the app sets no `prerender: false`, so `OnInitializedAsync` runs twice per page load (prerender, then circuit start) and would send two dashboard requests, failing FR-003 and SC-004. `OnAfterRender` never runs during prerender, so there is exactly one request, and the prerendered placeholder gives the stable first paint FR-029 wants without needing a signed-in token in the prerender context. Quickstart step 3 verifies the count from the API request log.
- **Focus after a successful retry**: set a flag, and in the next `OnAfterRenderAsync` call `tripFocus.focusById("dash-now-heading")` (an existing global helper); the first section's `h2` has `tabindex="-1"` in every state (Now card, first-trip prompt, no-upcoming prompt).
- **Alternatives**: `PersistentComponentState` to hand the prerender result to the circuit (rejected: serializes private data into the page and needs a token during prerender); `prerender: false` on Home (rejected: blank first paint and a bespoke render mode for one page).

### D14 - Component decomposition

- **Decision** (all under `Components/Dashboard/`, plus the page): `Home.razor` (thin: heading, `AuthorizeView` with `DashboardView` or `VisitorHero` and the value cards), `DashboardView` (state machine, owns the call and the focus), `DashboardSkeleton`, `DashboardError`, `NextTripCard` (the Now card: status, progress, `NextUpList`, actions), `NowEmptyCard` (first-trip prompt and no-upcoming prompt), `NeedsAttentionStrip` (rows, collapse), `TripsRail` (header, All trips, region, list of `TripCard`), `VisitorHero`. Pure helpers in `Features/Dashboard/DashboardFormatting` (status text, plural and cap rules, `FormatWhen`, link builders) so wording is unit-tested without rendering. `TripCard` gains one optional `HeadingId` parameter (sets the heading `id` and the link's `aria-labelledby`) and no other change; the Trips list does not pass it.
- **Why**: each piece has one job and one test file; the data and the one request sit in one place; `ApiComponentBase` and `AuthorizeView` placement keeps visitors from resolving the client.
- **Bypassed**: `StateMessage` carries `aria-live="polite"` on every instance and cannot express an assertive alert; the dashboard needs a live region only for loading and error (FR-043), so it renders its own two small blocks. `NoTripsEmptyState` (Trips page) is not reused: it pulls in the rotating-facts list and a different tone.

### D15 - The Needs attention region collapses by a one-time width probe

- **Decision**: the strip's default state depends on width, below 768px collapsed with two rows, from 768px expanded. A tiny ES module `wwwroot/js/dashboard.js` exports `isWideViewport()` (`window.matchMedia("(min-width: 768px)").matches`); `DashboardView` calls it once after the data arrives (module-based interop, disposed with the component) and passes the default to `NeedsAttentionStrip`. The toggle is a real `<button>` with `aria-expanded`, `aria-controls`, the summary as its label, and the hidden rows use the `hidden` attribute (not only CSS). The control exists only when there are two rows (one row is always visible, FR-022).
- **Why**: a native `<details>` cannot be opened by CSS at a breakpoint (and `::details-content` is not baseline), and a CSS-only checkbox hack is not an accessible disclosure. The probe runs when data arrives, before the strip is shown, so nothing flashes; the user's toggle then holds. Resizing across 768px after load does not reset it (a deliberate non-goal: no resize listener).
- **Interpretation**: FR-022 says that from 768px the region is collapsible; with a single row there is nothing worth collapsing, so the control appears only for two rows at any width. Recorded here, not an open question.
- **Alternatives**: always expanded (rejected by FR-022); `<details>` with script to set `open` (rejected: same probe, less control).

### D16 - The trips area is a rail below 768px and a grid from 768px

- **Decision**: a labelled, focusable scrolling region (`role="region"`, `aria-label`, `tabindex="0"`) containing a real `<ul>` of `<li>` cards. Below 768px the list is a flex row: `overflow-x: auto`, `scroll-snap-type: x mandatory`, items `flex: 0 0 80%` with `scroll-snap-align: start`, `scroll-padding-inline`, `overscroll-behavior-x: contain`, thin visible scrollbar (`scrollbar-width: thin`, token colors), and the peek of the next card as the cue. From 768px the list is a CSS grid of two columns, three from 992px (the Trips list's own breakpoint). The "All trips" link sits in the section header outside the region. Cards are the existing `TripCard` links; focusing one scrolls it into view natively and snap alignment keeps it whole.
- **Why**: FR-025 to FR-027. The region stays a tab stop at all widths because only CSS knows it is scrolling; the extra stop on the grid is harmless and the focus ring is visible.
- **Residual**: iOS shows overlay scrollbars only while scrolling, so there the peeking card is the sole persistent cue; quickstart section 7 has a real-phone check.

### D17 - Styles live in one new global sheet, tokens only

- **Decision**: `wwwroot/css/dashboard.css`, linked in `App.razor` after `trip-surfaces.css` and before `app.css`, holds all dashboard rules under a `dash-` prefix; no scoped CSS file. It uses Bootstrap utilities and components where they fit (`btn`, `btn-primary`, `visually-hidden`, `row`) and `var(--tp-*)` everywhere else. The contour is `background-color: var(--tp-surface-raised)` plus `background-image: repeating-radial-gradient(circle at 100% 0, transparent 0 var(--tp-space-4), color-mix(in srgb, var(--tp-primary) 12%, var(--tp-surface-raised)) var(--tp-space-4) calc(var(--tp-space-4) + var(--tp-border-width)))`, applied to `.dash-now` and `.dash-hero`, behind the content, decorative only.
- **Why**: Principle VIII says scoped CSS holds layout only and color belongs to the global token-driven sheets (as `trip-surfaces.css` did for 038); `NoRawColorLiteralsTests` and the other static tests already scan `wwwroot/css/*.css`. A single file is one place to test the accent rule, the offset rule, the breakpoints, and the forced-colors and reduced-motion blocks.
- **Contrast evidence** (WCAG 2.2 relative luminance, `color-mix(in srgb)` computed per channel; the contour line is the worst background text can meet):

  | Pair | Day | Night | Min |
  |---|---|---|---|
  | text on contour line (primary 12% over raised) | 12.56 | 10.86 | 4.5 |
  | muted on contour line | 6.14 | 5.97 | 4.5 |
  | link on contour line | 6.81 | 7.90 | 4.5 |
  | progress track outline (`--tp-border-strong`) on raised | 3.98 | 3.24 | 3.0 |
  | accent (progress fill) on raised, decorative | 2.22 | 8.78 | not required |

  `DashboardStylesTests` recomputes the first three from `tokens.css` and fails below the minimum; the fourth is already in `PaletteContrastTests` (`border-strong` on `surface-raised`).
- **Progress and the accent**: the track is a 1px `--tp-border-strong` outline on the sunken `--tp-surface` (3:1 against the card, both themes); the fill is `--tp-accent`, the **only** marigold in the dashboard styles. The fill is decorative because the status text carries the information (FR-039); in Day the fill alone is 2.22:1 against white, which is why the track outline, not the fill, is the 3:1 element. A static test asserts `--tp-accent` appears only inside the `.dash-progress-fill` rule.
- **Alternatives**: scoped `*.razor.css` with token colors (the 047 precedent; rejected: Principle VIII wording and no gain); adding rules to `app.css` (rejected: it is already 1,000+ lines and mixes eras).

### D18 - Coexistence with the 047 bottom bar and the sidebar

- **Decision**: no new rule. `.app-content` already ends with `calc(1.25rem + var(--tp-bottom-nav-offset))`, `html` already scroll-pads by the bar height, and the dashboard adds no fixed or sticky element, no bottom margin that cancels the padding, and no change to `NavMenu` or `QuickNav`. The rail's `overscroll-behavior-x: contain` stops sideways gestures from chaining to the page. A static test pins the `.app-content` rule, that `dashboard.css` contains no `position: fixed`/`sticky` and no `bottom:`, and an E2E case measures the last element against the bar at 360px (signed in).
- **Why**: FR-040. Inheriting the shell's space is the contract the 047 offset variable exists for.

### D19 - What is removed, and what stays

- **Decision**:
  - **Deleted**: `RecentTripsList.razor` and its `HomeRecentTripLimit`; the planning-tip cards; the transport cues; the hero photo `wwwroot/img/brand/home-hero.jpg` and `ATTRIBUTION.md` (the file describes only that image); `.hero-welcome`, `.hero-media` (no component uses it), `.transport-cue*`, `.planning-tip*` rules in `app.css` (the hero rules appear twice, the second inside a media query), the `.hero-welcome` rules in `bootstrap-bridge.css` and `components.css`; and the tokens only the hero used (`--tp-hero-bg`, `--tp-hero-scrim-*` x5, `--tp-on-image`, `-muted`, `-border`, `-chip-bg`, `-chip-border`, `--tp-shadow-hero`) after a repository-wide search shows no other reference. The palette contract's derived-token row for `--tp-hero-*` gets a one-line "removed in 048" note; `PaletteDocumentSyncTests` only reads `light-dark()` role rows, so it is unaffected.
  - **Kept**: `GET /api/trips/recent`, `ITripApiClient.GetRecentAsync`, `TripApiClient.GetRecentAsync` and their tests (FR-037); `TripCard` (one optional parameter added); `NoTripsEmptyState` (Trips page); the three value cards' markup and copy.
- **Why**: the image is 626 KB loaded for every visitor's first paint, carries a share-alike attribution obligation, and conflicts with the contour treatment (FR-028); dead tokens and CSS would otherwise stay in the sheets forever. Deleting is one revert away. If the owner prefers keeping the file for marketing use, only the file and `ATTRIBUTION.md` stay (open question 4); nothing else depends on it.
- **Copy guard**: the public markup must still avoid the outdated brand terms in `BrandCopyContractTests` (Journey, Explore, expedition, trailhead, Base camp, adventure, Scout), so the new headings use "Happening now", "Coming up", "Needs attention", "Your trips".

### D20 - Visitor hero

- **Decision**: `VisitorHero` renders one `<section aria-labelledby>` with the page's only `h1` (the existing headline, "Plan your next great trip before you pack."), one supporting sentence (the existing lead), a primary "Sign in" link (`MicrosoftIdentity/Account/SignIn`) and a secondary "See how it works" link (`/about`), on the contour surface in the display font; no photograph, eyebrow, or transport cues. Visitors get no `EntryPageHeading` (so no second `h1`); signed-in travelers keep it with "Home". The value cards follow unchanged.
- **Why**: FR-028 makes the headline the level-one heading; keeping the words keeps `PublicNavigationTests` (`LandingHeading`) valid. "Sign in" replaces "Sign in to begin" because the spec names the primary action "Sign in".

### D21 - Test strategy (summary; the full plan is in `plan.md`)

- **Pure rules first**: `DashboardTimeRules`, `DashboardSelection`, `DashboardLimit`, and `DashboardFormatting` are static and need no database or renderer; every zone fallback step, DST case, and tie-break is a table-driven test.
- **SQL semantics on real PostgreSQL**: access, de-duplication, counts, zone candidates, unfinished boundaries, draft and profile reads, next-up order and the access guard, in `TripPlanner.Database.Tests`; the end-to-end isolation matrix, validation, audit, bounded size, and the SC-005 timing in `TripPlanner.Api.Tests` over `PostgresApiFactory`. Round trips are counted with a connection wrapper that counts `DbCommand` executions (a `DbConnection` subclass in the Database test infrastructure), not by logging.
- **bUnit** for every state with a stub `IDashboardApiClient`; **static CSS tests** in the `Theme` namespace so `ui-quality.yml` runs them; **E2E** with visitor cases that always run and signed-in cases behind `SignedInAppUnderTest*`.

### D22 - Documentation and workflow

- **Decision**: `docs/design/design-system.md` gains a "Dashboard (Home)" section (FR-049: the Now card and status table, the zone rule, the strip, the rail and grid, the contour, the accent rule, the offset). `.github/workflows/ui-quality.yml` path filter adds `specs/048-dashboard-now/contracts/**`. The SPECKIT block in `.github/copilot-instructions.md` was moved to this plan in the planning step.

### D23 - Considered and not done

- A timer or push refresh (out of scope; the page is current as of load and reload or return to Home refreshes).
- Server-side caching of the summary (per-user, per-minute data; a stale count would contradict the page).
- NodaTime, a trip time-zone column, or any persisted derived value.
- A `Cache-Control: no-store` header: the only caller is the Web server's `HttpClient`; no browser or shared cache sits on that path, and no other authenticated endpoint sets one.
- Shimmer or pulse animation on the skeleton (static blocks; avoids a reduced-motion branch for no information).
- Changing `TripCard` content, the Trips page, the sidebar, or the bottom bar.

## Open questions

These need the owner; each has a default that lets implementation proceed.

1. **Signed-in browser state and a phone.** The signed-in E2E cases and the quickstart's real-device checks need a storage-state file (`TRIPPLANNER_E2E_STORAGESTATE`) for an account that owns at least one trip with legs and items, and a real phone. Default: implement and run everything else; record the signed-in and device checks as not run.
2. **SC-005 on CI.** The 500 ms p95 target is asserted against the Testcontainers database. Default: assert at 500 ms and record the measured value; if the shared CI runner proves noisy, raise the CI bound while keeping 500 ms as the documented local budget.
3. **Audit of unauthenticated dashboard calls.** Default: not recorded (no trip id, ordinary challenge). Say so if the denied-access audit filter should include `/api/dashboard`.
4. **Disposition of `home-hero.jpg`.** Default: delete it with `ATTRIBUTION.md` (D19). Say so if the photograph is wanted elsewhere (for example a future marketing page); then only the two files stay and nothing else changes.
