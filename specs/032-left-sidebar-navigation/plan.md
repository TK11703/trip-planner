# Implementation Plan: Left Sidebar Navigation

**Feature**: `032-left-sidebar-navigation` | **Date**: 2026-10-19 | **Spec**: [spec.md](spec.md)
**Working branch**: `main` (Git observation). Setup returned `BRANCH=""` because selection uses `.specify/feature.json`; no branch was created or switched.
**Superseded in part by** [`036-app-shell-refresh`](../036-app-shell-refresh/spec.md): navy/purple sidebar colors, the dotted profile panel, fixed white shell buttons, the disabled search placeholder, and the 14px uppercase page title.
**Input**: Reconciled specification and the user's explicit full-height/grouped/collapsible menu, Shared, home sign-in, New Trip and first-right-content breadcrumb clarification. FR-010 is resolved; no extra sidebar information is invented.

## Summary

**Shell refinement (2026-10-19):** The user subsequently requested the SaaS-style navigation behavior from the INSPINIA reference. The shell now retains a grouped dark sidebar with a 4.5rem compact icon rail and adds a fixed 4rem upper toolbar containing the toggle and existing-action shortcuts. Desktop expanded width is 16rem; mobile uses a zero-gutter overlay drawer. This supersedes the original hidden 3rem rail and no-topbar presentation decisions below; API/data scope is unchanged. The page-title-left/breadcrumb-right header redesign is deferred to the next pass. See the updated [navigation contract](contracts/navigation.md).

**Toolbar/profile follow-up (2026-10-19):** Move Inbox and the single icon-only Light/Dark toggle to the upper toolbar. Place the signed-in identity beneath the sidebar brand, using a person glyph, name underneath, a right-side profile-settings cog and a muted dotted background. Replace redundant toolbar branding with a disabled search placeholder after the collapse control. On small phones, keep New Trip in the sidebar rather than duplicating it in the crowded toolbar. Existing theme persistence and authentication visibility remain unchanged.

**Readability/naming follow-up (2026-10-20):** The signed-in "Trips" sidebar group is renamed "Explore" to match visitors, and Profile Settings is the first Account item (followed by Inbox, Notifications, Sign out). The Profile page is titled "Profile Settings" (route stays `/profile`) with a "User Data" section heading. Shell action buttons (toolbar collapse, New Trip, Sign in, sidebar New Trip) use a fixed white foreground on the logo teal in both themes. Shared and Inbox drafts empty states are info alerts with a leading info icon.

**Page-header follow-up (2026-10-19):** The previously deferred title/breadcrumb migration is now implemented for all standard-layout pages. EntryPageHeading provides a full-width, normal-flow 40px strip directly below the toolbar, with icon/title in the left half and right-aligned page-owned breadcrumbs in the right half. Shared layout gutters keep the strip flush and the body inset; subtitles and existing actions remain below it. Loading/error states retain their header, long mobile trails scroll inside their half, and dedicated print documents retain their own presentation. This supersedes the original breadcrumb-before-heading and large-banner presentation below.

**Navigation/presentation follow-up (2026-10-20):** Help now precedes Account. Account includes Inbox and Profile Settings, which own their active indicators; the toolbar Inbox shortcut and identity-area settings cog remain plain navigation shortcuts. Toolbar New Trip is icon-only with a descriptive title and accessible name. Shell and site primary buttons share the logo's theme-aware brand colors, including hover/pressed states and contrasting text. Page-title SVGs and text share a centered vertical axis in the existing 40px strip.

Replace the top global navigation and footer with a full-height left menu and a visually distinct right main-content region. Preserve the actual current public/account links, identity, unread badge, authorized theme selector, home sign-in CTA, entry trails and real anchors. Add prominent New Trip and a Shared list for non-owned trips with current membership. Trips becomes an explicitly owned list.

Keep the existing multi-project architecture and static SSR layout with a narrowly interactive NavMenu. Extend the current authenticated trip-list API additively with explicit scope, leaving unscoped/default callers accessible to avoid changing draft-placement behavior. Add parameterized scoped Dapper SQL in Database; no schema migration or permission change. See [research](research.md), [data model](data-model.md), [navigation contract](contracts/navigation.md), [API contract](contracts/trip-lists.md), and [validation guide](quickstart.md).

## Technical Context

**Language/Version**: C# 14 / repository LangVersion=latest, .NET 10 (`net10.0`).
**Primary Dependencies**: Existing Blazor static SSR plus InteractiveServer pages/islands, ASP.NET Core Minimal API, Microsoft.Identity.Web 4.15.0, Bootstrap 5.3 conventions/assets, Aspire 13.5.4. No new packages or UI framework.
**Storage**: Existing PostgreSQL, Dapper 2.1.86 / Npgsql 10.0.3; SQL and persistence in TripPlanner.Database. No migration, collapse-preference storage or new sharing entity.
**Testing**: Existing xUnit 2.9.3, bUnit 2.11.3 and Playwright 1.63.0. Real PostgreSQL Testcontainers image `pgvector/pgvector:pg16` for SQL and API isolation. Mocked endpoints are not SQL evidence.
**Target Platform**: Desktop/mobile browser, existing container-ready API/Web and Aspire local orchestration.
**Project Type**: Existing multi-project Blazor web application with Minimal API middle tier and PostgreSQL backend.
**Performance Goals**: No new background polling or per-trip lookup calls; one paged list request for each list load; count/page share a single scoped SQL statement snapshot; collapsing yields 11.5rem of desktop content width after the shell refinement. No unmeasured latency or production-scale claim.
**Constraints**: Parameterized Dapper; claim-derived caller identity/email; server authorization; stable filtered pagination; existing public response shapes/default list behavior; 360px without shell-induced horizontal scrolling; visible keyboard focus; mobile focus trap/restore; preserve page-owned breadcrumbs/new-tab anchors and PrintLayout.
**Scale/Scope**: One shell, one new list route, one additive API query vocabulary, one scoped SQL read path, four existing test projects. 18 FRs; no deployment, framework migration, sharing-policy rewrite or unrelated refactor.

## Constitution Check

Gate evaluated from specification/constraints before research and re-evaluated against the completed design:

| Principle / gate | Pre-research | Post-design | Evidence |
|---|---|---|---|
| I. Trip-planning domain | PASS | PASS | Existing trips/itineraries; Shared discovers existing memberships |
| II. .NET / Blazor / Aspire | PASS | PASS | net10.0; no global interactivity conversion or framework change |
| III. Minimal API vertical slices | PASS | PASS | Existing GetTrips slice; parsing/orchestration in API, SQL in Database |
| IV. PostgreSQL / Dapper | PASS | PASS | New SQL file and repository overload; no ORM or schema migration |
| V. Container readiness | PASS | PASS | No local-only production service, new secrets or environment requirements |
| Independently testable slice | PASS | PASS | Scoped read slice, Shared UI slice, shell/presentation slice |
| Project instructions | PASS | PASS | Contracts separation, claims, cancellation, null-safe mapper, real SQL tests |
| Clarification / traceability | PASS | PASS | FR-010 resolved; all 18 FRs mapped below |

These are **planning/design gates**, not executed test results. No unjustified violations. Existing resolver multi-match ambiguity and unaudited runtime behavior are not claimed fixed.

## Applied Guidelines and Decisions

Repository `.github/copilot-instructions.md`, `.specify/memory/constitution.md` and `.specify/templates/plan-template.md` govern. This is an in-stack feature, not a framework-to-framework migration, so migration transformation guidelines do not apply. The repository-specific speckit.plan phase boundary takes precedence over a generic planning skill's task decomposition: no tasks.md or inline execution-task checklist is generated.

1. **Exact category contents:** Home/brand; Trips (New Trip primary, Trips, Shared, Favorites); Account (identity, Profile, Inbox, Notifications, Sign out / visitor Sign in); Help (FAQ, About); authorized Appearance (existing ThemeSelector). No account dropdown or extra data/widgets.
2. **Collapse/mobile:** 992px breakpoint; expanded desktop 17.5rem viewport-height scrollable sidebar; collapsed 3rem reopen rail; narrow closed rail and modal overlay drawer. Local mounted-island state only. Focus/inertness/viewport cleanup and reduced motion are explicit in the navigation contract.
3. **Static/interactive ownership:** MainLayout stays static. NavMenu owns interactive visibility; a scoped disposable module handles focus only where browser interop is necessary. Do not let Bootstrap Offcanvas JS and Blazor both own classes/state. Progressive semantic disclosure keeps pre-attachment navigation usable.
4. **Home/New Trip:** Preserve the existing home visitor sign-in CTA; add prominent signed-in sidebar New Trip using the existing create URL helper. Do not create a new workflow or expose authenticated creation to visitors.
5. **Owned/shared filtering:** GET scope optional/default accessible; Trips explicitly owned and Shared explicitly shared. Preserve stable-ID-or-email membership matching, exclude owner in SQL, deduplicate before pagination, count items once and retain total for an out-of-range page. Detail/mutation authorization is unchanged.
6. **Breadcrumbs first on right:** Keep page-owned full trails before loading/error/header/form content; no new global toolbar above Body. Shared adds Home > Shared. Existing detail/entry trails stay canonical Home > Trips > …, including arrival from Shared. Real anchors and safe return-path validation remain.
7. **Nonstandard layouts:** Dedicated PrintLayout remains chrome-free; print media suppresses new chrome/offsets and fixed chat launcher. Error/NotFound/auth fallback keep normal shell, without invented breadcrumb hierarchy. No wrapping of identity endpoints/documents.

## Project Structure

### Documentation (this feature)

```text
specs/032-left-sidebar-navigation/
├── spec.md
├── checklists/
│   ├── requirements.md
│   └── planning-validation.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── navigation.md
│   └── trip-lists.md
└── checkpoints/spec-to-plan.yaml
```

No tasks.md or plan-to-tasks checkpoint: task decomposition is a later workflow, not evidence generated in this run.

### Source Code (implementation targets, not changes made by planning)

```text
src/TripPlanner.Contracts/Trips/
  TripContracts.cs                          # existing DTOs; proposed scope vocabulary
src/TripPlanner.Database/
  Trips/TripReadRepository.cs                # interface is colocated here; scoped overload/mapper
  Scripts/Queries/Trips/GetTripsPage.sql      # compatibility path retained
  Scripts/Queries/Trips/GetScopedTripsPage.sql # proposed scoped count/page SQL
src/TripPlanner.Api/
  Features/Trips/GetTrips/GetTripsEndpoint.cs # scope validation/orchestration
src/TripPlanner.Web/
  Components/Layout/{MainLayout,NavMenu}.razor
  Components/Layout/{MainLayout,NavMenu}.razor.css
  Components/Layout/{ThemeSelector,PrintLayout}.razor # preserve behavior
  Components/Pages/Home.razor                # preserve visitor CTA
  Components/Pages/Trips/TripsIndex.razor     # explicit owned request/copy
  Components/Pages/Shared.razor              # proposed authorized Shared route
  Components/Shared/{EntryPageShell,EntryBreadcrumb}.razor # preserve ordering
  Features/Trips/TripApiClient.cs
  Features/EntryPages/EntryPageUrls.cs        # Shared helper and safe allowlists
  wwwroot/js/sidebarNavigation.js            # proposed focused disposable module
  wwwroot/css/app.css                        # scoped chrome/print integration only
tests/
  TripPlanner.Web.Tests/{Navigation,Trips,EntryPages,Home,Theme}/
  TripPlanner.Api.Tests/Trips/
  TripPlanner.Database.Tests/Trips/
  TripPlanner.E2E.Tests/
```

**Structure Decision:** Web → Contracts/ServiceDefaults, API → Database/Contracts/ServiceDefaults, Database → Contracts. No reverse references, database calls from Web, new project or generic navigation service framework. Existing accessible-list/recent/detail/share code remains its current authority.

## Phase 0 — Research (complete)

Source tracing covered shell/nav/footer, static/island rendering, auth identity/scopes, theme lifecycle, page breadcrumbs and URL allowlists, alternate layouts, list SQL/repository/client/endpoint, sharing schema/access, and adjacent tests. One bounded read-only research agent inspected harness prerequisites/commands and skip limitations. Decisions/alternatives are in research.md; no unresolved clarification remains.

## Phase 1 — Design and Contracts (complete)

Data model and UI/API contracts specify all requested behavior without migrations or implementation bodies. The quickstart is a future runnable validation guide, not a claimed test run. Managed context is refreshed with the repository agent-context extension script; hooks are evaluated under extensions.yml.

## Phase 2 — Implementation Sequence (planning only)

### P1. Scoped trip-list read slice

FR-011, FR-014. Extend scope vocabulary and validate the additive API input. Keep default accessible and existing client/repository signatures. Implement the new scoped SQL/count-only-row mapper and focused API handling; explicit long offset arithmetic. Verify real PostgreSQL membership, owner isolation, duplicate/email matching, counts and page boundaries. Extend existing mixed-list tests without deleting their compatibility assertions. Update test doubles for any added interface members; do not weaken tests.

### P2. Owned and Shared discovery UI

FR-002, FR-007, FR-011, FR-014, FR-017. Add the authorized `/shared` page and named scoped client methods. Update TripsIndex combined-list copy/request to owned. Reuse TripCard, EntryBreadcrumb, loading/error patterns and pagination anchors; Shared has its own empty state rather than NoTripsEmptyState. Keep existing owned-list motivational content outside the sidebar. Add the Shared URL helper/allowlists. Verify request URLs, direct load/reload, browser Back, new-tab authorized detail and permission parity without inventing custom detail returnUrl consumption.

### P3. Grouped full-height shell

FR-001–FR-007, FR-010, FR-012, FR-015–FR-018. Replace actual top-nav/footer markup with the category inventory, primary New Trip and one authorized ThemeSelector. Preserve Home sign-in, identity/unread semantics, TripDataChat and error/reconnect facilities. Remove/replace only superseded shell CSS and isolate new styles; do not perform an app-wide CSS cleanup. Retain breadcrumbs first in Body and special PrintLayout behavior.

### P4. Responsive interaction and regression proof

FR-004, FR-007–FR-009, FR-012–FR-013, FR-016–FR-018. Add NavMenu interactive ownership and disposable focus/viewport module. Prove desktop width recovery, mobile open/close/Escape/Tab/Shift+Tab and navigation focus, short-height overflow, pre-attachment fallback, 360px layout, light/dark/reduced-motion, auth transition badge clearing, breadcrumb order/new tabs and print suppression. Do not infer browser correctness from bUnit markup assertions or skipped E2E cases.

Dependencies: P2 depends on P1; P3 can proceed independently of SQL except Shared destination completion; P4 depends on P2/P3 integration. No executable task list is produced.

## Requirement Mapping

| Requirement | Plan items | Planned completion evidence |
|---|---|---|
| FR-001 left vertical nav | P3 | MainLayout/NavMenu; wide browser geometry |
| FR-002 preserve destinations | P2, P3 | Category inventory and owned Trips regression tests |
| FR-003 account/auth links | P3 | Auth-aware bUnit inventory; auth/browser checks |
| FR-004 identity/unread/failure | P3, P4 | Notification success/zero/failure/stale-principal tests |
| FR-005 theme | P3 | One authorized ThemeSelector; existing preference tests |
| FR-006 remove footer | P3 | Layout markup and public/auth browser absence |
| FR-007 active destination | P2, P3, P4 | aria-current plus section-matching route tests |
| FR-008 responsive reachability | P4 | 360px and short-viewport browser checks |
| FR-009 keyboard/state/focus | P4 | bUnit semantics + real keyboard/focus browser checks |
| FR-010 exact grouping | P3 | Inventory/category assertions; no invented information |
| FR-011 preserve permissions/behavior | P1, P2 | Default API compatibility and sharing authorization regression |
| FR-012 full height | P3, P4 | Viewport-height/scroll reachability browser measurements |
| FR-013 collapse/reopen | P4 | Content-width and focus/state browser checks |
| FR-014 disjoint authorized lists | P1, P2 | Real PostgreSQL and API isolation; Shared UI empty/error/list |
| FR-015 prominent New Trip | P3 | Authorized primary anchor with existing create URL |
| FR-016 home sign-in | P3, P4 | Home anonymous test with menu closed |
| FR-017 first-right breadcrumb | P2, P3, P4 | DOM order, visual separation, entry/new-tab regressions |
| FR-018 print/document exceptions | P3, P4 | PrintLayout regression and print-media browser checks |

18/18 functional requirements mapped. Success criteria SC-001–SC-010 map to the scenario matrix in quickstart.md. [Machine-readable mapping](checkpoints/spec-to-plan.yaml).

## Complexity Tracking

No constitution exceptions. The scoped SQL count/page mapper is required to prevent duplicate membership rows and incorrect totals on empty pages; a client-side filter or changing the global default would be simpler but incorrect. Preserve the old accessible query path to bound compatibility risk.

## Validation Status

Planning artifacts and local references are checked in this run; setup and managed-context script are executed. No application implementation, build, SQL execution, browser session or tests are performed. Design gates pass; implementation/runtime gates remain pending. Existing skipped flows, ambiguous matching shares and returnUrl non-consumption are explicitly documented limitations, not hidden claims of correct behavior.
