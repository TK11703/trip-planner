# Quickstart / Validation Guide

This guide is for validating the **future implementation**. Feature 032 planning does not implement the routes, scoped queries or proposed tests and does not claim these scenarios pass.

References: [navigation contract](contracts/navigation.md), [trip-list contract](contracts/trip-lists.md), [data model](data-model.md).

## Prerequisites

- .NET 10 SDK, PowerShell and a working Docker engine for Testcontainers/AppHost PostgreSQL.
- Repository restore/build prerequisites and Entra local configuration from README. Use user secrets/configuration providers; never put credentials, cookies or tokens in these artifacts.
- For signed-in browser scenarios: a configured Entra test tenant and owner, viewer, collaborator and unrelated test accounts/sessions. The current browser harness does not bootstrap authenticated sessions.
- Playwright Chromium installed after the E2E test project is built. Do not treat missing base URL or unconditional skipped signed-in placeholders as passing coverage.

## Build and focused checks

From the repository root:

```powershell
Set-Location 'C:\Users\achorpenning\source\repos\trip-planner'
dotnet restore 'C:\Users\achorpenning\source\repos\trip-planner\TripPlanner.slnx'
dotnet build 'C:\Users\achorpenning\source\repos\trip-planner\TripPlanner.slnx' --no-restore
dotnet test 'C:\Users\achorpenning\source\repos\trip-planner\tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj' --filter 'FullyQualifiedName~Navigation|FullyQualifiedName~Trips|FullyQualifiedName~EntryPages|FullyQualifiedName~Home|FullyQualifiedName~Theme'
dotnet test 'C:\Users\achorpenning\source\repos\trip-planner\tests\TripPlanner.Database.Tests\TripPlanner.Database.Tests.csproj' --filter 'FullyQualifiedName~Trips|FullyQualifiedName~TripSharing'
dotnet test 'C:\Users\achorpenning\source\repos\trip-planner\tests\TripPlanner.Api.Tests\TripPlanner.Api.Tests.csproj' --filter 'FullyQualifiedName~Trips|FullyQualifiedName~TripSharing'
```

Paths exist today; `Navigation` and the new scoped-list cases are proposed additions. A run with no matching new tests is not feature validation. Existing mixed accessible-list assertions must still run. Database/API integration checks require real PostgreSQL containers, not replacements with fake repositories. Database fixture uses pgvector PostgreSQL 16 and applies real schema scripts. Use unique test identities because the container is shared.

After focused checks, run `dotnet test 'C:\Users\achorpenning\source\repos\trip-planner\TripPlanner.slnx'` and report passed/failed/skipped counts separately. No claim of signed-in E2E proof follows from that command alone.

## Running the app and browser harness

In a separate foreground terminal:

```powershell
dotnet run --project 'C:\Users\achorpenning\source\repos\trip-planner\src\TripPlanner.AppHost'
```

Use the Web URL displayed by Aspire, not a guessed fixed port. After building E2E:

```powershell
dotnet build 'C:\Users\achorpenning\source\repos\trip-planner\tests\TripPlanner.E2E.Tests\TripPlanner.E2E.Tests.csproj'
pwsh -File 'C:\Users\achorpenning\source\repos\trip-planner\tests\TripPlanner.E2E.Tests\bin\Debug\net10.0\playwright.ps1' install chromium
# Set to the actual Web URL from Aspire; example port is not a prescribed value.
$env:TRIPPLANNER_E2E_BASEURL = 'https://localhost:<actual-web-port>'
dotnet test 'C:\Users\achorpenning\source\repos\trip-planner\tests\TripPlanner.E2E.Tests\TripPlanner.E2E.Tests.csproj' --filter 'Category=E2E'
```

The URL line contains an explicitly replaceable placeholder and is not runnable until replaced. E2EEnvironment reads `TRIPPLANNER_E2E_BASEURL`; AppUnderTest tests skip without it. BrowserFixture uses headless Chromium/fresh contexts. Add actual runnable shell cases rather than copying unconditional Fact(Skip) placeholders. Perform signed-in manual checks or supply a separately secured authenticated test session; do not add test authentication bypasses to production.

## SQL/API fixture and exact expected results

Use test-owned data on real PostgreSQL; do not modify production data.

Seed distinct principals A/B/C with claims and trips:

| Fixture | Owner / membership | Expected for A |
|---|---|---|
| O1, O2 | A owns; distinct start dates | Owned only |
| V | B owns, viewer share to A stable ID | Shared only |
| C | B owns, collaborator share to A | Shared only |
| E | B owns, email-only match with case variation to A's claim email | Shared only |
| D | B owns, two matching rows (ID and email; mixed levels), with known leg/item counts | One Shared card, correct non-multiplied counts, conservative Viewer badge |
| X | B owns, only shared to unrelated C | Neither |
| R | B owns, last matching share removed | Neither after revocation |
| S | A owns plus anomalous matching self-share seeded directly for robustness | Owned once, never Shared |

Exercise `scope=owned` and `scope=shared` through the API, not client-side filtering. Compare exact trip-ID sets and totals; each list's union of pages must match its authorized set with no duplicates. Equal start dates sort by trip_id ascending. Add more records than page size, pageSize=1, partial last page, empty first page, and an out-of-range page with a **nonzero filtered total**. Test page 2147483647/pageSize 50 without arithmetic overflow. Verify page/pageSize coercion and description cap.

Remove only one of D's matches: D must remain; remove all matching shares: D disappears. Delete a trip: it disappears. Owned entries never leak to Shared. Missing claim email must not email-match anyone. Validate collaborator-only and viewer-only metadata, and mixed metadata without treating the list badge as mutation authorization.

Unscoped/explicit accessible requests must retain the previous accessible semantics and draft-placement caller behavior. Do not apply the new scoped dedup/count promises retroactively to unaudited compatibility-query edge cases. Anonymous → 401; missing configured delegated scope → 403; unknown/empty/numeric/mixed-case/repeated scope → 400 before repository work. Request data cannot choose caller identity. Verify current detail/leg/item/metadata/share/delete permissions for owner/viewer/collaborator/stranger using existing authorization expectations; revocation after listing is enforced by the next detail/write request.

Use the existing API `PostgresApiFactory` collection for storage-dependent HTTP cases. Its test-only TestAuthHandler supports `X-Test-User`, `X-Test-Email` and `X-Test-Scope`; email-match tests should exercise claim derivation through that handler. Omission of the scope header supplies a valid default in this test harness, so use an explicit invalid/empty test scope for the 403 case. These headers are not a production authentication mechanism.

## User-facing scenario matrix

| Scenario / requirements | Procedure | Expected outcome |
|---|---|---|
| Wide inventory, SC-001, SC-002, SC-004 (FR-001–007/010/015) | At 1440×900 inspect visitor and signed-in shell; follow every contracted link | Left vertical groups, primary New Trip only signed in, exact account/help inventory, correct active state; no top nav/dropdown/footer |
| Height/collapse, SC-008 (FR-012/013) | At desktop and a short 600px-high viewport, scroll to last item; collapse/reopen | Full viewport height, every item reachable; main gains 14.5rem when desktop menu collapses; 3rem opener rail remains |
| Narrow, SC-003, SC-008 (FR-008/009/013) | 360×800 and 768×600; open/close; cross 992px while open | No shell-induced horizontal scrolling, all links reachable, drawer overlays not squeezes content, cleanup restores background/focus |
| Keyboard, SC-005 (FR-009) | Tab/Shift+Tab through drawer, Escape, backdrop and Close; then navigate by keyboard | Named/stateful controls, visible focus, modal trap only when open, dismissal returns opener focus, navigation moves to destination heading/main |
| Home sign-in, SC-009 (FR-003/016) | Anonymous Home with menu closed; follow home CTA | Home content retains Sign in link and correct existing identity route |
| Theme/identity, SC-006 (FR-004/005) | Signed-in menu light/dark, reload, unread 0/1/100+, failure and identity change | One selector, existing account persistence/first-paint behavior; no stale/anonymous badge or challenge |
| Disjoint discovery, SC-007 (FR-011/014) | A opens Trips and Shared from fixture; loading/failure/empty states | Exact owned/shared sets, page-specific copy, no “create first trip” message for empty Shared; permission parity unchanged |
| Breadcrumb first, SC-010 (FR-017) | Detail, new/edit trip, leg, item, favorite, draft and import entry routes; reload and cold load | One full page-owned breadcrumb first in right content, visually outside sidebar, before status/header/form |
| New tabs, SC-010 (FR-011/017) | Middle/modifier-click menu, card, entry and ancestor anchors | Independent authorized new tab; no onclick-only dependency or forced target; original tab intact; canonical trails preserved |
| Print/exceptions, SC-010 (FR-018) | Open authorized `/trips/{id}/print`; emulate print on standard page; inspect Error/NotFound/auth fallback | Dedicated print no chrome; standard print hides new rail/menu/backdrop/chat offsets; fallback retains normal usable shell |

Browser measurements must use bounding boxes/computed styles and document scroll width, not just class presence. Use print media emulation and keyboard APIs. Validate reduced-motion plus both light/dark focus contrast. New-tab checks must exercise browser link behavior, not assert target=_blank (none is required). A browser Back return to Shared is expected; no custom TripDetails returnUrl flow is claimed.

## Evidence to record during implementation

Record exact commands, SDK/container versions, counts including skips, fixture identities (non-sensitive), viewport/theme/auth context and failed scenarios. Do not attach auth cookies/tokens, connection strings or private trip content. Planning-only gate success is not runtime acceptance. All new/changed behavior requires implemented tests plus browser proof where layout/focus semantics matter.
