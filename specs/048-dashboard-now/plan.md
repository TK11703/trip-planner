# Implementation Plan: Signed-in Dashboard ("Home") Rework

**Feature**: `048-dashboard-now` | **Date**: 2026-12-20 | **Spec**: [spec.md](spec.md) | **Depends on**: `006`, `010`, `016`, `021`, `022`, `024`, `035`, `039`, `044`, `045`, `046`, `047`

**Working branch**: `048-dashboard-now`, cut from `main` (which contains 046 and 047). Features are not stacked: this branch merges to `main` on completion and does not depend on any other open feature branch.

## Summary

Replace Home with a dashboard that answers "what is next?" and "what needs me?" in one request. A new read-only API slice, `GET /api/dashboard/summary`, returns the Now trip (in progress, else the soonest upcoming) with its status numbers and up to three next-up items, the attention counts (pending inbox drafts and unassigned items on editable, unfinished trips), up to six other trips in the existing `TripSummary` shape, and the total accessible trip count. Access is scoped by the validated claims in SQL for every part (owner, collaborator, viewer, and email-matched shares, de-duplicated). A trip's "today" and phase come from a derived reference time zone (earliest stay leg, else earliest travel leg's arrival, else earliest item, else the profile zone, else UTC) computed in C# with `TimezoneOptions`, the injected `IClock`, and `DateOnly` arithmetic so DST can never skip or repeat a day; SQL returns plain facts (two commands, three result sets in the first, a fixed number whatever the account holds). On the Web, `Home` becomes thin: signed in it shows `EntryPageHeading "Home"` and a `DashboardView` that makes the single request after the first interactive render (so the prerender pass cannot double it), renders a skeleton, the Now card, the Needs attention strip (a width-probed disclosure below 768px), and a "Your trips" rail (a sideways snap row below 768px, a 2/3-column grid above); visitors keep a calm hero on the Trailhead contour surface with the three value cards. The photo hero, the planning tips, the transport cues, `RecentTripsList`, `home-hero.jpg`, and the tokens only they used are removed; the recent-trips endpoint stays. No schema change, no new dependency beyond one 3-line script module. Decisions and rejected alternatives are in [`research.md`](research.md); behavior and worked cases are in [`data-model.md`](data-model.md); wire and markup contracts are in [`contracts/dashboard-summary-api.md`](contracts/dashboard-summary-api.md) and [`contracts/dashboard-ui.md`](contracts/dashboard-ui.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (Minimal API slice, Dapper repository, Razor components); CSS (custom properties, `color-mix`, `repeating-radial-gradient`, scroll snap, media queries); one JavaScript ES module (3 lines).

**Primary Dependencies**: Existing: ASP.NET Core Minimal APIs, Dapper, Npgsql, Blazor Web App (interactive server), Bootstrap 5.3.3 (vendored, unedited), the 035 tokens and 046 Trailhead identity, `ActionIcon`, `TrackedItemIcon`, `TripCard`. No new package, font, icon set, or CSS tooling. No NodaTime (`TimeZoneInfo` through `TimezoneOptions` is the app's zone catalog).

**Storage**: PostgreSQL, **read-only**. No table, column, index, or migration is added. Reads `trips`, `trip_legs`, `tracked_items`, `trip_shares`, `parsed_item_drafts`, `users`; writes one `audit_events` row per successful read (the existing event).

**Testing**: xUnit; real PostgreSQL through Testcontainers (`TripPlanner.Database.Tests`, `TripPlanner.Api.Tests` with `PostgresApiFactory`); bUnit and static style tests (`TripPlanner.Web.Tests`, the style checks in the `Theme` namespace so `ui-quality.yml` runs them); Playwright and axe (`TripPlanner.E2E.Tests`, opt-in; signed-in cases skip without a storage state); the manual matrix in [`quickstart.md`](quickstart.md).

**Target Platform**: Azure Container Apps (API and Web as containers); evergreen browsers (`color-mix` and scroll snap are baseline); 320px and up.

**Project Type**: Web application: Contracts, Database, Api, Web, plus tests.

**Performance Goals**: One dashboard request per signed-in Home load; at most two database commands per summary; the summary at or under 500 ms at p95 for 200 trips and 5,000 items on the test database (SC-005); no layout shift when data replaces the skeleton.

**Constraints**: Constitution I to X and `.github/copilot-instructions.md`; identity only from validated claims; parameterized Dapper with explicit snake_case columns; `CancellationToken` through every layer; no raw color, radius, spacing, shadow, or duration; no `!important`; no new fixed or sticky element; sidebar, bottom bar, Trips page, and trip page unchanged; `GET /api/trips/recent` unchanged.

**Scale/Scope**: New: 1 contract file, 3 read-model records and 1 repository (2 files) with 2 SQL files, 1 endpoint group + 1 endpoint + 1 service + 3 pure rule classes, 1 Web client, 8 components, 1 formatting helper, 1 stylesheet, 1 script. Changed: `Home.razor`, `TripCard` (one optional parameter), `QueryLimits`, 2 API DI/mapping files, 1 Web DI file, `App.razor`, `app.css`, `components.css`, `bootstrap-bridge.css`, `tokens.css`, `design-system.md`, `ui-quality.yml`, `KeyScreens`. Removed: `RecentTripsList`, `home-hero.jpg`, `ATTRIBUTION.md`, hero/tip CSS and tokens. About 17 new test files and 11 updated or removed.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I Trip planning domain | PASS | PASS | Surfaces the trip, its next items, and the review queue; no new concept |
| II .NET stack | PASS | PASS | C# 14 / .NET 10, Blazor, Aspire unchanged; Razor components; one small script module |
| III Minimal API vertical slices | PASS | PASS | `Features/Dashboard`: endpoint, DTOs in Contracts, service, extension mapping method; `Program.cs` untouched (the call is in the existing extension) |
| IV PostgreSQL with Dapper | PASS | PASS | Dapper only; SQL files in the Database project (`Scripts/Queries/Dashboard`); `QueryMultipleAsync` as `TimelineRepository` does |
| V Container app readiness | PASS | PASS | No local-only assumption; the Web uses the existing `https+http://api` discovery address; no new config |
| VI Design tokens | PASS | PASS | Only `--tp-*` in `dashboard.css`; `NoRawColorLiteralsTests` scans it; the contour is built from `color-mix` over tokens; the hero-only raw-color tokens are deleted, not added to |
| VII Accessibility | PASS | PASS | Heading order, labelled sections, `progressbar` with value text, live regions only for loading and error, 44px targets, visible focus on every stop, forced colors, reduced motion, 200% text, contrast evidence for the contour text pairs (research D17) and the track; axe in both themes at 360px and 1280px |
| VIII Bootstrap usage | PASS | PASS | `btn`, `row`, `visually-hidden` utilities; dashboard CSS is a global token sheet, not scoped color; no vendor edit; no `!important`; no jQuery |
| IX Visual language | PASS | PASS | Border-first, one elevation, display font for headings, tabular numerals for counts and times, marigold only as the progress fill and decorative, `ActionIcon` glyphs only, no emoji, Day and Night parity |
| X Task flow and feedback | n/a | n/a | No save, discard, or confirm flow; "Retry" gives visible, announced feedback (status while loading, alert on failure) |
| Design System Constraints (new UI dependencies) | PASS | PASS | None added |
| Development Workflow (independent vertical slice) | PASS | PASS | Deliverable alone on `main`: one read-only endpoint plus Web components; no data change; the old endpoint remains |
| Project instructions | PASS | PASS | Thin handler; owner and identity from claims; SQL scoped by caller; parameterized Dapper; nullable safety; async with tokens end to end; DTOs not entities; no secret or sensitive logging (the handler logs nothing); UTC instants and `DateOnly` with `date` (no zoned storage added); `ApiError` consistent errors; tests for every observable change; module-based interop disposed; follows `design-system.md` |

No violation, so no amendment. The additions that need justification are under Complexity Tracking.

## Design decisions

1. **One slice, one request.** `GET /api/dashboard/summary` returns everything Home needs; the Web makes exactly one call (FR-003).
2. **Facts in SQL, rules in C#.** SQL returns per-trip facts and one candidate per zone step; `DashboardTimeRules` and `DashboardSelection` apply the zone, today, phase, Now, rail, and attention rules with an injected clock. The unit tests need no database.
3. **Two commands, fixed.** Facts (three result sets) plus next-up for the chosen trip. Legs and items join on owner and trip so the existing indexes serve every probe.
4. **Access is in the SQL of every part** and the next-up query re-checks it. One row per trip even when an owner also holds a share or two shares match.
5. **No `OnInitializedAsync` call.** The page prerenders; the request is sent after the first interactive render only (research D13).
6. **Fixed failure text.** The page never prints `ex.Message` (a deliberate change from the old recent list).
7. **Styles in one token-only sheet** (`dashboard.css`), classes prefixed `dash-`, no scoped CSS.
8. **The bottom bar's space is inherited** from `.app-content`; the dashboard adds none and nothing fixed.
9. **Remove what the new Home retires** (hero photo, tips, cues, `RecentTripsList`, dead tokens), keep what others use (`/api/trips/recent`, `TripCard`, `NoTripsEmptyState`).
10. **Tests pin behavior, not appearance**: rule tables, SQL on PostgreSQL, rendering states, static CSS structure, and a few browser measurements.

## Project Structure

### Documentation (this feature)

```text
specs/048-dashboard-now/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── checklists/requirements.md
└── contracts/
    ├── dashboard-summary-api.md      # route, auth, request, response DTOs, errors, caps, access rules, audit, Web client contract
    └── dashboard-ui.md               # components, markup, headings and landmarks, breakpoints, CSS hooks and tokens, behaviors, script
```

`data-model.md` is behavioral (no schema change). `tasks.md` is produced by `/speckit.tasks`.

### Source Code (implementation targets)

```text
src/TripPlanner.Contracts/
  Dashboard/DashboardContracts.cs                       # new: response, now trip, next-up item, attention, two enums + converters
  Common/QueryLimits.cs                                 # + DefaultDashboardTripLimit 6, MaxDashboardTripLimit 12, CoerceDashboardTripLimit
src/TripPlanner.Database/
  Dashboard/IDashboardReadRepository.cs                 # new: GetFactsAsync, GetNextUpAsync
  Dashboard/DashboardReadRepository.cs                  # new: Dapper, QueryMultipleAsync for the facts
  Dashboard/DashboardReadModels.cs                      # new: DashboardFacts, DashboardTripFact, DashboardNextUpRow
  Scripts/Queries/Dashboard/GetDashboardFacts.sql       # new: trips (+ lateral facts), pending draft count, profile zone
  Scripts/Queries/Dashboard/GetDashboardNextUp.sql      # new: access-checked unfinished items and travel legs, LIMIT @Take
src/TripPlanner.Api/
  Features/Dashboard/DashboardEndpointRouteBuilderExtensions.cs   # new: MapDashboardEndpoints, group and policy
  Features/Dashboard/GetDashboardSummaryEndpoint.cs               # new: thin handler, limit parsing, audit
  Features/Dashboard/DashboardLimit.cs                            # new: TryParse for the query value
  Features/Dashboard/DashboardSummaryService.cs                   # new: IDashboardSummaryService + implementation (orchestration)
  Features/Dashboard/DashboardTimeRules.cs                        # new: reference zone, today, phase, day numbers
  Features/Dashboard/DashboardSelection.cs                        # new: Now pick, rail order, attention aggregation, id comparer
  Extensions/WebApplicationBuilderExtensions.cs                   # + 2 AddScoped lines
  Extensions/WebApplicationExtensions.cs                          # + app.MapDashboardEndpoints()
src/TripPlanner.Web/
  Features/Dashboard/IDashboardApiClient.cs             # new: interface + DashboardApiClient (one GET)
  Features/Dashboard/DashboardFormatting.cs             # new: status text, count text, FormatWhen, link builders
  Extensions/WebApplicationBuilderExtensions.cs         # + AddHttpClient<IDashboardApiClient, DashboardApiClient>
  Components/Pages/Home.razor                           # rewritten: thin composition (AuthorizeView)
  Components/Dashboard/DashboardView.razor              # new: state machine, the one request, retry, focus, width probe
  Components/Dashboard/DashboardSkeleton.razor          # new
  Components/Dashboard/DashboardError.razor             # new
  Components/Dashboard/NextTripCard.razor               # new: Now card + next-up list
  Components/Dashboard/NowEmptyCard.razor               # new: no-trips and no-upcoming prompts
  Components/Dashboard/NeedsAttentionStrip.razor        # new
  Components/Dashboard/TripsRail.razor                  # new
  Components/Dashboard/VisitorHero.razor                # new
  Components/Trips/TripCard.razor                       # + optional HeadingId (aria-labelledby); nothing else
  Components/Trips/RecentTripsList.razor                # DELETED
  Components/App.razor                                  # + <link href="css/dashboard.css">
  wwwroot/css/dashboard.css                             # new: all dashboard styles, forced colors, reduced motion
  wwwroot/js/dashboard.js                               # new: isWideViewport()
  wwwroot/css/app.css                                   # - .hero-welcome, .hero-media, .transport-cue*, .planning-tip* (and the media-query copies)
  wwwroot/css/components.css                            # - .hero-welcome .btn-light / .btn-outline-light
  wwwroot/css/bootstrap-bridge.css                      # - .hero-welcome heading-color rule
  wwwroot/css/tokens.css                                # - --tp-hero-*, --tp-on-image*, --tp-shadow-hero
  wwwroot/img/brand/home-hero.jpg, ATTRIBUTION.md       # DELETED (open question 4)
docs/design/design-system.md                            # "Dashboard (Home)" section (FR-049)
specs/046-trailhead-identity/contracts/color-palettes.md  # one-line note: --tp-hero-* removed in 048
.github/workflows/ui-quality.yml                        # path filter + specs/048-dashboard-now/contracts/**
.github/copilot-instructions.md                         # SPECKIT block -> 048 plan (done in the planning step)
tests/
  TripPlanner.Api.Tests/Dashboard/        (new folder, see Test plan)
  TripPlanner.Database.Tests/Dashboard/   (new folder + Infrastructure/CountingConnectionFactory.cs)
  TripPlanner.Web.Tests/Dashboard/        (new folder), Theme/DashboardStylesTests.cs, Infrastructure/StubDashboardApiClient.cs
  TripPlanner.E2E.Tests/DashboardTests.cs, Infrastructure/KeyScreens.cs (+ signed-in Home)
```

**Structure Decision**: all four production projects change, in the existing dependency direction (Web and Api to Contracts, Api to Database to Contracts); Web never references Database. New code lives in a `Dashboard` feature folder in each project, as `Notifications` and `TripUpdates` do.

## Requirement coverage

| Requirements | Delivered by | Checked by |
|---|---|---|
| FR-001, FR-002 | `Home.razor` composition; `VisitorHero`; tips removed | `HomePageTests`, `VisitorHomeTests`, `BrandCopyContractTests` (tips absent), E2E visitor |
| FR-003 | `DashboardView` one call after first interactive render; `IDashboardApiClient` | `DashboardViewStateTests` (one call, none for visitor, none in the prerender pass), quickstart section 3 |
| FR-004, FR-005 | Claims-only identity; share rule in SQL; no identity parameter | `DashboardIsolationTests`, `DashboardReadRepositoryTests`, source test on the handler |
| FR-006 to FR-009 | `DashboardTimeRules`, `TimezoneOptions`, injected `IClock`, `DateOnly` arithmetic | `DashboardTimeRulesTests` (fallback steps, table in `data-model.md` 4.3), endpoint tests with a fixed clock |
| FR-010 | `DashboardSelection.PickNow` | `DashboardSelectionTests` |
| FR-011 to FR-018 | `NextTripCard`, `NowEmptyCard`, `DashboardFormatting`, next-up SQL | `NextTripCardTests`, `DashboardFormattingTests`, `DashboardReadRepositoryTests` (next-up) |
| FR-019 to FR-022 | Attention SQL facts + `DashboardSelection` attention; `NeedsAttentionStrip`; width probe | `DashboardSelectionTests`, `DashboardReadRepositoryTests`, `NeedsAttentionStripTests` |
| FR-023 to FR-027 | Rail ordering; `TripsRail`; `TripCard.HeadingId`; rail/grid CSS | `DashboardSelectionTests`, `TripsRailTests`, `DashboardStylesTests`, E2E signed in |
| FR-028 | `VisitorHero`, contour CSS | `VisitorHomeTests`, `DashboardStylesTests`, E2E visitor |
| FR-029, FR-030 | `DashboardSkeleton`, `DashboardError`, retry and focus, `CallApiAsync` | `DashboardViewStateTests`, `ApiChallengeTests` (retargeted) |
| FR-031 to FR-037 | The Api slice, Database repository and SQL, contracts, audit, no schema change | `GetDashboardSummaryEndpointTests`, `DashboardIsolationTests`, `DashboardReadRepositoryTests`, `DashboardRoundTripTests`, `DashboardPerformanceTests` |
| FR-038 to FR-041 | `dashboard.css` tokens, contour, accent rule, forced colors, reduced motion, offset | `DashboardStylesTests`, `NoRawColorLiteralsTests`, `PaletteContrastTests`, `ConditionEmulationTests` |
| FR-042 to FR-045 | Markup contract (headings, `aria-labelledby`, `progressbar`, `ol`, rail region) | `DashboardViewStateTests` structure cases, `NextTripCardTests`, `TripsRailTests`, axe |
| FR-046, FR-047 | The tests listed below | n/a |
| FR-048 | The updated tests listed below | Whole suite green, scans without new exclusions |
| FR-049 | `design-system.md` | Review; links resolve |

## Implementation outline (input to `/speckit.tasks`)

Order matters where noted. Each numbered step is independently testable.

1. **Contracts and limits**: add `DashboardContracts.cs` (enum JSON converters as in `TripDataChatContracts`) and the `QueryLimits` additions with unit tests. No behavior yet.
2. **Pure rules** (Api): `DashboardTimeRules`, `DashboardSelection` (including the ordinal id comparer), `DashboardLimit`; write `DashboardTimeRulesTests`, `DashboardSelectionTests`, `DashboardLimitTests` first (table-driven from `data-model.md`). No database, no HTTP.
3. **Database slice**: `DashboardReadModels`, `IDashboardReadRepository`, `DashboardReadRepository`, the two SQL files; write `DashboardReadRepositoryTests` and `DashboardRoundTripTests` on PostgreSQL. Run `EXPLAIN` and record it in `quickstart.md` section 10; add an index only per research D5.
4. **Service, endpoint, DI**: `DashboardSummaryService` (two commands, `nowUtc` from the clock, `ToUniversalTime()` for Npgsql), `GetDashboardSummaryEndpoint` (limit parsing, audit), `MapDashboardEndpoints`, the DI lines. Write `DashboardSummaryServiceTests`, `GetDashboardSummaryEndpointTests`, `DashboardIsolationTests`, `DashboardPerformanceTests`. Needs steps 1 to 3.
5. **Web client and formatting**: `IDashboardApiClient`/`DashboardApiClient`, registration, `DashboardFormatting`; `DashboardApiClientTests`, `DashboardFormattingTests`, `StubDashboardApiClient`. Needs step 1.
6. **Styles and script**: `dashboard.css` (tokens only, contour, progress, strip, rail and grid, skeleton, hero, forced colors, reduced motion), `dashboard.js`, the `App.razor` link, the retirements in `app.css`, `components.css`, `bootstrap-bridge.css`, `tokens.css`; `DashboardStylesTests`; update `BootstrapBridgeTests`. Do this before the components so the markup can be checked against real rules.
7. **Components**: `DashboardSkeleton`, `DashboardError`, `NextTripCard`, `NowEmptyCard`, `NeedsAttentionStrip`, `TripsRail` (+ `TripCard.HeadingId`), `VisitorHero`, `DashboardView`; then rewrite `Home.razor` and delete `RecentTripsList`. Write the bUnit files alongside each. Needs steps 5 and 6.
8. **Update the old-Home tests** (table below) in the same change that removes what they pin; delete the two skipped placeholder files.
9. **Browser tests**: `DashboardTests`, the rewritten `HomeHeroSpansTheContentArea...`, `KeyScreens` (+ signed-in Home).
10. **Docs and workflow**: `design-system.md`, `ui-quality.yml`, the palette contract note, the final `quickstart.md` numbers.
11. **Verify and hand off**: `dotnet build TripPlanner.slnx`, the filtered runs, the full run, the opt-in E2E set with a storage state, and the quickstart manual matrix including a real phone with the bottom bar.

## Test plan

### Existing tests that change (FR-048: only those that pin the old Home, each to the new behavior, no other loosening)

| Test | Change | Why it is not a loosening |
|---|---|---|
| `Web.Tests/Home/HomepageBrandingRefreshTests.AnonymousHome_IsImageLed_WithTransportCuesAndPlanningTips` | Rewritten as the visitor case in `VisitorHomeTests`: hero present (`.dash-hero`), headline text unchanged, "Sign in" and "See how it works" with the same hrefs, value cards present, planning tips and transport cues absent, no `img` | Every old assertion that still holds is kept (headline, secondary action, sign-in href); tips and cues are asserted **absent** by FR-002; the label "Sign in to begin" becomes "Sign in" by FR-028 |
| `HomepageBrandingRefreshTests.AuthorizedHome_RetainsRecentTripsNavigation` | Rewritten in `HomePageTests`: signed in shows the "Home" heading and the dashboard (skeleton, then content with a stub client); "Recent trips" and the hero are absent | The old text is replaced by the new structure, asserted more strictly (one `h1`, no breadcrumb) |
| `Home/LandingPageModernRefreshTests.cs`, `Home/LandingPageTests.cs` | Deleted. Both tests are `Skip`ped placeholders that name the old hero and never run | Real tests replace them (`VisitorHomeTests`); no executing assertion is removed |
| `Home/RecentTripsComponentTests` | The five `RecentTripsList` cases are ported to `DashboardViewStateTests`/`HomePageTests` (visitor makes no call; no-trips state; cards; the old "limit 3" case is replaced by "requests the default limit, exactly once"); the `TripCard` and `TripApiClient` cases stay in the file untouched | Nothing the old tests guaranteed is dropped; the recent endpoint and client keep their tests |
| `Home/RecentTripsModernRefreshTests.cs` | Deleted; its empty-state intent moves to the no-trips case of `NextTripCardTests` | The component it renders is removed; the replacement asserts the same friendly-first-trip behavior |
| `Auth/ApiChallengeTests` (four `RecentTripsList` cases) | Retargeted at `DashboardView` with `StubDashboardApiClient`: challenge goes to the handler and shows no error; cancellation shows no error; failure with no handler registered shows the **fixed** message; genuine failure shows the **fixed** message | The challenge and cancellation assertions are unchanged. The two failure cases deliberately flip from "the exception message is shown" to "the exception message is **not** shown" (FR-030, SC-012). This is the one intended tightening of an old expectation; the details are in research D13 |
| `PublicContent/PublicPageTests.AnonymousHome_RendersPublicContentWithoutCallingProtectedTrips` | `Sign in to begin` becomes `Sign in`; the single `h1` is now the hero headline instead of "Home"; `.hero-welcome h2` becomes `.dash-hero h1`; "no call to the trip client" is kept and a throwing `IDashboardApiClient` is added | Same intent (public content, no protected call); the heading assertion follows FR-028 |
| `Brand/BrandCopyContractTests.PublicHome_IncludesHelpfulPlanningGuidance` | Replaced by `PublicHome_HasNoPlanningTips` (the two sentences absent); the outdated-terms test keeps running against the new markup unchanged | FR-002 removes the tips; the term scan is not weakened |
| `Theme/BootstrapBridgeTests.HeroHeadings_UseTheOnImageColor_NotTheThemeTextColor` | Replaced by `HeroHeadings_UseTheThemeTextColor`: the bridge has no `.hero-welcome` rule and `.dash-hero` does not reference `--tp-on-image` | The old rule existed only for text over a photo; the replacement guards the opposite contract |
| `E2E/SidebarChromeRegressionTests.HomeHeroSpansTheContentAreaLikeThePageHeader` | Rewritten for `.dash-hero`: spans the content column (left, right, and width equal the `.app-content` content box) at 1200 and 360, no horizontal scroll, both themes; the `.entry-page-heading` and planning-tips lookups are removed | Visitor Home has no `EntryPageHeading` and no tips by design; the layout intent (hero fits the column, no overflow) is kept |
| `E2E/Infrastructure/KeyScreens` | Adds `new("Home (signed in)", "/", true)` so the signed-in scan covers it | Adds coverage; "Home" (visitor) stays |
| Tests that must pass **unchanged** | `PublicNavigationTests` (`LandingHeading` text is kept), `TripsIndexMotivationTests`, `TripApiClientScopeTests`, all `TripCard` rendering cases, `NoTripsEmptyState` users, `SidebarInventoryTests`, `SidebarResponsiveStateTests`, `ShellStylesTests`, `BottomNavStylesTests`, `QuickNav*`, `NavigationParityTests`, `ConditionEmulationTests`, `AccessibilityScanTests` (visitor Home), the recent-endpoint API tests | They prove the shell, the Trips page, and the recent endpoint did not change |

### New unit tests (no database, no renderer)

| Class (`Api.Tests/Dashboard`) | Cases |
|---|---|
| `DashboardTimeRulesTests` | Zone fallback: stay wins over travel, item, profile; unresolvable stay, travel, item, profile each skipped; blank and whitespace ids; all missing gives UTC and no throw. Today and phase: the table in `data-model.md` 4.3 (Tokyo versus New York at one instant, both midnight edges, the 23-hour and 25-hour DST days with the second before and at each boundary, one-day trip, UTC+14 and UTC-12). Status inputs: `daysUntilStart` 12, 2, 1, 412; last day; past. Each named zone first asserts `TimezoneOptions.IsSupported` |
| `DashboardSelectionTests` | Now: in progress beats upcoming even when another starts tomorrow; overlap picks the earliest next unfinished item; trips with none rank after trips with one; no unfinished item falls to latest start, then earliest end, then id; upcoming by earliest start then id; past never; empty. Id order: two ids whose `Guid.CompareTo` and ordinal text order disagree resolve by text. Rail: group order, within-group order, Now trip excluded, limit and truncation, stable on repeats. Attention: viewer excluded, collaborator and owner included, past excluded, `UnassignedTripCount`, first-affected rule, zero cases |
| `DashboardLimitTests` | Absent, `0`, `-5`, `1`, `6`, `12`, `13`, `99999999999`, `-99999999999`, `+6`, `abc`, empty, `1.5`, `6,7`, ` 6`, repeated values |
| `DashboardSummaryServiceTests` | With a fake repository: no trips gives one command, no next-up call, empty response; Now trip gives exactly one next-up call for that trip; `ToUniversalTime()` passed; `CanAddItems` per access level; mapping of facts to `TripSummary` with the Trips-list item count; response bounds with 500 fake trips; profile zone and zone candidates reach the rules; the clock is the injected one |

### New API tests (real PostgreSQL, `PostgresApiFactory`, collection `ApiPostgres`; each test seeds its own `user-{Guid}` ids)

| Class | Cases |
|---|---|
| `GetDashboardSummaryEndpointTests` | 401 without authentication; 200 shape and camelCase and string enums; `limit` table (default 6, coerced to 12, `abc` 400 with `ApiError` `validation_failed` field `limit`, repeated 400, no echo of the value); forged `userId`, `ownerId`, `tripId` query values and headers ignored; empty account; fixed-clock scenarios end to end (in progress, upcoming, past-only, DST-spanning trip); bounded size (30 trips, 20 items each: at most 1, 3, 6); the audit row (`trip.read`, `trip-list`, null resource id, success) and no row for a 400 or 401; the handler source declares no identity parameter and has no `catch` |
| `DashboardIsolationTests` | Owner, collaborator, viewer, email-matched (mixed case, before first sign-in), and stranger over every part of the response: Now trip, next-up, rail, `totalTripCount`, draft count, unassigned counts, first-affected name; the raw JSON of the stranger's response contains no id or name from another user's data; another user's pending drafts never counted; a revoked share disappears; a trip owned and shared to its owner appears once |
| `DashboardPerformanceTests` (`[Trait("Category", "Performance")]`) | Seed 200 trips and 5,000 items with `generate_series`; warm up; p95 of 30 requests at or under 500 ms; record the value in `quickstart.md` section 10 |

### New Database tests (real PostgreSQL, `PostgresFixture`, collection `Postgres`)

| Class | Cases |
|---|---|
| `DashboardReadRepositoryTests` | Access: owner, collaborator, viewer, email match (case-insensitive), stranger, de-duplication (owned and shared, two matching shares, strongest access wins). Counts: `ItemCount` equals the Trips list's `ItemCount` for the same trip; `PlannedItemCount` excludes stay legs; `UnassignedItemCount` counts `trip_leg_id IS NULL` only. Zone candidates: earliest stay by UTC start then `sort_order`; earliest travel leg's end zone; earliest item's start zone; null when absent. `NextUnfinishedStartUtc`: end-before-now finished, end-equal-now unfinished, no-end item uses start, travel legs counted, stay legs not, `LEAST` with one side null. Draft count: pending only, discarded and confirmed excluded, other users excluded. Profile zone: present, and null with no user row. Next-up: order by UTC start, travel leg before item at equal instants, `LIMIT`, unfinished only, stay legs excluded, an item in a DST gap (`start_local` 02:30 on a spring-forward night) ordered by its UTC instant, a stranger's trip id returns no rows, a forged id of another owner's trip returns no rows |
| `DashboardRoundTripTests` | A counting `DbConnection` wrapper (`Infrastructure/CountingConnectionFactory`) counts executed commands: 1 for an account with no trips, 2 otherwise, identical for 1, 10, and 200 trips and 0, 5, and 5,000 items |

### New Web tests (bUnit, `TripPlanner.Web.Tests/Dashboard`)

| Class | Cases |
|---|---|
| `DashboardApiClientTests` | Path with and without `limit`; digits invariant; token passed; non-success throws; empty 200 body throws; enum strings round trip (pattern of `TripApiClientScopeTests`) |
| `DashboardFormattingTests` | Status text for every row of the FR-012 table; "Day N of N · Ends today"; singular and plural; `99+` for 100 and above, `99` stays; "in M trips"; `FormatWhen` with a resolvable zone (short name), an unresolvable zone (no zone name), blank zone, and a local time inside a DST gap (no throw); link builders (`/trips/{id}`, `#unassigned-items`, `/inbox/drafts`, item create, trip create) |
| `DashboardViewStateTests` | Loading: skeleton, one polite status "Loading your dashboard", shapes `aria-hidden`; the client is called exactly once and only after the first interactive render; visitor and unauthenticated never call. Error: `role="alert"`, fixed text, no exception text, Retry disabled while in flight with a status, success replaces the message and calls `tripFocus.focusById("dash-now-heading")`; challenge hands off and shows no error; cancellation shows no error; leaving cancels the token. Every loaded state: no trips, no upcoming, in progress, upcoming, no items, all finished, viewer without add link, owner and collaborator with add link, strip with 0, 1, and 2 rows, collapsed and expanded from the stubbed width probe, toggle `aria-expanded`, trips area with and without others, only-trip-is-the-card (no rail, no "All trips"). Structure: heading levels and `aria-labelledby`, progress attributes (in progress only; none for upcoming), live regions only for loading and error, link names contain their visible label, next-up is an `ol`, rail region name and `tabindex`, "All trips" outside the rail, card link name equals the trip name |
| `NextTripCardTests`, `NeedsAttentionStripTests`, `TripsRailTests` | Component-level versions of the cases above with direct parameters (plain-text names including markup characters, two-line clamp class, access badges on rail cards, no `ShowAccess` leak into the Trips list) |
| `VisitorHomeTests`, `HomePageTests` | Hero content and actions; no tips, cues, or image; one `h1`; value cards; signed-in page has no hero and no value cards; the page makes no call for a visitor |

### Static CSS and script tests (`Theme` namespace, run by `ui-quality.yml`)

`DashboardStylesTests` follows `BottomNavStylesTests` and `TripSurfaceStylesTests` (read the files, assert structure):

- **Wiring**: `App.razor` links `css/dashboard.css` after `trip-surfaces.css` and before `app.css`; `dashboard.js` exports only `isWideViewport` and its `(min-width: 768px)` literal equals a `@media (min-width: 768px)` in `dashboard.css`; `dashboard.css` has the 992px block.
- **Tokens only**: no `!important`; every `var(--tp-*)` named in `dashboard.css` exists in `tokens.css`; `padding`, `margin`, `gap`, `border-radius`, `box-shadow`, `transition`, and `animation` declarations use `var(...)`, `0`, `auto`, `inherit`, or percentages (a scanner proven by a bad sample, like `NoRawColorLiteralsTests`); no raw colors (the existing global scan also covers the file).
- **Offset and layers**: `dashboard.css` contains no `position: fixed`, `position: sticky`, `bottom:`, or `z-index`; `MainLayout.razor.css` still has `calc(1.25rem + var(--tp-bottom-nav-offset))` on `.app-content`.
- **Contour**: `.dash-now` and `.dash-hero` use `repeating-radial-gradient` with `color-mix(in srgb, var(--tp-primary)` over `var(--tp-surface-raised)`; computed contrast of `--tp-text`, `--tp-muted`, and `--tp-link` against that mix at 12% is at least 4.5 in Day and Night (recomputed from `tokens.css`, the research D17 evidence).
- **Accent rule**: `--tp-accent` appears in `dashboard.css` only inside the `.dash-progress-fill` rule, `--tp-accent-text` and `--tp-warning` nowhere, and no `Components/Dashboard/*.razor` file names `tp-accent`; the track uses `--tp-border-strong` and `PaletteContrastTests` still lists `border-strong` on `surface-raised` at 3.0.
- **Targets and focus**: each selector in the contract's Targets row declares `min-block-size: var(--tp-target-min)`; the rail and rows define a `:focus-visible` outline with the focus tokens.
- **Rail and grid**: `scroll-snap-type: x mandatory`, `overflow-x: auto`, `scrollbar-width: thin`, `flex: 0 0 80%`, and `overscroll-behavior-x: contain` below 768px; `repeat(2` at 768px and `repeat(3` at 992px.
- **Conditions**: a `forced-colors: active` block that sets the card border, removes the contour, and styles the progress with system colors; `prefers-reduced-motion` sets `scroll-behavior: auto`; any `transition` sits inside `prefers-reduced-motion: no-preference`.
- **Retirements**: no `.hero-welcome`, `.hero-media`, `.transport-cue`, or `.planning-tip` selector in any stylesheet; `home-hero.jpg` and `ATTRIBUTION.md` are absent; `tokens.css` declares no `--tp-hero-*`, `--tp-on-image*`, or `--tp-shadow-hero`; no `.razor` references `RecentTripsList`.
- **Docs**: `design-system.md` has a "Dashboard" section and links the two contracts.

### E2E tests (`DashboardTests`, opt-in)

Convention (as in `BottomNavigationTests`): visitor cases use `[AppUnderTestFact/Theory]` and need only the base URL; signed-in cases use `[SignedInAppUnderTestFact/Theory]` with `NewSignedInPageAsync` and skip without the storage state. The summary needs account data, so signed-in cases assert structure that holds for any state and measure the card only when it is present.

| Case | Viewports | Auth |
|---|---|---|
| Visitor hero: one `h1` with the headline, one supporting sentence, "Sign in" and "See how it works" visible and at least 44px, no `img`, the hero's `background-image` is a gradient (not a url), no horizontal scroll, readable in both themes | 360, 1280 | out |
| Visitor hero spans the content column like the old page-header test (rewritten) | 360, 1200 | out |
| Visitor Home loads no `home-hero.jpg` | 360 | out |
| Signed-in structure: one `h1` "Home", the first-area section, optional strip, optional "Your trips"; no hero, no tips; no horizontal scroll from 320 up and at 200% text | 320, 360, 390, 1280 | in |
| Signed-in first screen: when a Now card exists, trip name, status, first next-up item, and "Open trip" are inside the viewport above the bottom bar | 360x640 | in |
| Signed-in bottom space: the last element's bottom edge is above the bar's top edge after scrolling to the end | 360 | in |
| Signed-in rail: region is focusable, a card focused by Tab is fully inside the region's visible box, the page does not scroll sideways; grid columns 2 at 768 and 3 at 992 | 360, 768, 992 | in |
| Signed-in strip: toggle `aria-expanded` flips with Enter and Space; default collapsed at 360 with two rows and expanded at 1280 | 360, 1280 | in |
| Targets: every `.dash-*` action, row, toggle, card, and "All trips" is at least 44 by 44 | 320, 360, 390, 1280 | in |
| axe scan of Home signed in (the new `KeyScreens` entry) and as a visitor, both themes, no new exclusions; forced colors, reduced motion, and 200% text through the existing `ConditionEmulationTests` (visitor Home) | 360, 1280 | both |

## Security (OWASP Top 10)

| Risk | Treatment | Check |
|---|---|---|
| A01 Broken access control | The caller is the validated claims only; every trip, leg, item, draft, and zone read is scoped by `@UserId`/`@CallerEmail` in SQL; legs and items are never read by trip id alone; the next-up query re-checks access for its trip id; viewers never add to the attention counts or get the add link; no identity or trip identifier is accepted | `DashboardIsolationTests` (five roles over every part, raw-JSON absence, forged inputs), `DashboardReadRepositoryTests` (stranger and forged trip ids), handler source test |
| A02 Cryptographic failures | No secret, token, or credential handled here; the Web reuses the existing token handler; HTTPS and discovery as for other clients | n/a (no new surface) |
| A03 Injection | Parameterized Dapper from SQL files; `@Take` and every value are parameters; `limit` is parsed to an integer before use; trip names, item titles, and descriptions are rendered through Razor encoding as plain text and never as markup; the status text is built from numbers | SQL review; `NextTripCardTests` with markup-bearing names; the limit table |
| A04 Insecure design | Bounded response (1, 3, `limit` at most 12, fixed counts) and bounded round trips; failure shows a fixed message; no write | `DashboardRoundTripTests`, bounded-size test |
| A05 Security misconfiguration | The new group uses the same authorization policy; no CORS, cache, or header change; no new config | `GetDashboardSummaryEndpointTests` (401) |
| A06 Vulnerable components | No new package, font, or library; one 3-line script | n/a |
| A07 Authentication failures | An expired or missing token is a challenge through the existing handler, not an error page; no partial dashboard is shown | `ApiChallengeTests` (retargeted) |
| A08 Integrity failures | Read-only; no deserialization of untrusted types (a fixed response record) | n/a |
| A09 Logging and monitoring | One audit event per successful read with no trip content; the handler logs nothing and never formats an exception; the Web logs nothing about the data | audit test; source test |
| A10 SSRF | No outbound request from the new code except the Web's call to the discovered API | n/a |
| Information leakage | Fixed error text on the page and in the 400 body; no SQL, host, path, stack, or status code on screen; hosted Kestrel returns an empty 500; counts and names appear only for accessible data | `DashboardViewStateTests` (no exception text), endpoint tests, quickstart section 4 step 8 |

## Complexity Tracking

| Addition | Why it is needed | Simpler alternative rejected because |
|---|---|---|
| A separate `IDashboardApiClient` | One request per page and a self-contained slice; avoids editing twelve hand-written `ITripApiClient` fakes | A member on `ITripApiClient` touches twelve test classes and hides another slice behind the trip client (research D12) |
| Time rules in C# and a two-command read | The reference zone, "today", and the Now trip depend on zone-aware phase, which must use the app's zone catalog and a fixed clock | One SQL statement with `AT TIME ZONE` raises on unknown zones and cannot be unit-tested without a database (research D3, D4) |
| A 3-line script module | The strip's default depends on width at load; no accessible CSS-only way to open and close by breakpoint | `<details>` cannot be opened by CSS at a breakpoint; a resize listener is out of scope (research D15) |
| A new global stylesheet | One token-only home for the feature's rules and their static tests, outside scoped CSS per Principle VIII | Appending to `app.css` (already over a thousand lines of mixed eras) or scoped files with colors (research D17) |
| Deleting a 626 KB photo, its attribution, and orphaned tokens | The new hero is token-built; dead assets cost first-paint bytes and an attribution obligation | Leaving them unreferenced (research D19; open question 4) |

## Risks and mitigations

| Risk | Mitigation |
|---|---|
| Prerender doubles the request | Load in `OnAfterRenderAsync(firstRender)`; a test fails on a second call; the quickstart counts requests in the API log |
| `TimezoneOptions` lacks a zone on a runner | Tests assert `IsSupported` for each named zone first; production ids come from the same catalog the app already validates against |
| 500 ms p95 flaky on shared CI | Measure locally first, record the value; open question 2 |
| Email-only OR on `trip_shares` scans the table | Same as the Trips list; measured in the EXPLAIN step; an additive index only if proven (research D5) |
| A uuid tie-break that differs between .NET and PostgreSQL | One rule (ordinal canonical text) in `DashboardSelection`, pinned by a test with disagreeing ids |
| Removing hero tokens breaks a hidden reference | A repository-wide search before deleting, plus the retirements test and a full build |
| The collapse default looks wrong after resizing across 768px | Accepted and documented (research D15); no resize listener |

## Open questions

Four owner decisions, each with a default in [`research.md`](research.md) "Open questions": signed-in browser state and a real phone for verification; the CI budget for SC-005; whether unauthenticated dashboard calls should be audited; and whether `home-hero.jpg` is wanted elsewhere.
