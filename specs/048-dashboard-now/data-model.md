# Data Model: Signed-in Dashboard ("Home") Rework

**Feature**: `048-dashboard-now` | Behavioral model only. **No table, column, index, or migration is added** (spec FR-037; [`research.md`](research.md) D5). Nothing is persisted or written except the existing read audit event. The wire shapes are in [`contracts/dashboard-summary-api.md`](contracts/dashboard-summary-api.md); the markup in [`contracts/dashboard-ui.md`](contracts/dashboard-ui.md).

## 1. Layers and where each type lives

| Layer | Project | Types | Rule |
|---|---|---|---|
| Wire contract | `TripPlanner.Contracts` / `Dashboard/DashboardContracts.cs` | `DashboardSummaryResponse`, `DashboardNowTrip`, `DashboardNextUpItem`, `DashboardAttention`, `DashboardTripPhase`, `DashboardNextUpKind`; existing `TripSummary`, `TripAccessLevel` | No database entity, no user id, no owner id |
| Read facts | `TripPlanner.Database` / `Dashboard/DashboardReadModels.cs` | `DashboardFacts`, `DashboardTripFact`, `DashboardNextUpRow` | Plain records produced by the two queries; consumed only by the service |
| Pure rules | `TripPlanner.Api` / `Features/Dashboard` | `DashboardTimeRules`, `DashboardSelection`, `DashboardLimit` | Static, no I/O, no clock of their own (the service passes `nowUtc`) |
| Orchestration | `TripPlanner.Api` / `Features/Dashboard` | `IDashboardSummaryService`, `DashboardSummaryService` | Calls the repository, applies the rules, builds the response |
| Query limits | `TripPlanner.Contracts` / `Common/QueryLimits.cs` | `DefaultDashboardTripLimit = 6`, `MaxDashboardTripLimit = 12`, `CoerceDashboardTripLimit` | Same pattern as the existing recent and page limits |
| Web view | `TripPlanner.Web` / `Features/Dashboard`, `Components/Dashboard` | `IDashboardApiClient`, `DashboardFormatting`, the components | Presentation only |

## 2. Wire contract (entities)

### DashboardSummaryResponse

| Field | Type | Meaning |
|---|---|---|
| `generatedAtUtc` | instant | The injected clock's UTC now at generation; also the `@NowUtc` of both queries |
| `nowTrip` | `DashboardNowTrip?` | The one trip for the Now card; null when no trip is in progress or upcoming |
| `attention` | `DashboardAttention` | Always present; zeros when nothing needs the traveler |
| `otherTrips` | `TripSummary[]` | Up to `limit` accessible trips other than the Now trip, in the D9 order |
| `totalTripCount` | int | All accessible trips, including the Now trip |

### DashboardNowTrip

| Field | Type | Meaning |
|---|---|---|
| `tripId`, `name`, `startDate`, `endDate` | | From the trip row; dates are date-only |
| `referenceTimeZoneId` | string | The zone chosen by the reference-zone rule (section 4), `UTC` at worst |
| `phase` | `inProgress` or `upcoming` | Never past |
| `dayNumber` | int? | In progress only: 1-based day of the trip in its own zone |
| `totalDays` | int | `endDate - startDate + 1` |
| `daysUntilStart` | int? | Upcoming only: whole calendar days, at least 1 |
| `accessLevel`, `isOwner` | | The caller's access (`TripAccessLevel` numeric, as in `TripSummary`) |
| `canAddItems` | bool | `accessLevel` is owner or collaborator |
| `plannedItemCount` | int | Tracked items plus **travel** legs; stay legs excluded. Drives only the empty-state wording; not displayed |
| `nextUp` | `DashboardNextUpItem[]` | At most 3, chronological by UTC start |

Invariants: exactly one of `dayNumber` and `daysUntilStart` is non-null, matching `phase`; `1 <= dayNumber <= totalDays`; `daysUntilStart >= 1`; `nextUp.Length <= 3`; `nextUp` is non-empty only when `plannedItemCount > 0`.

### DashboardNextUpItem

| Field | Type | Meaning |
|---|---|---|
| `itemId` | guid | The tracked item id or the travel leg id |
| `kind` | `trackedItem` or `travelLeg` | Never a stay leg |
| `typeKey` | string | Tracked item: `event`, `reservation`, `activity`, `reminder`. Travel leg: `flight`, `train`, `bus`, `boat`, `car` |
| `title` | string | As stored; plain text |
| `startLocal` | local date-time (no zone) | The stored local wall-clock start in the item's own zone |
| `startTimeZoneId` | string | The stored zone id (may be unresolvable; the Web then shows the local time without a zone name) |
| `startsAtUtc`, `endsAtUtc?` | instants | Stored UTC start and end (a travel leg's end may be null in legacy rows) |

### DashboardAttention

| Field | Type | Meaning |
|---|---|---|
| `draftCount` | int | The caller's pending inbox drafts |
| `unassignedItemCount` | int | Items with no leg on trips the caller can edit that have not ended |
| `unassignedTripCount` | int | Number of those trips |
| `firstUnassignedTripId`, `firstUnassignedTripName` | guid?, string? | The first affected trip (in-progress first, then earliest start date, then id); both null when `unassignedItemCount` is 0 |

`TripSummary` (existing, unchanged): `tripId, name, startDate, endDate, updatedAtUtc, itemCount, accessLevel, isOwner, description`. `itemCount` keeps the Trips list definition (all legs plus tracked items).

## 3. Read facts (Database project)

```text
DashboardFacts        { Trips: DashboardTripFact[], PendingDraftCount: int, ProfileTimeZoneId: string? }

DashboardTripFact     { TripId, Name, Description?, StartDate, EndDate, UpdatedAtUtc,
                        AccessLevel ("owner"|"collaborator"|"viewer"), ItemCount, PlannedItemCount,
                        UnassignedItemCount,
                        StayStartZoneId?, TravelEndZoneId?, ItemStartZoneId?,
                        NextUnfinishedStartUtc? }

DashboardNextUpRow    { ItemId, Kind ("item"|"leg"), TypeKey, Title, StartLocal, StartTimeZoneId,
                        StartsAtUtc, EndsAtUtc? }
```

One `DashboardTripFact` per accessible trip (de-duplicated, strongest access wins: owner, then collaborator, then viewer). `ProfileTimeZoneId` is null when the caller has no profile row. These records never leave the Api project.

## 4. Rules (the behavior to implement and test)

### 4.1 Reference time zone (FR-006)

For each trip, take the first candidate in this order whose value is non-blank and resolves through `TimezoneOptions.FindTimeZone(value.Trim())`:

1. `StayStartZoneId` (earliest stay leg's start zone)
2. `TravelEndZoneId` (earliest travel leg's arrival zone)
3. `ItemStartZoneId` (earliest tracked item's start zone)
4. `ProfileTimeZoneId`
5. `UTC`

"Earliest" is the smallest UTC start, then `sort_order`, then id. An unresolvable value is skipped, never an error. The result never depends on the device or request.

### 4.2 Today, phase, and days (FR-007 to FR-009, FR-012)

```text
today     = DateOnly.FromDateTime( TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime )
totalDays = end.DayNumber - start.DayNumber + 1

phase:  past        when end   <  today
        upcoming    when start >  today        daysUntilStart = start.DayNumber - today.DayNumber
        inProgress  otherwise                  dayNumber      = today.DayNumber - start.DayNumber + 1
```

Status text (Web, `DashboardFormatting.StatusText`):

| Phase and numbers | Text |
|---|---|
| upcoming, `daysUntilStart >= 2` | `N days to go` |
| upcoming, `daysUntilStart == 1` | `Starts tomorrow` |
| in progress, `dayNumber < totalDays` | `Day D of T` |
| in progress, `dayNumber == totalDays` | `Day T of T · Ends today` |

(`daysUntilStart == 0` cannot occur: a trip starting today is in progress.) The progress bar exists only in progress; `aria-valuemin 0`, `aria-valuemax totalDays`, `aria-valuenow dayNumber`, `aria-valuetext` equal to the status text; fill width `dayNumber / totalDays`.

### 4.3 Worked cases (the unit-test table; clock values are UTC)

DST dates: America/New_York springs forward 2027-03-14 at 07:00Z (02:00 EST to 03:00 EDT, that day has 23 hours) and falls back 2027-11-07 at 06:00Z (02:00 EDT to 01:00 EST, 25 hours).

| # | Trip (zone, dates) | Now (UTC) | Local now | Result |
|---|---|---|---|---|
| 1 | Asia/Tokyo, 03-15 to 03-22 (T=8) | 2027-03-14 23:00Z | 03-15 08:00 JST | in progress, `Day 1 of 8` |
| 2 | America/New_York, 03-14 to 03-18 (T=5) | 2027-03-14 23:00Z | 03-14 19:00 EDT | in progress, `Day 1 of 5` (same instant as #1, the other trip disagrees) |
| 3a | America/New_York, 03-15 to 03-18 | 2027-03-15 03:59:59Z | 03-14 23:59:59 EDT | upcoming, `Starts tomorrow` |
| 3b | same | 2027-03-15 04:00:00Z | 03-15 00:00:00 EDT | in progress, `Day 1 of 4` |
| 4a | America/New_York, 03-12 to 03-16 (T=5) | 2027-03-13 12:00Z | 03-13 07:00 EST | `Day 2 of 5` |
| 4b | same | 2027-03-14 04:59:59Z | 03-13 23:59:59 EST | `Day 2 of 5` |
| 4c | same | 2027-03-14 05:00:00Z | 03-14 00:00 EST | `Day 3 of 5` (the 23-hour day begins) |
| 4d | same | 2027-03-15 03:59:59Z | 03-14 23:59:59 EDT | `Day 3 of 5` (the 23-hour day ends) |
| 4e | same | 2027-03-15 04:00:00Z | 03-15 00:00 EDT | `Day 4 of 5` |
| 5a | America/New_York, 11-05 to 11-09 (T=5) | 2027-11-07 04:00:00Z | 11-07 00:00 EDT | `Day 3 of 5` (the 25-hour day begins) |
| 5b | same | 2027-11-08 04:59:59Z | 11-07 23:59:59 EST | `Day 3 of 5` (the 25-hour day ends) |
| 5c | same | 2027-11-08 05:00:00Z | 11-08 00:00 EST | `Day 4 of 5` |
| 6 | Any zone, 06-10 to 06-10 (T=1) | during 06-10 local | | `Day 1 of 1 · Ends today`, progress full |
| 7a | Pacific/Kiritimati (UTC+14), 06-11 to 06-12 | 2027-06-10 10:00Z | 06-11 00:00 | in progress, `Day 1 of 2` |
| 7b | Etc/GMT+12 (UTC-12), 06-09 to 06-09 | 2027-06-10 11:59Z | 06-09 23:59 | in progress, `Day 1 of 1 · Ends today` |
| 8 | Zone fallback: stay Chicago, profile Pacific/Auckland | any | | zone is Chicago |
| 9 | upcoming | `daysUntilStart` 12, 2, 1, 412 | | `12 days to go`, `2 days to go`, `Starts tomorrow`, `412 days to go` |

Zone-fallback cases (each a separate test): stay zone wins over travel, item, profile; unresolvable stay (`Mars/Olympus`) falls to the travel end zone; no stay and a resolvable travel end zone; unresolvable travel falls to the item zone; no legs, resolvable item zone; unresolvable or missing item falls to the profile zone; blank or unresolvable profile zone falls to `UTC`; whitespace around a zone id is trimmed; every candidate missing yields `UTC` and no exception.

### 4.4 Now trip selection (FR-010, research D6)

```text
inProgress = trips with phase inProgress
if inProgress is not empty:
    pick by, in order:  has an unfinished item first;
                        NextUnfinishedStartUtc ascending;
                        StartDate descending;
                        EndDate ascending;
                        TripId (ordinal text order) ascending
else:
    pick the upcoming trip by StartDate ascending, then TripId
else none
```

### 4.5 Next-up (FR-014, research D7)

Pool: tracked items (any type) and **travel** legs of the Now trip. Unfinished: `COALESCE(end, start) >= nowUtc`. Order: UTC start, then travel leg before item, then `sort_order`, title, id. Take 3. Empty-state wording (Web): `plannedItemCount == 0` gives "Nothing planned yet"; `plannedItemCount > 0` and an empty `nextUp` gives "Nothing else planned".

### 4.6 Attention (FR-019, research D8)

```text
draftCount           = pending drafts of the caller
eligible trips       = accessLevel in {owner, collaborator} and phase != past and UnassignedItemCount > 0
unassignedItemCount  = sum of UnassignedItemCount over eligible trips
unassignedTripCount  = count of eligible trips
first affected trip  = eligible trips ordered by: inProgress first, StartDate ascending, TripId ordinal
```

Web wording: `1 draft to review` / `N drafts to review`; `1 item needs a leg` / `N items need a leg`, plus ` in M trips` when `unassignedTripCount > 1`; any displayed count of 100 or more shows `99+`. Rows with a zero count are not shown. Both zero and `totalTripCount > 0` shows "All caught up"; both zero and no trips shows nothing.

### 4.7 The trips area (FR-023, research D9)

All accessible trips except the Now trip, grouped: in progress (StartDate ascending), upcoming (StartDate ascending), past (EndDate descending), each with the TripId tie-break; take `limit` (default 6, maximum 12, coercion in research D10); project to `TripSummary`.

## 5. Web view states

```text
DashboardView state:   Loading --(response)--> Loaded
                       Loading --(failure)--> Failed --(Retry)--> Failed(retrying) --(response)--> Loaded (+ focus heading)
                                                                                    --(failure)--> Failed
                       Loading --(challenge)--> Loading (browser leaves for sign-in)
```

| Loaded content | When |
|---|---|
| Now card, in progress | `nowTrip.phase == inProgress` |
| Now card, upcoming | `nowTrip.phase == upcoming` |
| First-trip prompt | `nowTrip` null and `totalTripCount == 0` |
| No-trip-coming-up prompt | `nowTrip` null and `totalTripCount > 0` |
| Needs attention rows, collapsed or expanded | `draftCount > 0` or `unassignedItemCount > 0` |
| All caught up | both zero and `totalTripCount > 0` |
| Your trips | `otherTrips.Count > 0` |

Per-load view state only: `_attentionExpanded` (initial value from the width probe, then the user's toggle), `_retrying`, `_focusHeadingPending`. Nothing is stored in the browser or the circuit beyond the component.

## 6. Bounds

| Part | Maximum, whatever the account holds |
|---|---|
| Now trips | 1 |
| Next-up items | 3 |
| Other trips | `limit`, at most 12 (default 6) |
| Attention | one record of four integers and one trip id and name |
| Database commands | 1 with no trips, otherwise 2 |
| Description text per trip | 500 characters (the existing `left(description, 500)`) |

## 7. Not modeled

No new persisted data, no cache, no per-user dashboard settings, no history of views, no notification counts, and no trip time-zone field. A trip's reference zone is derived on every request and is never stored.
