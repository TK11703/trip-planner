# Trip Planner

Modern trip planning web app built on .NET 10, Blazor Web App (server interactivity),
Minimal APIs, PostgreSQL + Dapper, .NET Aspire orchestration, and Azure Entra (OIDC).

## Tech stack

- **.NET 10 / C# 13**
- **Blazor Web App** (server interactivity) + Bootstrap 5.3, vanilla JS only
- **Minimal APIs** with vertical-slice features
- **PostgreSQL + Dapper** (no Entity Framework). SQL lives in
  `src/TripPlanner.Database/Scripts/`.
- **Aspire AppHost + ServiceDefaults**
- **Microsoft.Identity.Web** for Azure Entra OIDC (web) and JWT bearer (API)
- **fullcalendar.io 6.x** for the trip timeline view
- **xUnit / bUnit / Testcontainers / Playwright** for tests

## Solution layout

```
src/
  TripPlanner.AppHost/          # Aspire AppHost — composes Postgres + API + Web
  TripPlanner.ServiceDefaults/  # Shared OTel / health / service discovery
  TripPlanner.Web/              # Blazor Web App (UI + OIDC)
  TripPlanner.Api/              # Minimal API (JWT bearer)
  TripPlanner.Contracts/        # DTOs / errors / validation shared by Web + API
  TripPlanner.Database/         # Dapper repositories + .sql scripts
tests/
  TripPlanner.Api.Tests/        # API endpoint, validator, security tests
  TripPlanner.Database.Tests/   # SQL + repository tests (Testcontainers)
  TripPlanner.Web.Tests/        # bUnit component tests
  TripPlanner.E2E.Tests/        # Playwright end-to-end (run against AppHost)
```

## Page headers

About and FAQ use the shared breadcrumb navigation above their page headers,
with a Home link and the current page marked for assistive technology.

The Trips listing includes a Home > Trips breadcrumb and lists owned and shared
trips by start date descending, newest first, across all pages. Trips with the same
start date use a stable trip-ID tie-breaker.

Trips, Profile, Favorites, Notifications, and Inbox (review and history) use the
same responsive, icon-led title banner as trip details. Trips keeps its New trip
action in the banner. The shared Aurora header uses a deep teal gradient,
a circular page icon, larger light-colored titles, and muted subtitles.
Header actions use pale mint for the primary action, translucent secondary
controls, and a distinct rose delete icon, with visible keyboard focus and
44-pixel minimum targets. The same header works in light and dark themes, wraps
actions on small screens, and respects forced-colors accessibility settings.
Notifications and Inbox keep their refresh and related
actions there. Notifications and Inbox use icon-only action controls with
explanatory hover titles and screen-reader labels. Existing page descriptions,
forms, and favorites actions remain available.
When Notifications is empty, the caught-up message appears in a green success
alert with a checked-box icon.
Emailed-trip-item notifications show the source email's subject beneath the message,
including existing notifications whose source email is still available. Subjects
are visible only to the email's owner; blank or unavailable subjects are omitted.
The Profile page's three notification preference groups share one row on medium
and larger screens and stack vertically on smaller screens.
Successful profile saves show a check icon before the confirmation message, which
automatically disappears after 10 seconds. Saving again restarts the countdown.
Profile also lets each user save or clear a default color for Activity,
Reservation, Event, and Reminder. Color dropdowns show a swatch beside the selected
value and every option, using the same palette as trip items. New items and explicit type changes select that
user's preferred color, or the first palette color (slate) when no preference is
saved. Users can still choose another color for any item. Opening an existing item
preserves its saved color. Defaults belong to the signed-in user, including when
editing shared trips, and do not recolor existing items.
Confirming an emailed item also uses the confirming user's preferred color for
the resulting item type.
Travel interests, home airport, preferred travel style, and accessibility notes
are no longer collected or returned by the profile API. Migration
[025_remove_unused_profile_fields.sql](src/TripPlanner.Database/Scripts/Schema/025_remove_unused_profile_fields.sql)
drops those columns and their saved values, along with their unused personalization
timestamp. Identity, timezone, map, notification, and item color preferences remain.
The draft edit form starts with the Trip selector, before the booking-outcome
picker, and keeps visible Save and Cancel labels with matching action icons and
explanatory hover titles.
Its Start and Start timezone fields share a responsive row, followed by End and
End timezone in a second row, grouped in a Schedule card matching Edit leg;
each pair stacks on smaller screens.
When an itinerary-item draft has a selected trip leg, the Schedule card shows the
same blue date-range notice as Edit trip item, including the leg name and allowed
window in the draft's start timezone.
Draft edit also uses the same icon-and-label travel-mode radio picker and
consistent field spacing as Edit leg.
Both draft outcomes label the title field Name. Itinerary drafts put Name before
Type and show the selected type's icon, matching Edit itinerary item. Leg drafts
offer Travel and Stay before the travel-mode picker; mode, route, and travel cost
are shown and validated only for Travel. Switching type keeps
entered travel details for switching back, but confirming a Stay never creates a
travel route. The choice persists across saves using migration
[023_draft_leg_kind.sql](src/TripPlanner.Database/Scripts/Schema/023_draft_leg_kind.sql);
drafts without a saved choice retain their previous route-based classification.
Its footer has Save and outline Cancel on the left and an outline red Delete
action on the right. Deleting requires confirmation and discards the draft
without adding it to a trip; failures leave the form open for retry.
For itinerary-item drafts, optional Estimated cost follows Confirmation/Reservation
Code. Estimates are stored separately from leg travel costs and carried into the
itinerary item on confirmation. Blank means unknown; zero is an explicit zero
estimate. Estimates must be non-negative, at most 9,999,999,999.99, and have no more
than two decimal places. Existing drafts start without an estimate; database
migration [022_draft_estimated_cost.sql](src/TripPlanner.Database/Scripts/Schema/022_draft_estimated_cost.sql)
adds the nullable draft amount.

## Itinerary tables

The Overview tab presents travel legs as a vertical timeline with large,
theme-aware travel-mode or stay icons on the left. Each icon connects through a
central timeline dot to the leg's details on the right, with an accent border
beneath the details. Names, dates/timezones, and routes stay grouped together;
icon sizes and spacing adapt on mobile. Routes, chronological ordering, and permission-aware
edit links are unchanged. The Details tab's table and day timeline are unaffected.

Trip pages open on **Overview**, with Latest Trip Updates in a full-width card above
the travel legs and Sharing panel. The feed presents newest-first, bounded pages of
trip audit, leg, itinerary-item, sharing, and Note activity; links are shown only
for subjects that still exist in the same trip. Owners and collaborators can add
trip-specific Notes from the fixed composer without changing itinerary data. The
entry list scrolls independently when needed, while the composer remains available.
The former Legs and Travel Items widgets and estimated-total widget are not shown
on Overview; itinerary costs remain available in the other trip views.

The travel date range appears as a subtitle beneath the trip title on all tabs,
without a separate dates widget. Chronological travel legs occupy the left column,
with Sharing in the right column. Sharing keeps a small share icon in its heading;
owners manage access through the title-bar Share action.
Owners and collaborators can
select a leg to open its edit page and return to Overview afterward; viewers see
read-only leg names. Overview legs use compact spacing and labeled travel-mode
icons instead of text badges, with a map pin for stays. Owners and collaborators can
add legs from this tab. The title bar keeps the permitted edit, delete, print,
and sharing actions together as icon-only controls with accessible labels and
descriptive hover titles.

**Details** contains the Table/Timeline selector and itinerary controls. Table
view groups each leg into a Bootstrap accordion item, with a compact header row containing
the leg name, muted travel details, an accessible icon-only Add item action, identical fixed
column widths, and a separate Unassigned table. Leg headers sit above the column
headings, and their actions stay visible at narrow widths. Horizontal scrolling stays within the
itinerary on smaller screens. Item-capable legs start open and can be toggled independently;
legs that cannot contain items display only a static header, without a table,
empty-items message, or collapse controls.
Leg headers begin with a travel-mode icon (a map pin for stays) and the leg title,
without visible mode text. After the travel details, nonempty legs show an item-count
badge followed by the add-item action. Clicking the header background toggles
its accordion; leg-edit and add-item links remain separate actions. Leg links have
descriptive hover titles identifying their edit action.
Unassigned-item warnings appear only in Details, not Overview. In table view the
Unassigned header and its item rows use warning colors, and each unassigned item
has a labeled warning icon in place of its usual item icon.
Timeline and printable output retain their
existing layouts. Tab, format, and timeline date are preserved when returning
from an entry page; existing `?view=table` and `?view=timeline` links open Details.

**Map** displays trip locations directly in a dedicated tab, replacing the Details
tab's View map dialog. Map data is fetched on the first activation, then the map
is retained when switching tabs until the page is reloaded or another trip is opened.
Use **Refresh** in the map header to request updated locations. Trips without resolved locations
show an empty-state message. Map links and item-edit return links preserve the
selected tab, itinerary format, and date.
The shared page shell includes Leaflet's stylesheet so enhanced navigation keeps
retained maps styled and contained; map data and JavaScript still load on demand.
Map interop uses the module's content-fingerprinted asset URL so browser-cached
JavaScript stays in step with the application. A map rendering or reactivation
failure is logged and shown inside the map panel with a Refresh action.
The map observes its canvas size in the browser, so returning to a hidden map tab
updates its layout without another data request or a tab-switch interop call.

The trip details table and printable itinerary display each item's type as its
associated icon immediately before the item title, with no separate Type column.
Icons include an accessible type name (for example, Reservation or Activity) and
a hover title rather than visible type text.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/products/docker-desktop/) (Aspire Postgres container + Testcontainers)
- An Azure Entra (Entra ID / formerly Azure AD) tenant for end-to-end auth

## Configure Azure Entra

Both the Web and API need values for:

- `AzureEntra:Instance` (default `https://login.microsoftonline.com/`)
- `AzureEntra:TenantId`
- `AzureEntra:ClientId` (separate app registrations for Web and API are recommended)
- API additionally needs `AzureEntra:Audience` (or `ClientId` reused) for token validation
- Web additionally needs `AzureEntra:Domain` and callback paths (defaults provided)

Use `.env.example` as a template and place real values in user secrets:

```powershell
dotnet user-secrets --project src/TripPlanner.Web set "AzureEntra:TenantId"  "<your-tenant-guid>"
dotnet user-secrets --project src/TripPlanner.Web set "AzureEntra:ClientId"  "<web-app-client-id>"
dotnet user-secrets --project src/TripPlanner.Api set "AzureEntra:TenantId"  "<your-tenant-guid>"
dotnet user-secrets --project src/TripPlanner.Api set "AzureEntra:ClientId"  "<api-app-client-id>"
```

## Run locally

```powershell
# 1. Set Aspire Postgres parameters (one-time)
dotnet user-secrets --project src/TripPlanner.AppHost set "Parameters:postgres-user"     "tripplanner"
dotnet user-secrets --project src/TripPlanner.AppHost set "Parameters:postgres-password" "<choose-a-password>"

# 2. Restore + build
dotnet build TripPlanner.slnx

# 3. Run the Aspire AppHost (provisions Postgres, starts API + Web)
dotnet run --project src/TripPlanner.AppHost
```

The Aspire dashboard prints the URLs for the Web app and API.

### VS Code debugging and Hot Reload

Install the **Aspire** (`microsoft-aspire.aspire-vscode`) and **C# Dev Kit**
(`ms-dotnettools.csdevkit`) extensions. In VS Code **User** settings, enable
**C# > Experimental > Debug: Hot Reload**
(`csharp.experimental.debug.hotReload`) and leave
**C# > Debug: Hot Reload On Save** (`csharp.debug.hotReloadOnSave`) enabled.
These are machine-scoped settings, not workspace settings.

Select **Aspire AppHost (https)** in Run and Debug and press **F5**. The native
Aspire debugger builds and starts the AppHost, attaches debuggers to the API and
Web project resources, and opens the dashboard. **Aspire AppHost (http)** uses the
same workflow with the AppHost's HTTP profile.

Save supported C# or Razor edits to apply Hot Reload, or use the debugger's
**Hot Reload** action (**Ctrl+Shift+Enter** on Windows). Check **Output > .NET
Hot Reload** for results. Not all edits can be hot reloaded; restart the affected
resource, or stop and press F5 again for startup or AppHost composition changes.
Blazor UI changes may require a browser refresh.

Both F5 profiles also start **watch (CSS only)**. It watches the Web project's
`Components/**/*.razor.css` and `wwwroot/**/*.css` files and runs only the
`BundleScopedCssFiles` build target on CSS changes. It does not compile C#,
restart application processes, or interfere with debugger-managed Razor/C# Hot
Reload. Watcher build errors appear in its task terminal and the Problems panel.

After saving CSS, refresh the browser to load the updated styles (**Ctrl+F5**
if the browser still has cached CSS). This task rebuilds styles; it does not
automatically refresh the browser.

The watcher stays running between debug sessions and is reused by subsequent F5
launches. To stop it, use **Tasks: Terminate Task** and select **watch (CSS only)**;
the next F5 launch starts it again. To start it for an already-running app, use
**Tasks: Run Task > watch (CSS only)**.

Do not run the separate **watch (Aspire hot reload)** task at the same time as
the F5 session; it is an alternative terminal-based workflow.

## Database

Schema scripts in `src/TripPlanner.Database/Scripts/Schema/` are applied on startup
in Development by `DatabaseInitializer`. In hosted environments they are applied on
API startup when `RunDatabaseMigrations=true` (set on the deployed API container app).
All data access uses `owner_user_id` (Entra `oid`) for
isolation — the owner ID is taken from the authenticated principal and never from
the request payload.

## Tests

```powershell
dotnet test TripPlanner.slnx
```

- Pure unit tests (validators, SQL provider, public Razor pages) run anywhere.
- Database integration tests are gated `[Trait("Category","DatabaseIntegration")]`
  and skipped unless Docker is available — the suite uses Testcontainers to spin
  up an ephemeral PostgreSQL 16 instance and apply all schema scripts.
- Playwright E2E tests are skipped by default; they require the AppHost to be
  running and Playwright browsers installed via `playwright install`.
- Theme and design-token checks run on every UI pull request; see the
  [design-system guide](docs/design/design-system.md) for tokens, themes, and the browser
  accessibility suite.

## Deployment

Infrastructure lives in [`infra/`](infra) as modular Bicep and is driven by the
**Azure Developer CLI** through [`azure.yaml`](azure.yaml). The same Bicep is applied
identically by an operator and by CI, so a local `azd provision --preview` genuinely
previews what the pipeline will do.

### Operator flow

```powershell
azd auth login
azd env new trip-planner                   # or: azd env select trip-planner
azd env set AZURE_LOCATION eastus2

# 1. Readiness — fails the release before anything is touched in Azure
./scripts/deployment-readiness.ps1 -ReleaseId (git rev-parse HEAD)

# 2. Preview — review for unexpected destructive change
azd provision --preview

# 3. Deploy (requires explicit approval)
azd up

# 4. Verify — an unverified release is treated as a failed release
./scripts/deployment-verify.ps1 -ReleaseId (git rev-parse HEAD)
```

Both scripts write a sanitized JSON report to `artifacts/deployment-evidence/`,
validated against the contracts in
[specs/026-azure-deployment-readiness/contracts](specs/026-azure-deployment-readiness/contracts),
and exit non-zero when the release should not proceed.

- **[Readiness](scripts/deployment-readiness.ps1)** — pre-deployment gate: Azure context,
  provider registration, quota, Entra configuration, secrets, and database restore window.
- **[Verification](scripts/deployment-verify.ps1)** — post-deployment gate: secure
  reachability, liveness, readiness, sign-in, authenticated API access, cross-user data
  isolation, the core trip workflow, and persistence across a restart.
- **[Production runbook](docs/operations/production-runbook.md)** — Entra registration,
  rollback, secret rotation, data restoration, identity correction, and authorization
  ownership.

### CI/CD

[`.github/workflows/deploy.yml`](.github/workflows/deploy.yml):

- **Pull requests** run build + test only (required status check — no deploy).
- **Push to `main`** builds and tests, publishes the `trip-planner-web` and
  `trip-planner-api` images to the **shared** ACR (`acracccommon` in `rg-common`) tagged
  with the **commit SHA** (never `latest`), runs the readiness gate, waits for
  **manual approval** on the `production` environment, runs `azd provision`, then runs the
  verification gate and uploads its report.
- **Manual dispatch** with a `rollback_sha` input repoints the container apps at a
  previously deployed image. Schema migrations are forward-only — see the runbook.

Hosting is cheap by design: `web` and `api` run on **Container Apps Consumption** with
`minReplicas: 0`, which keeps their combined consumption inside the Container Apps free
grant; images live in a **shared** ACR used by other apps, so it adds no project cost; telemetry goes to the **managed Aspire dashboard**
(no extra compute); Log Analytics is capped at 1 GB/day. The **Azure Database for
PostgreSQL Flexible Server** (Burstable `Standard_B1ms`) is the only always-on cost,
at **≈ $24/month**. The full line-item breakdown is generated locally into
`.azure/deployment-plan.md`, which is not committed because it carries subscription
identifiers.

### Required GitHub configuration

Cloud auth uses **OIDC** (no stored credentials). Configure once (see
[specs/012-cicd-container-deploy/quickstart.md](specs/012-cicd-container-deploy/quickstart.md)):

- **Variables**: `AZURE_ENV_NAME`, `AZURE_LOCATION`, `AZURE_BUDGET_AMOUNT`,
  `AZURE_BUDGET_CONTACT`, `AZURE_DEPLOYER_PRINCIPAL_NAME`. `AZURE_ENV_NAME` seeds every
  resource name and the `rg-<env-name>` resource group, so changing it repoints the
  whole deployment. Optional: `AZURE_CONTAINER_REGISTRY_NAME` and
  `AZURE_CONTAINER_REGISTRY_RESOURCE_GROUP` override the shared registry (defaults
  `acracccommon` / `rg-common`).
- **Secrets**: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`,
  `POSTGRES_PASSWORD`, `AZURE_ENTRA_WEB_CLIENT_ID`, `AZURE_ENTRA_API_CLIENT_ID`.
- A GitHub **`production` environment** (federated credential subjects for `main` and the
  environment), plus an Entra app registration granted `Contributor` +
  `User Access Administrator` on the target scope, and on `rg-common` (to push images and
  grant AcrPull on the shared registry).

Runtime secrets are never passed to containers as literals — every one is a **Key Vault
reference resolved by a user-assigned managed identity**, so rotation needs no rebuild.
The API holds no database password at all: it authenticates to PostgreSQL with its managed
identity, and `POSTGRES_PASSWORD` is a bootstrap and break-glass credential only.

> **Database caveat**: the Burstable tier has **no platform HA**, so a zone failure means
> downtime. Durability is covered by **point-in-time restore over a 7-day window** — RPO is
> effectively seconds, not a nightly snapshot. Geo-redundant backup is **disabled** and can
> only be enabled by rebuilding the server, so region loss is not covered.
>
> **First-deploy step**: after the first `azd provision`, a PostgreSQL role for the API's
> managed identity must be created by hand — Bicep cannot create database roles. See
> [§2.0 of the runbook](docs/operations/production-runbook.md).

## Constitution & follow-ups

- Owner-scope enforcement: every SQL query/command filters by `@OwnerUserId`.
- Audit events for cross-user access denials and trip mutations write through
  `AuditRepository`. No tokens, passwords, or secrets are ever written to audit.
- Known follow-ups (not blocking initial scaffold):
  - `TripApiClient` (Web → API) does not yet forward the user's access token —
    needs `DelegatingHandler` that adds `Authorization: Bearer ...` from the
    server-side authentication context.
  - Upgrade transitive packages flagged by NU1902/NU1903 vulnerability warnings.
  - Wire real Testcontainers-backed integration tests into `TestApiFactory`.
