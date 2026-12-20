# Research: Mobile Bottom Tab Bar Navigation

**Feature**: `047-mobile-bottom-nav` | Source: audit of `src/TripPlanner.Web` (`NavMenu.razor` and CSS, `MainLayout.razor` and CSS, `TripDataChat`, `FeedbackHost`, `AppDialog`, `TripEditorPanel`, `sidebarNavigation.js`, `navigationGuard.js`, `tokens.css`, `app.css`, `base.css`), `tests/TripPlanner.Web.Tests` and `tests/TripPlanner.E2E.Tests`, and `docs/design` on 2026-12-19.

## Baseline (before)

| Measure | Value |
|---|---|
| Sidebar | `NavMenu.razor` is an interactive island (`@rendermode InteractiveServer`). Groups and links are hard-coded markup inside two `AuthorizeView` branches. Signed-in groups: Plan (New Trip, Trips, Favorites, Currency converter), Review (Inbox, Notifications with badge), Help (FAQ, About), Account (Profile Settings, Sign out). Visitors: Explore (Home), Help, Account (Sign in) |
| Route families | Private `RouteFamily` enum and `IsCurrent` in `NavMenu`: Home `/`; Trips `/trips` (case-sensitive) or prefix `/trips/` (case-insensitive); Favorites `/favorites` or `/favorites/`; Inbox `/inbox` or `/inbox/`; Profile, Notifications, Currency converter, FAQ, About exact and case-insensitive. The path comes from `new Uri(Navigation.Uri).AbsolutePath` or `window.location.pathname`, so query strings and fragments never reach the matcher; trailing slashes are trimmed |
| Unread count | Held in `NavMenu` (`_unreadCount`), loaded by one `GetTotalCountAsync` request per account and refreshed when `NotificationCountState.Changed` fires. Badge shows `99+` above 99; the link's hidden text reads "N total"; failure yields zero and no badge |
| Drawer | Below 992px the sidebar becomes a fixed drawer opened by `.sidebar-toggle`. State (`_isNarrow`, `_drawerOpen`, `_isExpanded`) lives in C#; `sidebarNavigation.js` owns the 991.98px media query, Escape, Tab trap, body scroll lock, and `main.inert`/`chatShell.inert` while open. Focus returns to the opener on close. `sidebar-responsive-ready` is added once the script attaches; the closed drawer is `visibility: hidden` only after that, so on first paint below 992px the drawer list is visible until the script attaches |
| Hamburger | `.sidebar-toggle` is `position: fixed` at the page heading's start below 992px, 44px |
| Layers (`tokens.css`) | `--tp-z-sticky` 900, `-topbar` 990, `-sidebar` 1000, `-drawer` 1200, `-toast` 1300. Raw values outside tokens: chat activator 1040, chat panel 1045, `#blazor-error-ui` 1000, Favorites sticky header 1010, app place lists 1000, Leaflet controls 1000 (vendor). Native `<dialog>` (`AppDialog`, `ReconnectModal`) uses `showModal()` so it is in the top layer |
| Fixed-position chrome | Chat activator: `bottom: max(1rem or .75rem, env(safe-area-inset-bottom))`, right. Notice host: `bottom: 1rem + env(safe-area-inset-bottom)`, left. Error banner: `bottom: 0`, full width. No sticky-bottom element exists in the app |
| Content bottom space | `.app-content` has `padding: 0 gutter 1.25rem`; `.app-shell` has `min-height: 100dvh` |
| Print | `app.css` hides `.sidebar-shell`, `.sidebar-backdrop`, `.trip-chat-activator`, `.d-print-none` and zeroes shell padding |
| `:has()` precedent | `body:has(.tp-print-shell)` in `app.css` |
| Icons | `ActionIcon` has `trip`, `inbox`, `add`, `notification`, `menu` (the sidebar's hamburger glyph); no ellipsis icon |
| Tests | Sidebar rendering and state: `SidebarInventoryTests`, `SidebarResponsiveStateTests`, `ShellLandmarksTests`, `FooterlessLayoutTests`, `ShellStylesTests`. E2E (visitor only): `SidebarNavigationTests`, `SidebarChromeRegressionTests`, `ShellAccessibilityTests`, `ConditionEmulationTests`, `PublicNavigationTests`. Signed-in E2E convention: `SignedInAppUnderTestFact` with `NewSignedInPageAsync` and a storage-state file |
| Viewport meta | `width=device-width, initial-scale=1.0`; no `viewport-fit=cover` |

## Decisions

### D1 - Breakpoint and visibility: Bootstrap utility plus one media query

- **Decision**: The bar is `<nav class="quick-nav d-md-none d-print-none">` with `display: flex` in its scoped CSS. `d-md-none` (Bootstrap's `md` is 768px) hides it from 768px; `d-print-none` hides it in print. The sidebar's 992px behavior is untouched, so from 768px to 991px the hamburger and drawer remain and there is no bar. Below 768px, for signed-in users only, the hamburger is `display: none` and the closed sidebar is `visibility: hidden` through `.sidebar-has-quick-nav` rules at `max-width: 767.98px`.
- **Why**: FR-001, FR-002, and FR-005 demand CSS-only visibility and no change at 768px and up. Using the utility satisfies Principle VIII; the one-sided `max-width: 767.98px` rules never match at 768px, so they cannot disturb the rail or the 768px to 991px drawer.
- **Alternatives**: A JavaScript width check (rejected: flashes the wrong navigation, violates FR-002); moving the whole shell breakpoint from 992px to 768px (rejected: changes the tablet experience, violates FR-005); a custom `@media (min-width: 768px)` hide rule (rejected: the utility already exists).

### D2 - One destination list and one route-family matcher

- **Decision**: New `Features/Navigation` folder:
  - `NavigationCatalog` with `NavigationDestination(Id, Label, Href, Icon, Family?, Kind)` and `NavigationGroup(Title, Items)`; `SignedIn` (Plan, Review, Help, Account), `Visitor` (Explore, Help, Account), and `Quick` (Trips, Inbox, New Trip, Notifications as the same instances). `Kind` is `Link`, `Primary` (New Trip), `UnreadBadge` (Notifications), or `SignIn`/`SignOut` (relative `MicrosoftIdentity/Account/...` hrefs, no family).
  - `RouteFamilies.Resolve(path)` and `IsMatch(path, family)`, moved from `NavMenu.IsCurrent` with identical rules.
  - `QuickNavigation.CurrentTab(path)`: Trips, Inbox, Notifications map to their tab; Favorites, Currency converter, FAQ, About, Profile map to More; Home and no family map to none; New Trip is never current.
  - `NavMenu` renders each group with a loop and uses `RouteFamilies.IsMatch`; the bar's four link tabs read `NavigationCatalog.Quick`.
- **Why**: FR-009 and FR-038 want one list and one matcher so a destination or family change updates both. A pure C# folder is unit-testable without a browser.
- **Preserved quirk**: the existing Trips rule is `path == "/trips"` (ordinal) but `StartsWith("/trips/", OrdinalIgnoreCase)`, so `/Trips` marks nothing while `/Trips/abc` marks Trips. Likewise `/profile/x` and `/notifications/x` mark nothing. The shared matcher keeps all of it so the sidebar is unchanged (FR-005) and the parity table pins it. Making Trips case-insensitive is a one-line fix but a behavior change to the sidebar; see Open questions.
- **Alternatives**: Copy the switch into `QuickNav` (rejected: two definitions, drifts); render the bar by querying the sidebar's DOM from script (rejected: couples to markup, needs JS for first paint); put the catalog in a Razor `@code` block (rejected: not testable alone).

### D3 - The bar is a sibling island after `<main>`; shared state through a scoped service

- **Decision**: `QuickNav.razor` (`@rendermode InteractiveServer`) is added to `MainLayout` after the `.app-shell` div, so the DOM order is skip link, sidebar, main, bar, error banner, chat, notices. A new scoped `ShellNavigationState` (registered next to `NotificationCountState`) carries `CurrentPath`, `UnreadCount`, `DrawerOpen`, `DrawerReady`, a `Changed` event, and a `DrawerToggleRequested` event. `NavMenu` is the only writer (details in D4). `QuickNav` decides signed-in from `AuthenticationStateProvider.IsAuthenticated`, the same state `AuthorizeView` reads, and subscribes to `AuthenticationStateChanged`.
- **Why**: Putting the bar inside `NavMenu` would be simplest but renders its tab stops before the page content, against FR-031; a bar that loads its own count breaks SC-011. Scoped services are shared by every island in a circuit (`IFeedbackService`, `NotificationCountState` already work this way).
- **Alternatives**: Bar inside `NavMenu` and `order` in CSS (rejected: CSS order does not change tab order); a cascading parameter from the static layout (rejected: islands do not receive cascading values from a static parent); script-only coordination through DOM events (rejected: the unread count and path live in C#).

### D4 - `NavMenu` publishes, the bar reads

- **Decision**: `NavMenu` publishes `CurrentPath` (initial value from the request or browser location, then `LocationChanged` and the JS `enhancedload` callback it already receives), `UnreadCount` (after each `RefreshUnreadCountAsync`), `DrawerOpen` (`_isNarrow && _drawerOpen`, through one `SetDrawerOpen` helper used wherever `_drawerOpen` changes), and `DrawerReady` (set inside `OnViewportChanged`, the first callback that tells it the viewport). It handles `DrawerToggleRequested` by toggling the drawer when `_isNarrow`. It reads the service with `Services.GetService<ShellNavigationState>()`, matching how it reads `NotificationCountState`, so its existing tests need no change. `QuickNav` also calls `InitializeLocation` (first writer wins) so it never renders a stale path while `NavMenu` is still starting.
- **Why**: One owner means one notification request, one set of drawer rules, and one source of truth for the current path (FR-011, FR-017, SC-011). `DrawerReady` after the first viewport callback guarantees `_isNarrow` is known, so a More tap cannot toggle a drawer that thinks it is not narrow.
- **Alternatives**: Move the count and drawer state into the service and make both components readers (rejected: larger rewrite of tested `NavMenu` logic for no user-visible gain); let `QuickNav` navigate through `NavigationManager` only (rejected: enhanced navigation does not always raise `LocationChanged`, which is why `NavMenu` uses `enhancedload`).

### D5 - Hide the sidebar for signed-in phones with a class, not `:has()`

- **Decision**: `NavMenu` adds `sidebar-has-quick-nav` to `RootClass` when the authentication state says signed in. In `NavMenu.razor.css`, inside `@media (max-width: 767.98px)`: `.sidebar-has-quick-nav .sidebar-toggle { display: none; }` and `.sidebar-has-quick-nav:not(.sidebar-drawer-open) { visibility: hidden; }`. The open drawer keeps `visibility: visible` through the existing `.sidebar-drawer-open` rules.
- **Why**: FR-006 hides the hamburger; FR-032 and FR-030 want only one navigation exposed and the drawer list absent on first paint. The class is in the prerendered HTML, so it works before any script. Scoped CSS stays plain selectors; the cross-component `:has()` rules live in global `app.css`, as `body:has(.tp-print-shell)` already does.
- **Behavior at 768px to 991px**: no rule applies, so the hamburger and today's first-paint behavior remain (spec Assumptions).
- **Alternatives**: `body:has(.quick-nav) .sidebar-toggle` in global CSS (rejected: specificity fights with scoped rules and the Razor scoped-CSS processor is not guaranteed to handle `:has()` arguments); hiding with the `hidden` attribute from C# (rejected: needs interactivity).

### D6 - Landmarks, `inert`, and exposure: one navigation at a time

State matrix (signed in; the bar's `nav` is "Quick navigation", the sidebar's is "Primary navigation"):

| State | Bar | Sidebar `aside` and its nav | Mechanism |
|---|---|---|---|
| 768px and up | absent | exposed (rail or expanded) | `d-md-none` is `display: none` |
| Below 768px, drawer closed | exposed | not exposed | `.sidebar-has-quick-nav:not(.sidebar-drawer-open)` is `visibility: hidden` |
| Below 768px, drawer open | not exposed, not focusable | exposed as dialog "Main navigation" | `QuickNav` renders `inert` while `ShellNavigationState.DrawerOpen`; `main` and the chat shell are already `inert` from `sidebarNavigation.js` |
| Below 768px, chat panel open | not exposed | not exposed | `body:has(.trip-chat-panel)` rule sets `.quick-nav` to `visibility: hidden` |
| Below 768px, text field focused | hidden (not exposed) | not exposed | `body:has(...:focus)` rule (D7); returns on blur |
| Native dialog open | covered, inert | covered, inert | `showModal()` makes the rest of the document inert |
| Visitor, any width | absent | exposed as today | the component renders nothing |

- **Why**: `visibility: hidden` and `display: none` remove an element and its subtree from both the accessibility tree and the tab order, and `inert` does the same while keeping layout; each choice keeps the box where layout needs it (the bar keeps its space for D8). Distinct names come from the markup: "Quick navigation", "Primary navigation", dialog "Main navigation", and page-level navs such as "Breadcrumb".
- **Note on SC-007**: at 800px with the drawer closed no sidebar nav is exposed (the toggle is the entry point), which is today's behavior; the test asserts "at most one, exactly one at 360px (bar) and 1280px (sidebar)".
- **Note on the notice host**: `FeedbackHost` is a `<section aria-label="Notifications">` region and the bar has a link named "Notifications"; they are different roles and do not conflict.

### D7 - Hide on text-field focus with CSS `:has()`, no script

- **Decision**: In `app.css`, inside `@media (max-width: 767.98px)`:
  `body:has(:is(input:is(:not([type]), [type="text"], [type="search"], [type="email"], [type="url"], [type="tel"], [type="number"], [type="password"], [type="date"], [type="time"], [type="datetime-local"], [type="month"], [type="week"]):not([readonly]), textarea:not([readonly]), [contenteditable]:not([contenteditable="false"])):focus) .quick-nav { visibility: hidden; }`.
- **Why**: Browsers disagree about resizing the layout viewport for the on-screen keyboard, so hiding is the one behavior that is right everywhere (spec Assumptions). `:focus` changes from one field to the next inside one task, so the style never resolves with the bar visible in between (no flicker, FR-027). `visibility: hidden` keeps the box, so nothing moves and the reserved bottom space is unchanged. It is CSS-only because the condition is a CSS state, and a script would need a `focusin`/`focusout` pair with timers to debounce the very flicker CSS avoids. Support: Chrome 105, Safari 15.4, Firefox 121 (baseline since Dec 2023). Where `:has()` is missing the bar simply stays above the keyboard, which is cosmetic and the same as not shipping the rule.
- **Scope**: only controls that raise the keyboard (text-like inputs, text areas, editable content); selects, checkboxes, radios, buttons, and file inputs do not hide the bar (spec edge case).
- **Alternatives**: `visualViewport` resize script (rejected: Chrome Android resizes the layout viewport instead, so the signal is unreliable); lifting the bar above the keyboard (rejected: inconsistent across browsers, spec chose hiding); a `focusin` module (rejected as above; the existing repo precedent for state-driven chrome is CSS plus Blazor, not focus listeners).

### D8 - Bar height: a CSS default plus a measured override; one value, one derivation

- **Decision**:
  - `tokens.css` declares `--tp-bottom-nav-height: calc(var(--tp-space-8) + env(safe-area-inset-bottom, 0px))` (4rem plus the inset; about the default bar) and `--tp-bottom-nav-offset: 0px`.
  - `app.css`, inside `@media (max-width: 767.98px)`: `body:has(.quick-nav) { --tp-bottom-nav-offset: var(--tp-bottom-nav-height); }` and `html:has(.quick-nav) { scroll-padding-block-end: var(--tp-bottom-nav-height); }`.
  - Consumers: `.app-content` bottom padding adds the offset; the chat activator uses `max(existing bottom, offset + .75rem)`; the notice host uses `existing gap + max(env(safe-area-inset-bottom), offset)`. With no bar the offset is `0px` and each consumer resolves to exactly today's value.
  - `quickNavigation.js` (`observe(element)`, `dispose()`) runs a `ResizeObserver` on the bar and writes its border-box height to `--tp-bottom-nav-height` on `<html>`; a zero height (bar `display: none`) removes the property so the default applies. The bar's box is kept when hidden for the keyboard, so the measured value is stable.
- **Why**: At 200% text the tabs wrap onto a second row and the bar grows; CSS cannot read its own element's height, so only a measurement gives FR-023's "actual height including larger text". The default means the feature works without the script (before attach, or if `ResizeObserver` is missing) and avoids a first-paint jump at default text size.
- **Alternatives**: A fixed height token (rejected: undercounts when labels wrap at 200%); an in-flow `position: sticky; bottom: 0` bar (rejected: on short pages it forces extra document scroll and needs the same height to size `.app-shell` against); a bottom "dock" wrapper that holds the bar and absolutely positions the chat button and notices above it (rejected: re-parents two unrelated components and changes focus order); reading `env(keyboard-inset-height)` (rejected: not widely supported and not about this).

### D9 - Layers: tokens for the bar and banner; chat and drawer unchanged

- **Decision**: Add `--tp-z-bottom-nav: 1010` and `--tp-z-banner: 1020`. Resulting order, low to high: page content and sticky headers (at most 990), sidebar rail 1000 and Leaflet controls 1000, **bottom bar 1010**, error banner 1020 (was a literal 1000), chat activator 1040, chat panel 1045 (both unchanged literals), drawer 1200, skip link 1201, notices 1300, native dialogs in the top layer.
- **Why**: The bar must sit above Leaflet's controls (z 1000, not isolated) so a scrolling map cannot paint over it, above sticky headers, and below everything that must cover or float above it (FR-024). The banner has to stay above the bar, which a literal 1000 would not (FR-024). Chat, drawer, and notice layers are already correct and are not touched.
- **Known gap**: Bootstrap dropdown menus are at 1000, below the bar. A menu opening upward from just above the bar could be partly covered. The trip page menus open near the top; the quickstart checks it. Contingency if it shows: set `--bs-dropdown-zindex` in `bootstrap-bridge.css` to a token above the bar.
- **Alternatives**: Put the bar below 1000 (rejected: Leaflet controls and the rail would paint over it); convert the chat literals to tokens now (rejected: unrelated cleanup, FR-037 limits changes to shell chrome that must move).

### D10 - Safe area: `env()` padding, no `viewport-fit=cover`

- **Decision**: The bar pads its bottom with `env(safe-area-inset-bottom, 0px)` (and the sides with the left and right insets in landscape) and its background extends under the padding. The viewport meta stays as it is.
- **Why**: FR-022 asks for the padding. In ordinary browser mode iOS Safari already keeps the layout out of the home-indicator area and reports a zero inset without `viewport-fit=cover`; the padding takes effect in installed and standalone use and on browsers that report an inset. Adding `viewport-fit=cover` would extend the whole page under notches and force side-inset handling on the sidebar, content, and every fixed element, a shell-wide change outside this feature. The chat activator and notice host already rely on `env()` without it.
- **Open**: see Open questions 1 and the real-device checks in the quickstart.

### D11 - Drawer across 768px, focus return to More, focus relocation

- **Decision**: `sidebarNavigation.js` adds `phoneMedia = matchMedia("(max-width: 767.98px)")` with a change listener that, if the drawer is open, closes it and calls the existing `OnViewportChanged(media.matches)` (which resets `_drawerOpen`), and, if focus was inside the drawer that was just closed or was last inside the bar as it leaves, moves focus to `#main-content` (programmatic, `preventScroll`) in the next frame. Chromium has already dropped focus from a hidden bar when the query fires, so the last focus in the bar is tracked with a `focusin` listener (added and removed with the module); the hide-on-text-focus rule in D7 stays CSS-only. The close path's focus target becomes the More button (`#quick-nav-more`) when it is displayed, else the hamburger. The listener is removed in `dispose`.
- **Why**: FR-029 closes the drawer at the 768px line (today it would stay open between 768px and 991px), and FR-015 returns focus to More because the hamburger is `display: none` below 768px. The existing 991.98px handling is untouched, so 992px behavior is preserved.
- **Order of events on close**: C# clears `_drawerOpen` and publishes `DrawerOpen = false`, so the bar's `inert` attribute is removed in the same render pass; the script then focuses More inside `requestAnimationFrame` (the same pattern it uses for the hamburger), after the bar is interactive again.

### D12 - First paint and the More tap before interactivity

- **Decision**: The first paint is the prerendered HTML: the bar is present (CSS decides visibility), the four link tabs are plain `<a href>` and work with no script, the hamburger and closed sidebar are hidden by the D5 rules, and More renders `aria-disabled="true"` until `ShellNavigationState.DrawerReady`. A click while pending does nothing and is not queued.
- **Why**: FR-030 allows "opens when ready or shown as unavailable until then"; the unavailable state is honest, is announced to assistive technology, and cannot misfire. The window is the circuit connect time, the same window in which every other interactive control in the app is inert.
- **Alternative**: Queue the tap and open the drawer on ready (rejected: a surprise drawer seconds after the tap).

### D13 - Labels, icons, widths, and wrapping

- **Decision**: Tabs use the sidebar's labels (New Trip, not "Add", per the spec Assumptions) and `ActionIcon` names `trip`, `inbox`, `add`, `notification`, `menu` (the hamburger glyph already means "the drawer", so no new icon is needed). Label size is `--tp-text-xs` (12px), the smallest legible size. Tabs are list items with `flex: 1 1 0; min-inline-size: min-content; max-inline-size: 100%` and `overflow-wrap: break-word` (not `anywhere`, which shrinks min-content and split "Notifications" mid-word in a real browser at 360px), so they share the width equally but never shrink below the longest word ("Notifications"). Tab side padding is `--tp-space-1` so the five labels fit in one row at 320px. The list uses `flex-wrap: wrap` so that at 200% text, when five min-content widths exceed the screen, tabs wrap to a second row instead of truncating or scrolling sideways. Each tab has `min-block-size: var(--tp-target-min)`.
- **Why**: FR-020 and FR-021 require 44px targets, visible labels, no truncation, and no horizontal scroll from 320px. Arithmetic at 12px: min-content widths about 30 (Trips), 32 (Inbox), 26 (Trip, with "New" wrapping above it), 78 (Notifications), 32 (More) plus 8px side padding each fit in 320px; at 24px (200% text) they do not fit, so the wrap rule applies, and D8 keeps content, the chat button, and notices in step.
- **Alternatives**: Icon-only tabs (rejected: Principle X and FR-021); ellipsis truncation (rejected: FR-021); smaller label size (rejected: legibility).

### D14 - Current-tab visuals, forced colors, and reduced motion

- **Decision**: Current tab: `aria-current="page"` (links) or `"true"` (More); `--tp-nav-active-bg` background, `--tp-nav-text` label at semibold, icon in `--tp-nav-active-edge`, and an inset 3px top edge in `--tp-nav-active-edge` (the sidebar's left-edge treatment turned 90 degrees). Inactive labels use `--tp-nav-muted`. New Trip is filled `--tp-primary` with `--tp-on-primary` and `--tp-primary-hover` on hover. The badge uses `--tp-danger` and `--tp-on-danger`. Forced colors: the bar gets a `CanvasText` top border, the current tab a `Highlight` 3px top border (box shadows are dropped in forced colors), New Trip and the badge get `ButtonText`/`CanvasText` borders, the focus ring uses the system color via the existing `:focus-visible` rule. Reduced motion: any transition sits inside `prefers-reduced-motion: no-preference` and uses `--tp-duration-fast`, like `NavMenu.razor.css`.
- **Contrast evidence needed**: every text pair already exists in `PaletteContrastTests` (`muted` and `text` on `surface`, `text` and `muted` on `primary-soft`, `on-primary` on `primary` and `primary-hover`, `on-danger` on `danger`, `focus` on `surface`); the one missing pair is the indicator, `--tp-primary` on `--tp-surface` at 3:1, added to the test.
- **Focus ring**: the global 2px blue ring with 2px offset applies; the list padding (8px) keeps the ring fully visible at the screen edge, and the ring is not clipped because the bar has no `overflow: hidden`.

### D15 - Chat panel and the bar

- **Decision**: While `.trip-chat-panel` exists below 768px, a global rule sets `.quick-nav` to `visibility: hidden` (D6). The chat activator is lifted above the bar (D8).
- **Why**: At 640px and below the panel is full width and covers the bar; between 641px and 767px it covers the right 30rem. Either way the covered tabs must not be reachable (FR-026). The chat panel is not modal and `sidebarNavigation.js` does not inert it today; a CSS rule keeps this feature free of a second inert mechanism.
- **Alternative**: Set `inert` from `TripDataChat` (rejected: couples two islands and needs another shared field for one CSS-expressible state).

### D16 - Print

- **Decision**: `d-print-none` on the bar; `app.css` already zeroes shell padding in print, so the bottom space added for the bar disappears with it. `PrintLayout` has no chrome and never renders the bar.
- **Why**: FR-028 and the existing print block in `app.css` cover it with no new rule.

### D17 - Focus not obscured

- **Decision**: `html:has(.quick-nav) { scroll-padding-block-end: var(--tp-bottom-nav-height); }` below 768px so `focus()`, keyboard navigation, and anchor jumps scroll a focused control clear of the bar. It reads the height, not the offset: the offset is declared on `body`, which `html` cannot see.
- **Why**: WCAG 2.2 criterion 2.4.11 (Focus Not Obscured, Minimum) is part of the AA target in Principle VII, and a fixed bar is the classic way to fail it. It reuses D8's value.

### D18 - Test strategy

- **Decision**: Unit-test the C# (family table, catalog, state); bUnit-render the bar and the sidebar with one shared address table to prove parity; assert CSS structure with static tests in the `Theme` namespace (so `ui-quality.yml` runs them, as for `TripSurfaceStylesTests`); use Playwright for what only a browser can show (layers, hide on focus, crossing 768px, first paint, focus return, forced colors, 200% text). The repo has no JavaScript test runner, so script behavior is covered by E2E and by structural checks on the module files.
- **Why**: This is the repo's established split (`ShellStylesTests` for CSS, bUnit for components, opt-in E2E for geometry). Signed-in E2E follows the storage-state convention and skips without it.

### D19 - Documentation

- **Decision**: `docs/design/design-system.md` gains a "Bottom navigation" section covering breakpoints, the five tabs, the single destination list, landmark names, keyboard and overlay rules, and the layer order (FR-041); the sentence "A route family marks one item current..." gains a pointer to the catalog. The workflow path filter adds the 047 contracts. These are implementation work.

## Open questions

None blocks planning; each has a default that implementation can follow.

1. **`viewport-fit=cover` (safe area).** Default: not added (D10), so the inset is zero in ordinary browser mode and the bar relies on the browser keeping content clear of the home indicator. Alternative: add `viewport-fit=cover` and handle left and right insets across the shell, which is a separate feature. A real-device check on a notched phone decides whether a follow-up is warranted.
2. **Sidebar case quirk.** Default: preserve (`/Trips` marks nothing; `/Trips/abc` marks Trips; `/profile/x` and `/notifications/x` mark nothing). Alternative: make the Trips match case-insensitive and the exact-only families tolerate a trailing path in both navigations at once, a small intentional sidebar fix; it needs a decision because it touches the sidebar, which this feature promises not to change.
3. **SC-007 wording at 800px.** The criterion says "exactly one primary navigation landmark is exposed at each of 360px, 800px, and 1280px". At 800px with the drawer closed today's sidebar exposes no navigation (the hamburger is the entry point). Default: test "at most one, exactly one at 360 and 1280". Alternative: change the 768px to 991px closed-drawer behavior, which contradicts FR-005.
4. **Dropdown layer.** Default: leave Bootstrap dropdowns at 1000 (below the bar) and verify in the quickstart. Contingency in D9 if a menu is covered in practice.
5. **Real-device matrix.** The quickstart lists one notched phone (portrait and landscape), one Android phone with gesture navigation, and an on-screen keyboard check; the planning machine has none of these, so they are recorded as manual steps for the implementer.
