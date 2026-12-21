# Quickstart: Signed-in Dashboard ("Home") Rework

Validation guide for the finished feature. Start the app with the Aspire AppHost (`dotnet run --project src/TripPlanner.AppHost` or the `watch (Aspire hot reload)` task) or the Web project. Contracts: [`dashboard-summary-api.md`](contracts/dashboard-summary-api.md) and [`dashboard-ui.md`](contracts/dashboard-ui.md); rules and worked cases: [`data-model.md`](data-model.md).

## 0. Prerequisites

- .NET SDK from `global.json`; Docker (or another Testcontainers-compatible runtime) for the Api and Database tests, which start `pgvector/pgvector:pg16`; no Node, npm, or new tool.
- For the opt-in browser tests: `pwsh tests/TripPlanner.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium` once, and the app running.
- For signed-in browser cases: an isolated authenticated Playwright storage-state file kept outside version control and a trip that account owns with at least one stay leg and one item (the repository convention, see `E2EEnvironment`). Without them the signed-in cases skip and the visitor cases still run.
- For manual checks: Chromium DevTools device emulation (or Edge), a signed-in session on an account you can edit, and for section 8 a real phone.

## 1. Automated checks

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Api.Tests --filter "FullyQualifiedName~Dashboard"
dotnet test tests/TripPlanner.Database.Tests --filter "FullyQualifiedName~Dashboard"
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Dashboard|FullyQualifiedName~Home|FullyQualifiedName~Theme"
dotnet test TripPlanner.slnx
```

Expected: all green. The Dashboard runs cover the pure rules (zone fallback, today and day numbers across DST and midnight, Now selection, rail order, attention aggregation, limit parsing), the SQL on real PostgreSQL (access, de-duplication, counts, next-up, round trips), the endpoint (401, 400, isolation matrix, bounds, audit), the bUnit states, and the static style checks (the Theme run is also what `ui-quality.yml` executes). The full run proves the other 047 and earlier tests did not change: only the tests listed in `plan.md` (section "Existing tests that change") were edited, each to assert the new Home.

Browser checks (opt-in; skipped without the base URL, signed-in cases skipped without the storage state):

```powershell
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
$env:TRIPPLANNER_E2E_STORAGESTATE = "C:\absolute\private-test-state\owner.json"   # signed-in cases
$env:TRIPPLANNER_E2E_TRIP_ID = "<guid of a trip that account owns>"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~DashboardTests|FullyQualifiedName~SidebarChromeRegressionTests|FullyQualifiedName~PublicNavigationTests|FullyQualifiedName~AccessibilityScanTests|FullyQualifiedName~ConditionEmulationTests|FullyQualifiedName~BottomNavigationTests"
```

Expected: the visitor hero cases pass at 360px and 1280px in both themes; the axe scans of Home (visitor, and signed in when available) pass with no new exclusion; the 047 bottom-bar cases pass unchanged. Record what ran and what skipped in the table in section 9.

## 2. The data a manual run needs

Create, through the app, an account state that exercises the cards (dates are relative to the day you run it; the server clock decides):

| Trip | Dates | Contents |
|---|---|---|
| In progress | started 2 days ago, ends in 5 days | A stay leg in a non-local zone (for example Asia/Tokyo), a flight leg tomorrow, four items over the next days, one item with no leg |
| Upcoming | starts in 12 days | One stay leg, no items |
| Ended | ended last month | One stay leg and one item |
| Shared to you as viewer | any current dates | Owned by a second account, shared to the first |
| Shared to you as collaborator | upcoming | Owned by a second account |

Forward or create two pending inbox drafts. For the empty states, use fresh accounts (no trips; only an ended trip; an upcoming trip with no items; an in-progress trip whose items are all in the past).

## 3. One request, and what it contained

1. Open the API's request log (Aspire dashboard, structured logs) and reload Home at 1280px signed in. Exactly **one** `GET /api/dashboard/summary` appears for the load; no `/api/trips/recent`, `/api/trips`, or draft request is made for Home. (Home prerenders, but the call is made only after the interactive render, research D13: two requests here is a defect.)
2. The response's size does not depend on account size: with the account from section 2 and with a bulk-seeded one (the SC-005 data set in the Api timing test), `nowTrip` is one object, `nextUp` has at most 3, `otherTrips` has at most 6.
3. Sign out: Home shows the hero; no dashboard request is logged.

## 4. States (signed in)

At 360px (a phone emulation) and 1280px, in Day and Night, confirm each state's content and that nothing is blank, clipped, or showing an error:

1. **In progress**: "Happening now", the trip name as a link, "Day D of N" (and "Day N of N · Ends today" on the last day), a progress bar, the next three unfinished items in time order with the zone name, "Open trip". No "Add" link for the viewer trip; an owner or collaborator trip shows "Add an item" only when nothing is left.
2. **Upcoming**: "Coming up", "N days to go" or "Starts tomorrow", no progress bar, the first items.
3. **Overlap**: make two trips in progress; the one whose next unfinished item is sooner is the card, the other leads "Your trips".
4. **Empty variants**: no trips ("Plan a trip" is the one primary action, no rail); only ended trips ("Nothing coming up", the ended trips in the rail); upcoming trip with no items ("Nothing planned yet" and the add link); in progress with all items past ("Nothing else planned").
5. **Needs attention**: two drafts and unassigned items give two rows with the right counts; resolve them one at a time and the rows disappear, then "All caught up" shows; with no trips and no drafts nothing shows; notifications never appear. Make 100 unassigned items (or temporarily seed) and confirm "99+".
6. **Collapse**: at 360px with two rows the region is one line with a button; Enter and Space open it and the button reports expanded; at 768px and wider it starts expanded and the button collapses it; with one row there is no button.
7. **Your trips**: with nine accessible trips (one is the card) six show in order in progress, upcoming, past; the card trip is not among them; "All trips" opens the Trips page and is outside the scrolling row; with only one trip the section and the link are absent.
8. **Loading and failure**: throttle to Slow 4G and reload (placeholder shaped like the page; no layout jump when data arrives). Stop the API (or block `/api/dashboard/summary` in the Web's outbound calls): the message "We couldn't load your dashboard" and Retry appear; the message and page contain no exception, SQL, host, or path text (view source and the network panel); Retry is disabled while in flight; restore the API, press Retry, the dashboard appears and focus is on the first section heading.
9. **Expired session**: delete the token cache (restart the Web process, keep the cookie) and reload: the existing sign-in redirect happens with no error text.

## 5. Time and zones

The automated tests cover the DST and midnight cases with a fixed clock; manually confirm the real data path once:

1. With the in-progress trip from section 2 (stay in Asia/Tokyo), compare the card's day number with the date in Tokyo (not at your device's date) near a date boundary.
2. Change your profile time zone and reload: the card does not change (the trip's stay zone wins).
3. Remove the trip's legs and items: the card's day number now follows your profile zone, then UTC if the profile zone is cleared.
4. Look at a next-up item whose zone differs from yours: its time and zone name are the item's own, never converted.

## 6. Isolation

1. With the second account, confirm the first account's trips, items, draft counts, and names never appear on its Home; with the viewer share removed the shared trip disappears on reload.
2. In DevTools, edit nothing the page sends: the page has no identity parameter. Replay the API call from a REST client with extra `userId`, `ownerId`, and `tripId` query values and another user's id in headers: the response is the caller's, unchanged.
3. Share a trip to the first account by email before it ever signs in with that email: after sign-in it appears (case-insensitive).

## 7. Layout, bottom bar, and accessibility

At 320px, 360px, 390px, 768px, 992px, and 1280px, signed in:

1. No horizontal page scroll at any width, including 200% text zoom at 320px; long trip names and item titles clamp at two lines without pushing the actions off the card.
2. **First screen at 360 by 640 with the bottom bar**: trip name, status line, first next-up item, and "Open trip" are all visible without scrolling (SC-001).
3. Scroll to the end at 360px: the last element ends above the bottom bar; at 768px, 992px, and 1280px the page sits beside the sidebar without overlap. The sidebar and the bottom bar look and behave exactly as in 047.
4. The rail: below 768px it scrolls sideways by touch and mouse wheel, the next card peeks, cards snap, the page does not scroll sideways; Tab reaches each card and scrolls it fully into view; focusing the rail itself shows a ring and the arrow keys scroll it. From 768px it is a two-column grid, three from 992px.
5. Targets: every action, row, card, Retry, the toggle, and "All trips" measures at least 44px by 44px (DevTools Computed or the E2E measurement).
6. Keyboard: Tab order follows reading order (page heading, Now card name, "Open trip", add link, strip toggle or rows, "All trips", the rail and its cards, then the 047 bar); every stop has the 2px focus ring.
7. Screen reader (NVDA or VoiceOver): one `h1`; headings "Happening now" or "Coming up", "Needs attention", "Your trips"; the progress reads "Day 3 of 8"; counts read as text; rows read with their counts; the card links read with the trip name; nothing is announced on its own except "Loading your dashboard" and the error.
8. Forced colors (Windows High Contrast or DevTools emulation): the Now card and rows keep visible borders, the contour is gone, the progress track and fill are distinguishable, focus rings remain.
9. Reduced motion: nothing animates; the rail snaps without smooth scrolling.
10. Night and Day: text pairs and the progress track read clearly; the contour lines never reduce legibility.
11. axe (the E2E scan, or the browser extension) on Home signed in and as a visitor: no serious or critical violations, no new exclusion in `AccessibilityExclusions`.

## 8. Visitor

At 360px and 1280px, Day and Night, signed out: one `h1` (the headline), one supporting sentence, "Sign in" (primary) and "See how it works" (secondary, opens About), then the three value cards; no photograph, no transport cues, no planning tips; the contour is subtle and the text is readable; the actions are at least 44px; no horizontal scroll. In the Network panel, the page loads no `home-hero.jpg`.

## 9. Real device (record the result)

On a real notched phone with the bottom bar: the rail's touch scrolling and snapping, the first screen (section 7 step 2), the strip's collapse, and the last element clearing the bar. iOS shows scrollbars only while scrolling, so confirm the peeking card is the cue and write down whether it is enough.

## 10. Measured values and results (fill in during implementation)

| Item | Value |
|---|---|
| `EXPLAIN (ANALYZE, BUFFERS)` of `GetDashboardFacts.sql` on 200 trips, 5,000 items | 200 accessible trips (120 owned, 80 shared in, 300 noise shares, 5,000 items), PostgreSQL 16 (`pgvector/pgvector:pg16`), `DashboardQueryPlanTests`. **Execution 3.1 to 4.2 ms**, planning 0.6 ms, about 8,500 buffer hits. Owner arm: bitmap index scan on `trips_owner_updated_idx` (120 rows). Share arm: hash join of a seq scan on `trip_shares` (608 rows, filter on user id or `lower(member_email)`, 528 removed) with a seq scan on `trips` (1,072 rows). Per trip (200 loops): index scans `tracked_items_owner_trip_local_start_idx` (25 rows) and `trip_legs_owner_trip_local_start_idx` (2 rows) for the counts, and `trip_legs_owner_trip_start_idx` / `tracked_items_owner_trip_start_idx` plus an incremental sort for the three zone candidates. Full plan: `dashboard-plans.txt` next to the test assembly |
| `EXPLAIN (ANALYZE, BUFFERS)` of `GetDashboardNextUp.sql` | Same data, a trip with unfinished items: **execution 0.07 ms**, planning 0.3 ms. The `access` CTE is one `trips_pkey` probe (the share probe is never executed for the owner); the legs and items arms are index scans on `(owner_user_id, trip_id, ...)` followed by a 3-row top-N sort |
| Index added (expected: none) and why | **None.** The only sequential scans are the 608-row `trip_shares` and the 1,072-row `trips` heap in the share arm, 0.1 ms in total; the 500 ms budget is met about 100 times over, so research D5's candidate `030_trip_shares_member_email_idx.sql` is not justified (FR-037) |
| p95 of the summary, 200 trips and 5,000 items (target 500 ms) | **15.1 ms** (min 6.1, median 7.6, max 19.9 over the timed requests through the real endpoint on the Testcontainers PostgreSQL; `DashboardPerformanceTests`). Asserted on the test database, as approved, so it is a regression bound and not a production figure |
| Commands per summary at 1, 10, 200 trips and 0, 5, 5,000 items (expected: 2, 2, 2) | **1 command** for the facts alone and for an account with no trips; **2 commands** for facts plus next-up at (1 trip, 0 items), (10, 50 items), and (200 trips, 5,000 items), identical across sizes (`DashboardRoundTripTests`, through `CountingConnectionFactory`) |
| Dashboard requests per signed-in load (expected: 1) | **1**, pinned by `DashboardViewStateTests` (stub client call count, never from `OnInitialized`, no repeat on re-render). The circuit makes the call on the server, so a browser network log cannot see it; the signed-in E2E case `Browser_NeverCallsTheApiDirectly` asserts the browser itself makes no `/api` call and was **not run** (needs the owner's storage state, T092) |
| E2E run (visitor, signed-in) and what skipped | Visitor subset (`DashboardTests`, `SidebarChromeRegressionTests`, `SidebarNavigationTests`, `BottomNavigationTests`, `ShellAccessibilityTests`, `ConditionEmulationTests`, `PublicNavigationTests`, `AccessibilityScanTests`) against `http://localhost:5079`: **66 passed, 0 failed, 48 skipped** (every skip is a signed-in case that needs `TRIPPLANNER_E2E_STORAGESTATE` and `TRIPPLANNER_E2E_TRIP_ID`). `ShellAccessibilityTests.SkipLink_IsTheFirstTabStop_AndMovesFocusToThePageHeading` (it loads `/about`) failed once in three runs and passed on repeat; it is timing-sensitive and not related to Home |
| Real-device check (section 9) | **Not run**; owner check T093 |
| Tests changed from the old Home, with the reason for each | see `plan.md` and the Implementation notes in `tasks.md` (one unlisted change: `SidebarChromeRegressionTests.PageHeaderIsReadableFlushFullWidthAndScrollsAway` no longer lists visitor `/`, which has no page-header band by design) |
