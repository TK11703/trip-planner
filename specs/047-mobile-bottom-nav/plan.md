# Implementation Plan: Mobile Bottom Tab Bar Navigation

**Feature**: `047-mobile-bottom-nav` | **Date**: 2026-12-19 | **Spec**: [spec.md](spec.md) | **Depends on**: `032`, `035`, `036`, `039`, `045`, `046`

**Working branch**: `047-mobile-bottom-nav`, cut from `main` (which contains 046). Features are no longer stacked: this branch merges to `main` on completion and does not depend on any other open feature branch.

## Summary

Add a fixed bottom tab bar (Trips, Inbox, New Trip, Notifications, More) for signed-in users below 768px and leave the sidebar, rail, and the 768px to 991px drawer toggle exactly as they are. The bar is a new interactive island placed after `<main>` in `MainLayout`, so it follows the content in focus order. It takes its destinations, route-family logic, current path, unread count, and drawer state from one shared source: a static destination catalog plus a scoped `ShellNavigationState` that `NavMenu` publishes to. `NavMenu` now renders its groups from the same catalog, so the sidebar and the bar cannot drift. Show and hide by width is CSS only (`d-md-none` plus a scoped `display: flex`); text-field focus hides the bar with a CSS `:has()` rule, with no script. One small module, `quickNavigation.js`, measures the bar's real height (it grows when labels wrap at large text) and writes it to one custom property that content padding, the chat button, and notices derive from. The existing `sidebarNavigation.js` gains a second media query at 768px so the drawer closes across that line, and focus returns to More. No server, API, database, route, or page-content change. Decisions and rejected alternatives are in [`research.md`](research.md); the markup, layering, and hook contracts are in [`contracts/bottom-navigation.md`](contracts/bottom-navigation.md) and [`contracts/destinations-and-state.md`](contracts/destinations-and-state.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (Razor components, one small state class, one static catalog); CSS (custom properties, media queries, `:has()`, `env()`); JavaScript ES modules (one new module, one extended).

**Primary Dependencies**: Existing Blazor Web App (interactive server islands), Bootstrap 5.3.3 (vendored, unedited; `d-md-none` and `d-print-none` utilities), the 035 tokens, the existing `ActionIcon` set. No package, no new font, no new icon, no CSS preprocessor.

**Storage**: None. No schema, API, or contract change. The shell state is per-circuit and in memory.

**Testing**: xUnit and bUnit (`TripPlanner.Web.Tests`; the static CSS checks sit in the `Theme` namespace so `ui-quality.yml` runs them), Playwright and axe (`TripPlanner.E2E.Tests`, opt-in through `TRIPPLANNER_E2E_BASEURL`; signed-in cases skip without `TRIPPLANNER_E2E_STORAGESTATE`), plus the manual device matrix in the quickstart.

**Target Platform**: Evergreen browsers (`:has()` is baseline since Dec 2023; the bar still works where it is missing, see research D7); 320px and up; Azure Container Apps (static files in the existing publish output).

**Project Type**: Web application, Web project and its tests only.

**Performance Goals**: No new network request (the unread count is the sidebar's); no layout shift when the bar is hidden for the keyboard (space stays reserved); one `ResizeObserver` on one element; first paint shows the correct navigation with no script.

**Constraints**: Constitution VI-X; no raw color; no `!important`; no change to sidebar groups, labels, destinations, routes, or its 768px-and-up behavior; no `viewport-fit=cover` change (research D10); the bar never appears for visitors.

**Scale/Scope**: 4 new source files in `Features/Navigation`, 1 new component with scoped CSS, 1 new script, 1 extended script, 1 refactored component (`NavMenu`), 5 stylesheet edits, 1 DI line, 1 docs file, 1 workflow path, 1 instruction block; 9 new test files and 3 updated (plus a comment in `KeyScreens`).

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Domain, stack, Minimal API, PostgreSQL, containers | PASS | PASS | No API, SQL, or container change; Blazor components and static files only; no local-only assumption |
| VI Design tokens | PASS | PASS | Bar colors come from `--tp-nav-*`, `--tp-primary`, `--tp-on-primary`, `--tp-danger`, `--tp-on-danger`, `--tp-border`; four layout tokens are added to `tokens.css` (research D9); no raw color anywhere (`NoRawColorLiteralsTests`); forced-colors uses system color keywords only |
| VII Accessibility | PASS | PASS | Landmark "Quick navigation" distinct from "Primary navigation"; at most one navigation exposed per state; 44px targets via `--tp-target-min`; labels always visible; current state by indicator shape, weight, and `aria-current`; focus not obscured (`scroll-padding`); forced colors, reduced motion, 200% text, safe area; one contrast pair added (`--tp-primary` on `--tp-surface`, 3:1); axe scans extended to signed-in screens at 360px and 1280px |
| VIII Bootstrap usage | PASS | PASS | `d-md-none` and `d-print-none` utilities carry visibility; scoped CSS holds layout and token colors like `NavMenu.razor.css`; no vendor edit, no `!important`, no jQuery |
| IX Visual language | PASS | PASS | Border-first bar, 1px top border, no shadow; `ActionIcon` glyphs only (`menu` reused for More; no new icon, no emoji); identical in Day and Night; hidden in print |
| X Task flow and feedback | n/a | n/a | No save, discard, or confirmation flow changes; notices and dialogs keep their behavior and sit above the bar. Principle X's rule that icon-only controls carry a visible label is met: every tab has a visible label |
| Design System Constraints (new UI dependencies) | PASS | PASS | None added |
| Development Workflow (independent vertical slice) | PASS | PASS | Shell chrome only; `main` stays shippable with this feature alone; no data or route change |
| Project instructions (`.github/copilot-instructions.md`) | PASS | PASS | No endpoint or SQL; async and disposal rules followed (module-based interop, event handlers and `DotNetObjectReference` disposed); identity and authorization unchanged (the bar reads the same authentication state as the sidebar and links only to destinations the sidebar already offers); tests added for every observable change; follows `docs/design/design-system.md` |

No violation, so no amendment. Three justified additions are listed under Complexity Tracking.

## Design decisions

1. **One destination list.** A static `NavigationCatalog` (label, href, icon, route family, kind, group) feeds the sidebar loop and the bar's four link tabs. A static `RouteFamilies` is the only place that maps a path to a family. A test scans the Web project for any other `"/trips"` prefix logic.
2. **The bar is its own island, after `<main>`.** Placing it inside `NavMenu` would be simpler but puts its five tab stops before the page content (FR-031). A sibling island shares state through a scoped service, as `NotificationCountState` and `IFeedbackService` already do across islands.
3. **`NavMenu` stays the only writer.** It owns the notification request, the JS bridge, and the drawer; it publishes `CurrentPath`, `UnreadCount`, `DrawerOpen`, and `DrawerReady` to `ShellNavigationState`. The bar only reads and asks for a drawer toggle. One request, one set of rules (FR-011, SC-011).
4. **CSS decides visibility.** `d-md-none` hides the bar from 768px; `body:has(...)` rules hide it while a text field has focus or the chat panel is open; `NavMenu.razor.css` hides the hamburger and the closed sidebar below 768px when the bar is present. First paint is correct before any script runs (FR-002, SC-010).
5. **Exposure rule.** At most one navigation is exposed at a time, by `display: none` (bar at 768px and up), `visibility: hidden` (closed sidebar below 768px with the bar; bar while the chat panel covers it), and `inert` (bar while the drawer is open). Research D6 has the full state matrix.
6. **A measured height, with a CSS default.** `--tp-bottom-nav-height` defaults to `4rem` plus the safe-area inset, and `quickNavigation.js` replaces it with the measured height when labels wrap at large text. Everything else reads `--tp-bottom-nav-offset`, the same value gated to "bar present below 768px" in one rule.
7. **Layers by token.** Bar at `--tp-z-bottom-nav` (1010), above sticky headers and Leaflet controls, below the chat button, drawer, notices, and dialogs; the error banner moves from a literal `1000` to `--tp-z-banner` (1020) so it stays above the bar.
8. **Do not fix what is not asked.** The sidebar's case-sensitive `/trips` match is preserved by the shared matcher (research D2); a parity table pins current behavior.
9. **Tests prove parity, not appearance.** The same address table drives the sidebar and the bar and fails if they disagree.

## Project Structure

### Documentation (this feature)

```text
specs/047-mobile-bottom-nav/
├── spec.md
├── plan.md
├── research.md
├── quickstart.md
├── checklists/requirements.md
└── contracts/
    ├── bottom-navigation.md          # presence matrix, markup, landmarks, layers, CSS hooks, behaviors, print/forced-colors/motion
    └── destinations-and-state.md     # catalog, route families, parity table, ShellNavigationState, script contracts
```

No `data-model.md`: nothing persisted changes, and the only new state (`ShellNavigationState`) is an in-memory per-circuit object documented in `contracts/destinations-and-state.md`. No API contract: no HTTP interface changes. `tasks.md` is produced by `/speckit.tasks`.

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Features/Navigation/                      # new folder
    RouteFamily.cs                          # RouteFamily enum + RouteFamilies.Resolve / IsMatch (moved out of NavMenu)
    NavigationCatalog.cs                    # NavigationDestination, NavigationGroup, NavigationCatalog (SignedIn, Visitor, Quick)
    QuickNavigation.cs                      # QuickTab enum + CurrentTab(path): family -> tab
    ShellNavigationState.cs                 # scoped in-memory state and events
  Extensions/WebApplicationBuilderExtensions.cs   # AddScoped<ShellNavigationState>() next to NotificationCountState
  Components/Layout/
    QuickNav.razor                          # new, @rendermode InteractiveServer, nav "Quick navigation"
    QuickNav.razor.css                      # new, layout and token colors, forced-colors, reduced motion
    NavMenu.razor                           # groups rendered from the catalog; publishes state; has-quick-nav class; drawer helper
    NavMenu.razor.css                       # phone rules for the signed-in sidebar (below 768px)
    MainLayout.razor                        # <QuickNav /> after .app-shell
    MainLayout.razor.css                    # content bottom space; #blazor-error-ui z-index token
    TripDataChat.razor.css                  # activator lifted by --tp-bottom-nav-offset
    FeedbackHost.razor.css                  # host lifted by --tp-bottom-nav-offset
  wwwroot/css/tokens.css                    # --tp-z-bottom-nav, --tp-z-banner, --tp-bottom-nav-height, --tp-bottom-nav-offset
  wwwroot/css/app.css                       # "Bottom navigation (047)" section: offset gate, scroll-padding, hide on text focus, hide under chat
  wwwroot/js/quickNavigation.js             # new module: ResizeObserver -> --tp-bottom-nav-height; dispose
  wwwroot/js/sidebarNavigation.js           # 768px media query closes the drawer; focus returns to More; focus relocation on crossing
tests/
  TripPlanner.Web.Tests/Navigation/
    RouteFamilyTests.cs                     # new: address -> family table, quirks pinned
    NavigationCatalogTests.cs               # new: order, labels, hrefs, quick destinations are catalog entries
    NavigationParityTests.cs                # new: one address table drives NavMenu and QuickNav and compares them
    QuickNavRenderingTests.cs               # new: bUnit inventory, current state, badge, visitor, More, pending, inert, no extra request
    ShellNavigationStateTests.cs            # new: events, idempotence, first-writer location
    NavMenuShellStateTests.cs               # new: publishes drawer/path/count; toggle request; has-quick-nav class
    NoSecondRouteFamilyTests.cs             # new: no other route-family logic in the Web project
    ShellLandmarksTests.cs                  # updated: unique names, bar after main, DI setup
    FooterlessLayoutTests.cs                # updated: setup only (DI registration for the layout)
  TripPlanner.Web.Tests/Theme/
    BottomNavStylesTests.cs                 # new: tokens, layer order, hooks, breakpoints, print, forced colors, reduced motion
    PaletteContrastTests.cs                 # updated: + { "primary", "surface", 3.0 }
  TripPlanner.E2E.Tests/
    BottomNavigationTests.cs                # new, opt-in; signed-in cases use SignedInAppUnderTest*
    Infrastructure/KeyScreens.cs            # updated comment; signed-in list reused by the new scan test
docs/design/design-system.md                # bottom bar rules (FR-041)
.github/workflows/ui-quality.yml            # path filter adds the 047 contracts
.github/copilot-instructions.md             # SPECKIT block -> 047 plan; branching note (done in the planning step)
```

**Structure Decision**: Web project and its tests only; dependency direction unchanged. `Features/Navigation` is a new folder alongside `Features/Notifications` and `Features/Feedback`; it holds pure C# with no UI dependency so it is unit-testable.

## Requirement coverage

| Requirements | Delivered by | Checked by |
|---|---|---|
| FR-001, FR-002, FR-004 | `d-md-none` + scoped `display: flex`; render only when the authentication state says signed in | `QuickNavRenderingTests`, `BottomNavStylesTests` (breakpoint, no width script), E2E presence at 360, 767, 768, 1280 |
| FR-003, FR-004 | Same authentication state as the sidebar; no render for visitors | `QuickNavRenderingTests` (visitor), E2E signed-out at 360 |
| FR-005, FR-006 | No rule at 768px and up; `.sidebar-has-quick-nav` phone rules | `SidebarInventoryTests` and `SidebarResponsiveStateTests` unchanged and green, `NavMenuShellStateTests`, `BottomNavStylesTests`, E2E at 768, 992, 1280 |
| FR-007, FR-008, FR-009, FR-038 | `NavigationCatalog`, shared by `NavMenu` and `QuickNav` | `NavigationCatalogTests`, `NavigationParityTests`, `NoSecondRouteFamilyTests` |
| FR-010 | `.quick-nav-primary` styling; `QuickNavigation.CurrentTab` never returns New Trip | `QuickNavRenderingTests`, E2E |
| FR-011, FR-012, FR-037 | Unread count read from `ShellNavigationState`; no request from the bar | `QuickNavRenderingTests` (cap, zero, failure, name, one request) |
| FR-013, FR-014, FR-015 | More button, drawer toggle request, `sidebarNavigation.js` focus target | `QuickNavRenderingTests`, `NavMenuShellStateTests`, E2E (open, dismiss, focus return) |
| FR-016, FR-017, FR-018, FR-019 | `RouteFamilies` + `QuickNavigation.CurrentTab`; `aria-current`; indicator CSS | `RouteFamilyTests`, `NavigationParityTests`, E2E states |
| FR-020, FR-021 | Tab CSS (content-based widths, wrap), `--tp-target-min` | `BottomNavStylesTests`, E2E at 320, 360, 390, 412, 767 and 200% text |
| FR-022, FR-023 | `env(safe-area-inset-bottom)`; `--tp-bottom-nav-height` and `-offset`; `quickNavigation.js` | `BottomNavStylesTests`, E2E last element above bar |
| FR-024, FR-025, FR-026 | Layer tokens; lifted chat button and notices; `inert` and `:has` rules | `BottomNavStylesTests` (order), E2E stacking, `QuickNavRenderingTests` (inert) |
| FR-027 | CSS `:has()` hide on text focus; reserved space unchanged | `BottomNavStylesTests`, E2E focus and flicker check |
| FR-028 | `d-print-none` | `BottomNavStylesTests`, E2E print emulation |
| FR-029, FR-030 | Second media query in `sidebarNavigation.js`; pending More; hidden drawer list on first paint | E2E crossing 768 twenty times, E2E with the Blazor script blocked |
| FR-031, FR-032 | `nav` named "Quick navigation", after `<main>`; exposure matrix | `ShellLandmarksTests`, E2E `GetByRole` per width |
| FR-033, FR-034, FR-035, FR-036 | Tokens only; contrast pair; global focus ring; forced-colors and reduced-motion blocks | `NoRawColorLiteralsTests`, `PaletteContrastTests`, `BottomNavStylesTests`, E2E axe in both themes, forced-colors and reduced-motion cases |
| FR-039, FR-040 | The test plan below | n/a |
| FR-041 | `design-system.md` section | Review; links resolve |

## Implementation outline (input to `/speckit.tasks`)

Order matters where noted.

1. **Catalog and families** (no UI change yet): add `RouteFamily.cs`, `NavigationCatalog.cs`, `QuickNavigation.cs`; write `RouteFamilyTests`, `NavigationCatalogTests`, `NoSecondRouteFamilyTests`. The family table reproduces today's `NavMenu.IsCurrent` exactly, including the case-sensitive `/trips` match.
2. **Refactor `NavMenu` onto the catalog**: render the groups with a loop (Notifications and New Trip keep their special markup via the catalog `Kind`), replace the private enum and `IsCurrent` with `RouteFamilies`. `SidebarInventoryTests`, `SidebarResponsiveStateTests`, `ShellLandmarksTests` (visitor), and the E2E sidebar tests must pass unchanged. Needs step 1.
3. **Shared state**: add `ShellNavigationState`, register it, and let `NavMenu` publish `CurrentPath`, `UnreadCount`, `DrawerOpen` (through one `SetDrawerOpen` helper used at every `_drawerOpen` change), and `DrawerReady` (inside `OnViewportChanged`, so `_isNarrow` is known); handle `DrawerToggleRequested`. `NavMenu` reads the service with `GetService` as it does for `NotificationCountState`, so its existing tests need no registration. Add `.sidebar-has-quick-nav` to `RootClass`. Needs step 2.
4. **Scripts**: extend `sidebarNavigation.js` (768px query, focus target, focus relocation); add `quickNavigation.js`.
5. **Tokens and global CSS**: four tokens in `tokens.css`; the "Bottom navigation (047)" section in `app.css` (offset gate, `scroll-padding`, text-focus hide, chat-open hide); lift the chat activator and the notice host; content bottom space and banner token in `MainLayout.razor.css`; phone rules in `NavMenu.razor.css`.
6. **`QuickNav` component**: markup, scoped CSS, module interop with disposal; add `<QuickNav />` after `.app-shell` in `MainLayout`. Needs steps 3 to 5.
7. **Tests** (start with step 1, finish before step 8): the files in the Source Code tree; update `ShellLandmarksTests`, `FooterlessLayoutTests`, `PaletteContrastTests`.
8. **Docs and workflow**: `design-system.md`, `ui-quality.yml` path; the SPECKIT block is done in the planning step.
9. **Verify and hand off**: `dotnet build TripPlanner.slnx`, the Theme and Navigation tests, the full Web tests, the opt-in E2E set with a storage state, and the quickstart manual matrix including a real notched phone and an on-screen keyboard.

## Test plan

### Existing tests that change

| Test | Change | Why it is not a loosening |
|---|---|---|
| `ShellLandmarksTests.LayoutExposesOneNamedLandmarkOfEachKind` | Keep the visitor assertion (`["Primary navigation"]`). Add a signed-in case: names are exactly `["Primary navigation", "Quick navigation"]`, distinct, and `Quick navigation` is after `main` in document order. Registers `ShellNavigationState` and sets up `./js/sidebarNavigation.js` and `./js/quickNavigation.js` modules | Adds the unique-name and order assertions FR-039 asks for; the visitor expectation is unchanged |
| `ShellLandmarksTests.SkipLinkIsTheFirstFocusableElement...` and `ShellHasNoTopBar...` | Setup only (DI registration) | Assertions unchanged |
| `FooterlessLayoutTests.StandardLayoutHasNoFooter...` | Setup only (DI registration) | Assertions unchanged |
| `PaletteContrastTests` | Add `{ "primary", "surface", 3.0 }` (current-tab indicator on the bar background) | New coverage; no pair removed |
| `SidebarInventoryTests`, `SidebarResponsiveStateTests`, `ShellStylesTests`, `ShellAccessibilityTests` (E2E), `SidebarNavigationTests` (E2E), `SidebarChromeRegressionTests` (E2E), `PublicNavigationTests`, `ConditionEmulationTests` | None. They run against visitors or against `NavMenu` alone, and must stay green untouched: that is the evidence that the sidebar did not change (SC-008, SC-013) | n/a |

The two E2E tests that look up a navigation by role (`PublicNavigationTests`, `TripMapRenderingTests`) already filter by name `Primary navigation`, so they need no change. No test selects a bare `nav` on a signed-in page.

### New unit and rendering tests (xUnit, bUnit)

| Test class | Cases |
|---|---|
| `RouteFamilyTests` | Theory over the parity addresses: `Resolve(path)` result; trailing slash, query-free path, `/Trips` (none) versus `/Trips/abc` (Trips) pinned as current behavior; `/profile/x` none; Home only at `/` |
| `NavigationCatalogTests` | Signed-in groups `Plan, Review, Help, Account` with the current item order; visitor groups `Explore, Help, Account`; the four quick destinations are the same instances as the catalog entries; New Trip href equals `EntryPageUrls.TripCreate("/trips")`; unique ids; icons exist in `ActionIcon` |
| `NavigationParityTests` | For every address in the shared table: render `NavMenu` and `QuickNav` signed in, drive the location, and assert the bar's current tab equals the tab mapped from the sidebar's single active item (or More for no-tab families, none for no family), and that at most one tab has `aria-current` |
| `QuickNavRenderingTests` | Five tabs in order with labels `Trips, Inbox, New Trip, Notifications, More` and the sidebar's hrefs; icons `trip, inbox, add, notification, menu`; `nav` named "Quick navigation" with `d-md-none d-print-none`; New Trip is `quick-nav-primary` and never current; Trips current on `/trips/new`; More has `aria-current="true"` on Favorites, FAQ, About, Profile, Currency; no tab current on Home, `/shared`, not found; badge `99+` cap, absent at zero and on failure, accessible name `Notifications 99+ total`; visitor renders nothing and makes no count request; one count request in total when `NavMenu` and `QuickNav` render together; More has `aria-expanded` and `aria-controls="sidebar-content"`, name "More"; More is `aria-disabled` until `DrawerReady`, a click then does nothing, and after ready it requests a toggle; the bar is `inert` while `DrawerOpen`; label text is contained in each accessible name; badge updates when the count changes without a new request |
| `ShellNavigationStateTests` | `Changed` fires only on a real change; `InitializeLocation` first writer wins; `SetPath` updates; toggle request event; handlers can unsubscribe |
| `NavMenuShellStateTests` | `NavMenu` publishes path (including `OnBrowserLocationChanged`), count, `DrawerReady` after `OnViewportChanged`, and `DrawerOpen` only when narrow and open; a toggle request opens the drawer when narrow and is ignored when not; `sidebar-has-quick-nav` appears when signed in and not for visitors; unsubscribes and resets on dispose |
| `NoSecondRouteFamilyTests` | Scans `Components/**/*.razor` and `Features/**/*.cs` (except `RouteFamily.cs` and `NavigationCatalog.cs`) for `"/trips/"`-style prefix tests against a current path, and fails with the file and line; a sample string proves the scan flags a violation |

### Static CSS and script tests (`Theme` namespace, run by `ui-quality.yml`)

`BottomNavStylesTests` follows `ShellStylesTests` and `TripSurfaceStylesTests` (read the files, assert structure):

- Tokens: `tokens.css` declares `--tp-z-bottom-nav`, `--tp-z-banner`, `--tp-bottom-nav-height`, `--tp-bottom-nav-offset`; parsed layer order is `topbar < sidebar < bottom-nav < banner < drawer < toast`, and the chat activator literal (1040) and panel (1045) are above the bar and below the drawer.
- Presence: `QuickNav.razor` has `d-md-none` and `d-print-none`; no `window.innerWidth`, `matchMedia`, or `resize` use in `quickNavigation.js` or `QuickNav.razor` (visibility is CSS only); `QuickNav.razor.css` never uses `min-width: 768px`.
- Layout: the bar uses `--tp-target-min`, `env(safe-area-inset-bottom`, `z-index: var(--tp-z-bottom-nav)`, `position: fixed`, and `flex-wrap: wrap`; no fixed pixel height; no `!important`.
- Colors: only `var(--tp-nav-*)`, `--tp-primary`, `--tp-on-primary`, `--tp-danger`, `--tp-on-danger`, `--tp-border`, `--tp-focus*` (the raw-color scan already covers literals).
- Hooks: `app.css` contains the offset gate inside `@media (max-width: 767.98px)`, the `:has(` text-focus hide that lists text-like input types, `textarea`, and `contenteditable`, the chat-open hide, and `scroll-padding`; `TripDataChat.razor.css` and `FeedbackHost.razor.css` reference `--tp-bottom-nav-offset`; `MainLayout.razor.css` uses `var(--tp-z-banner)` and the offset in `.app-content`; `NavMenu.razor.css` phone rules are scoped to `.sidebar-has-quick-nav` and sit inside `max-width: 767.98px`, and the 991.98px rules are unchanged.
- Conditions: `QuickNav.razor.css` has a `forced-colors: active` block and a `prefers-reduced-motion: no-preference` block around every transition; `d-print-none` is present.
- Script: `sidebarNavigation.js` declares the 767.98px query and removes its listener in `dispose`; `quickNavigation.js` exports `observe` and `dispose` and disconnects the observer.
- Contract sync: every token named in `contracts/bottom-navigation.md` section 6 exists in `tokens.css` with the documented value.

### E2E tests (`BottomNavigationTests`, opt-in)

Convention (as in `InboxReviewFlowTests`): signed-in cases use `[SignedInAppUnderTestFact]` and `[SignedInAppUnderTestTheory]` and open pages with `NewSignedInPageAsync`, so they skip without `TRIPPLANNER_E2E_STORAGESTATE`; signed-out cases use `[AppUnderTestFact]` and need only the base URL.

| Case | Viewports | Auth |
|---|---|---|
| Visitor sees no bar and keeps the hamburger and the public drawer | 360 | out |
| Bar present and the hamburger and closed sidebar not exposed | 360, 767 | in |
| Bar absent (`display: none`, not in the accessibility tree) and sidebar as today | 768, 992, 1280 | in |
| Five tabs in order; each at least 44 by 44; no horizontal scroll; labels not clipped | 320, 360, 390, 412, 767 | in |
| Current tab per address (`/trips`, `/trips/new`, a trip, `/inbox/drafts`, `/notifications`, `/favorites`, `/faq`, `/profile`, `/`) in both themes, with a non-color indicator | 360 | in |
| One tap each on Trips, Inbox, New Trip, Notifications reaches the sidebar's address | 360 | in |
| More opens the drawer with the sidebar's items in the same groups; main and bar inert; Escape, backdrop, Close, and choosing a destination dismiss it; focus returns to More (not the hidden hamburger) | 360 | in |
| Hide on text focus: bar hidden when a text field has focus, visible for a button or select, no hidden frame when focus moves between two fields (a `requestAnimationFrame` sampler), reserved bottom space unchanged | 360 | in |
| Bottom space: last element of a long page ends above the bar; `scroll-padding` keeps a focused field above it | 360 | in |
| Chat button, feedback host, and error banner above the bar; chat panel and drawer cover and hide it; a native dialog covers it | 360 | in |
| Crossing 768 twenty times (drawer open and closed, three pages): correct navigation each time, no stuck drawer, no inert page, current mark kept, no `pageerror` | 700 to 800 | in |
| First paint with `**/_framework/blazor.web.js` aborted: bar visible, More `aria-disabled`, sidebar list not visible at 360; bar not visible at 1280 | 360, 1280 | in |
| Landmarks per width through `GetByRole(Navigation)`: "Quick navigation" at 360, "Primary navigation" at 1280, neither bar nor sidebar nav at 800 with the drawer closed | 360, 800, 1280 | in |
| Print emulation hides the bar; forced colors keeps the current tab and focus ring visible; reduced motion gives zero transition time; 200% text keeps labels visible and the page scrolls above the bar | 360 | in |
| axe scan of Trips, New trip, Inbox, Notifications, Favorites, Profile in both themes, no new exclusions | 360, 1280 | in |

The shared signed-in screen list in `KeyScreens` is reused, so signed-in coverage is listed in one place.

## Risks

- **Interactive islands replace prerendered DOM.** The bar and the sidebar are separate islands; the bar's `inert` state is Blazor-driven (an attribute), not set from a cached element in script, so it survives the replacement. The bar is looked up lazily in `sidebarNavigation.js` (only for focus return), never cached at init.
- **`:has()` support.** Missing in very old browsers; the bar then stays above the keyboard (cosmetic) and nothing breaks (research D7).
- **Safe-area inset is zero in browser mode.** Without `viewport-fit=cover` the browser already keeps content out of the system area; `env()` takes effect in standalone and installed use. Adding `viewport-fit=cover` would change the whole shell and is out of scope (research D10, open question 1).
- **Dropdown menus near the bottom edge.** Bootstrap dropdowns sit at 1000 and the bar at 1010, so a menu that opens upward from a control just above the bar can be partly covered. The trip page menus are near the top, so this is expected to be rare; the quickstart checks it, and the contingency is a bridge-level dropdown layer above the bar (research D9).
- **First-paint drawer flash today.** Below 992px the drawer list is visible until the script attaches (`.sidebar-responsive-ready` gates the hide). With the bar present, the new `visibility: hidden` on the closed sidebar below 768px removes that flash for signed-in phones; 768px to 991px keep today's behavior (spec Assumptions).
- **Race at attach.** More is `aria-disabled` until `NavMenu` has received its first viewport callback, so a tap cannot reach a drawer that does not yet know it is narrow.
- **Text-size growth.** At 200% text the tabs wrap to a second row; the measured height keeps content and the lifted chat button and notices in step. If `ResizeObserver` were missing, the default height is used and a large-text overlap is possible but not data-losing.
- **Sidebar refactor.** Rendering the groups from the catalog touches the sidebar's markup. The unchanged sidebar tests are the guard, and the loop reproduces each link's classes, `aria-label`, `title`, and the rail-only Notifications name exactly.
- **Duplicate destinations in the DOM.** Trips, Inbox, New Trip, and Notifications exist in both the bar and the drawer. Only one navigation is exposed at a time, so there is no duplicate landmark content for assistive technology.
- **Test double registration.** Any test that renders `MainLayout` needs `ShellNavigationState` registered; the updated tests do it, and `NavMenu` alone does not need it.

## Complexity Tracking

| Addition | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| `ShellNavigationState` (new scoped service) | The bar is a separate island (focus order) but must show the sidebar's path, unread count, and drawer state without a second request (FR-011, FR-017, SC-011) | A second count request breaks SC-011; putting the bar inside `NavMenu` puts it before the content in tab order (FR-031); duplicating route logic breaks FR-009 |
| `quickNavigation.js` (new module with a `ResizeObserver`) | FR-023 asks for the bar's real height including larger text, and CSS cannot read its own element's height | A fixed height token undercounts when labels wrap at 200% text; an in-flow sticky bar leaves extra scroll on short pages; a dock container would re-parent the chat button and notices (research D8). The CSS default keeps the feature working without the script |
| `NavMenu` markup refactor onto the catalog | FR-009 and FR-038 require one destination list | Leaving the sidebar hard-coded keeps two lists, which is the drift the spec forbids; the unchanged sidebar tests guard the refactor |

## Open questions

See the end of [`research.md`](research.md) (Open questions). None blocks planning; each has a default.
