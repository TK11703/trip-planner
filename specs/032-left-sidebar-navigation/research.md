# Research: Left Sidebar Navigation

Date: 2026-10-19. Scope: source inspection for feature 032; no application or database tests were executed. Findings below distinguish observed code from proposed behavior.

## 1. Shell and rendering boundary

**Evidence:** `src/TripPlanner.Web/Components/Layout/MainLayout.razor` renders NavMenu above the main container, then a footer with copyright, About, FAQ and authorized ThemeSelector. Authorized TripDataChat and the Blazor error UI sit outside the page container. `Components/App.razor` renders static Routes and loads Bootstrap's bundle. `Components/Routes.razor` uses AuthorizeRouteView and FocusOnNavigate targeting `h1`. ThemeSelector explicitly describes itself as an interactive island in the static layout. Existing isolated layout/nav CSS contains old sidebar/checkbox styles that do not match today's top-navigation markup; global `wwwroot/css/app.css` also contains active three-column navbar styles. Their presence is not proof that current navigation collapses or marks active routes.

**Decision:** Keep MainLayout static, retain the router and existing interactive pages, and make NavMenu a narrowly scoped InteractiveServer island. It owns the sidebar markup, disclosure controls and state. MainLayout becomes a two-column flex shell; the sidebar's rendered width naturally changes the adjacent main width. No render-fragment serialization across an interactive layout boundary and no global InteractiveServer conversion.

**Rationale:** Fits current interactive-island conventions without making layout Body an interactive parameter. Use Bootstrap utilities, theme tokens and small isolated shell CSS rather than retaining contradictory template rules.

**Alternatives considered:** Global interactive Routes/layout (unnecessary lifecycle and auth changes); a static CSS checkbox (insufficient Escape/focus/state behavior); simultaneous Bootstrap and Blazor ownership of drawer visibility (race-prone).

## 2. Height, collapse, mobile and focus

**Decision:** At Bootstrap `lg` (992px) and above, default to a 17.5rem expanded sidebar, sticky at top, `100vh` fallback and `100dvh` preferred, with vertical overflow. Collapse to a 3rem control rail with menu contents hidden from focus/accessibility; do not create an unlabeled icon-only miniature menu. Main uses `flex: 1; min-width: 0` and width-aware inner spacing rather than the previous global centered top-nav container. Below `lg`, default closed with the same small left control rail; opening shows an overlay drawer bounded by `min(17.5rem, calc(100vw - 3rem))`, not an inline column squeezing the document. The right-side content has the remaining width with no overlapping opener. This deliberately reserves a 3rem navigation gutter even on mobile. Validate the remaining 312px content width at a 360px viewport, reducing shell padding rather than causing horizontal scrolling.

Mobile open state uses Bootstrap offcanvas visual conventions but Blazor exclusively owns visibility, backdrop and accessible expanded state. A small disposable module handles focus movement/trapping and background inertness where browser interop is necessary; do not initialize Bootstrap Offcanvas against the same state-owned DOM. Escape/backdrop/Close dismiss; dismissal restores opener focus. Destination activation closes the drawer, releases inertness, and yields to route heading focus (main fallback when no h1), never restoring focus to a disappearing link. Handle viewport crossing while open by releasing trap/inert state; do not leave hidden focus. Respect reduced motion. The menu is expanded on desktop, closed on mobile before enhancement; initial markup must keep destinations usable if the interactive circuit has not attached (a semantic disclosure fallback is acceptable). No browser-storage or account persistence is required: state lasts for the mounted island; reconstruction may reset defaults.

**Rationale:** Explicit, testable behavior for full height and reclaimed space without inventing preference storage. Keyboard and focus behavior needs browser tests, not CSS-only assertions.

**Alternatives considered:** Persisting a new account preference; introducing jQuery or another framework; hiding all reopen controls; copying the old 641px breakpoint despite Bootstrap conventions.

## 3. Exact category inventory, authentication and theme

**Evidence:** `Components/Layout/NavMenu.razor` contains Home, authorized Trips, FAQ, About; the account dropdown contains Profile, Favorites, Inbox, Notifications, Sign out, plus identity and a capped unread badge (`99+`). Its initialization skips notification calls for visitors and clears the badge on caught failures, but inspection does not establish refresh behavior during authentication changes. `Components/Pages/Home.razor` already provides a visitor “Sign in to begin” anchor. `Components/Layout/ThemeSelector.razor` initializes account state on first interactive render, saves via the current API and disposes its event subscription.

**Decision:** Preserve BrandMark and Home. Trips category: prominent **New Trip**, Trips, Shared, Favorites (signed-in only). Account: current identity, Profile, Inbox, Notifications/badge, Sign out for authenticated users; Sign in for visitors. Help: FAQ and About for everyone. Appearance: existing ThemeSelector, signed-in only. Omit empty categories. Account links are individual items, not another dropdown. No weather, trip summary, shared-count badge, activity feed or other unrequested sidebar information.

Preserve MicrosoftIdentity account URLs, claim label fallback and existing theme API/cookie initialization. Keep exactly one mounted ThemeSelector, even if its region is hidden by collapse; do not reset or duplicate account theme initialization. Retain the existing Home sign-in CTA and prove it works with navigation closed. Reset unread state on identity changes/failure and guard against an old asynchronous response attaching a previous user's count; no new notification polling.

**Rationale:** Moves the actual current inventory and requested actions without creating capabilities. Theme remains authorized because that is its current access condition.

**Alternatives considered:** Adding anonymous theme saving, duplicating home sign-in, retaining a redundant account dropdown, or adding informational widgets.

## 4. Owned and shared list semantics

**Evidence:** `TripPlanner.Database/Scripts/Queries/Trips/GetTripsPage.sql` currently UNION ALLs owned trips with shares matching `member_user_id` **or** case-insensitive `member_email` against caller email. It orders by start date descending then trip ID, aggregates leg/item counts and uses a window total. `Trips/TripReadRepository.cs` exposes GetPageAsync and maps TripListResponse. `TripPlanner.Api/Features/Trips/GetTrips/GetTripsEndpoint.cs` obtains identity/email from ICurrentUser and coerces pagination via Contracts/Common/QueryLimits. `TripPlanner.Web/Features/Trips/TripApiClient.cs` has an existing unscoped GetTripsAsync; `Components/EmailIngestion/DraftEditForm.razor` also calls it. Recent trips already use a distinct owner-only query.

**Decision:** Add optional textual `scope=accessible|owned|shared` to GET `/api/trips`; omitted means accessible, preserving existing callers. Add TripListScope in Contracts as an internal typed vocabulary, without changing TripListResponse/TripSummary JSON. Trips UI explicitly requests owned; new `/shared` UI explicitly requests shared. Existing GetTripsAsync/GetPageAsync signatures retain accessible semantics; add named Web client methods and a scoped repository overload. Avoid positional CancellationToken breakage. Recent trips, draft placement, chat and ingestion candidate reads retain their existing behavior.

For the new scoped SQL, filter **before** count/order/pagination. Owned is `trips.owner_user_id = caller`. Shared is `owner_user_id <> caller` and a current share matching stable ID or claim-derived email using the same null/case rules as current access lookup. No request owner ID/email is accepted. Return one card per trip, even if multiple rows match both ID and email. Count legs/items independently of membership joins to avoid multiplied counts. Keep ordering `start_date DESC, trip_id`, description preview capped at 500, and SQL in Database.

New scoped pagination must return the correct TotalCount even for an empty out-of-range page. Use a single-statement filtered/count/page CTE query with a total row LEFT JOINed to page rows; a nullable private row projection carries total when there is no trip, and repository mapping excludes the sentinel from Trips. This keeps count and rows in one PostgreSQL statement snapshot without a new response shape or a second count call. Preserve the existing unscoped query path rather than broadening this feature into a rewrite of all accessible listing.

**Rationale:** An owned-by-default API would silently remove existing shared choices from unrelated consumers. Client-side filtering after pagination would give incomplete/empty pages and incorrect totals.

**Alternatives considered:** A new sharing storage model; a second dedicated endpoint with duplicate response types; silently changing all list calls to owner-only; accepting user IDs in query parameters.

## 5. Membership ambiguity and permissions

**Evidence:** `Scripts/Schema/007_trip_sharing.sql` has uniqueness on `(trip_id, member_user_id)`, not email, and indexes for member/trip lookup. `Scripts/Queries/TripSharing/GetTripAccess.sql` allows ID-or-email matches and uses LIMIT 1 without a tie order. `Database/TripSharing/TripSharingRepository.cs` maps access and mutations; `Api/Security/TripAccessResolver.cs` supplies claim email. CanEditContent is owner/collaborator; metadata/delete/sharing requires owner. Detail and mutation endpoints remain authoritative.

**Decision:** Do not change identity matching, grant/revoke rules, access resolver or mutation authorization. Deduplicate the **new list projection** by trip. If matching share rows disagree, use Viewer as conservative list display metadata; Collaborator only if all matching rows are collaborator. This does not grant or deny detail/mutation access: those endpoints still resolve current permission themselves. Test dual ID/email matches and duplicate matching shares. Revocation removes a trip only when no remaining authorized match exists; deleting one of two matching shares is not complete revocation. Owner never appears in Shared even with an anomalous self-share. No schema/index migration is justified by this feature's evidence. The existing resolver's ambiguous multi-match choice is recorded, not claimed fixed or audited.

**Rationale:** Required list uniqueness without introducing a new permissions policy or covertly expanding privileges.

**Alternatives considered:** ID-only membership (breaks invited-email access); resolving all access ambiguity in this feature (unrelated authorization refactor); duplicates from joining shares directly.

## 6. Breadcrumbs, return paths and nonstandard layouts

**Evidence:** `Components/Shared/EntryPageShell.razor` already renders EntryBreadcrumb before loading/error/heading/form content. TripsIndex and TripDetails render EntryBreadcrumb first. `Features/EntryPages/EntryPageUrls.cs` builds durable URLs and strictly allowlists return paths but does not currently accept `/shared`. TripCard attaches returnUrl to its detail anchor. Existing detail breadcrumbs are canonical Home > Trips > trip, not origin-dependent. `PrintLayout.razor` is chrome-free; TripPrint explicitly selects it. NotFound explicitly uses MainLayout; Error inherits the standard default. `wwwroot/css/app.css` contains print styles.

**Decision:** Keep breadcrumbs owned by pages (especially the full individual entry trails), not a global path-string breadcrumb generator. No DOM moving or duplicate layout breadcrumb. Main starts with Body; no global toolbar/chat/banner is inserted before a page's breadcrumb. Keep the sidebar rail/opener in the left region and use a border/surface distinction from main. Shared has Home > Shared; existing trip detail/entry trails remain canonical, including Trips ancestor, regardless of entry from Shared. Browser-back and valid returnUrl can return to Shared independently of canonical ancestry.

Add `/shared` and its page/pageSize query vocabulary to canonical URL construction **and both return-path/fallback allowlists**, keeping rejection of external, protocol-relative, encoded-path, unknown-query, duplicate-query and invalid-fragment values. TripDetails currently does not bind TripCard's returnUrl query parameter: browser Back can return to Shared, but no detail-to-Shared custom return flow is claimed or required here. Keep that behavior rather than expanding this feature into a new origin-tracking system. Do not propagate arbitrary origin parameters or force target=_blank; links retain modifier/middle-click and cold-new-tab semantics. Preserve all specialized entry routes and their full trails.

PrintLayout stays untouched unless a focused regression demands it. Hide the new sidebar, backdrop, opener and fixed chat launcher in print media and reset standard-shell offsets when printing a standard page; dedicated print routes remain chrome-free. Error/not-found/authorization fallback retain standard navigation but need no invented breadcrumb hierarchy. MicrosoftIdentity endpoints and standalone documents are not wrapped in a new shell. Leave reconnect/error facilities intact.

**Alternatives considered:** Inventing breadcrumbs for every route, hoisting entry trails into layout, replacing anchors with click handlers, or adding global navigation to print documents.

## 7. Validation research and limits

**Evidence:** Existing bUnit examples include `tests/TripPlanner.Web.Tests/Trips/TripsIndexMotivationTests.cs` (currently expects combined-list copy), `EntryPages/EntryBreadcrumbTests.cs`, and Theme tests. Database `Trips/TripQueryOwnershipTests.cs` asserts mixed accessible-list ordering against real PostgreSQL. API `Trips/TripOwnerIsolationTests.cs` performs real HTTP/database isolation tests; `TripSharing/TripSharingEndpointTests.cs` uses repository/access fakes for endpoint rules.

API `Infrastructure/PostgresApiFactory.cs` confirms its real `pgvector/pgvector:pg16` container, schema application and connection-factory replacement. `Infrastructure/TestAuthHandler.cs` supplies test-only user/email/scope headers, including `X-Test-Email` for email membership cases; default test scope is already valid, so missing-scope rejection needs an explicitly invalid scope. These helpers stay in the test host, never the production browser/API.

One bounded read-only Phase 0 research agent inspected harness infrastructure: Database PostgresFixture starts `pgvector/pgvector:pg16`, applies schema scripts and shares its container via SharedPostgres; unique fixture identities are necessary. E2E uses `TRIPPLANNER_E2E_BASEURL`, a shared headless Chromium fixture and fresh anonymous contexts. AppUnderTest tests skip if the URL is absent; several signed-in flows are unconditional skipped placeholders, with no general Entra login bootstrap.

**Decision:** Add bUnit inventory/state/client-request tests, real PostgreSQL scoped-list and API isolation tests, and executable public browser shell checks. Authenticated browser checks require a configured test tenant/account/session; do not count skipped placeholders as evidence. Quickstart provides commands and a scenario matrix rather than implementation bodies.

**Alternatives considered:** SQL text assertions or in-memory repositories as proof of membership/pagination behavior; claiming current E2E coverage; running a full implementation validation during documentation-only planning.

## Resolution

All feature/design unknowns have decisions above. No new package, service, migration, permission system or deployment change is required. Constitution gates passed at design scope; runtime correctness remains untested.
