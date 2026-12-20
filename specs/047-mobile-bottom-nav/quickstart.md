# Quickstart: Mobile Bottom Tab Bar Navigation

Validation guide for the finished feature. Start the app with the Aspire AppHost (`dotnet run --project src/TripPlanner.AppHost` or the `watch (Aspire hot reload)` task) or the Web project. Contracts: [`bottom-navigation.md`](contracts/bottom-navigation.md) and [`destinations-and-state.md`](contracts/destinations-and-state.md).

## 0. Prerequisites

- .NET SDK from `global.json`; no Node, npm, or new tool.
- For the opt-in browser tests: `pwsh tests/TripPlanner.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium` once, and the app running.
- For signed-in cases: an isolated authenticated Playwright storage-state file kept outside version control, and a trip that account owns (the repo convention, see `E2EEnvironment`). Without them the signed-in cases skip and the signed-out cases still run.
- For manual checks: Chromium DevTools device emulation (or Edge), a signed-in session, and for section 8 a real phone.

## 1. Automated checks

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Navigation|FullyQualifiedName~Theme"
dotnet test tests/TripPlanner.Web.Tests
```

Expected: all green. The Navigation run covers the route-family table, the catalog, sidebar-versus-bar parity, the bar's rendering and states, the shared state, and the landmark names. The Theme run covers the static CSS and script checks (tokens, layer order, breakpoints, hooks, print, forced colors, reduced motion), raw colors, and contrast (including the added indicator pair). `SidebarInventoryTests`, `SidebarResponsiveStateTests`, and `ShellStylesTests` must pass with no edits: that is the evidence the sidebar did not change. The other test projects (`TripPlanner.Api.Tests`, `TripPlanner.Database.Tests`, `tests/deployment`) are not touched by this feature.

Browser checks (opt-in; skipped without the base URL, signed-in cases skipped without the storage state):

```powershell
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
$env:TRIPPLANNER_E2E_STORAGESTATE = "C:\absolute\private-test-state\owner.json"   # signed-in cases
$env:TRIPPLANNER_E2E_TRIP_ID = "<guid of a trip that account owns>"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~BottomNavigationTests|FullyQualifiedName~SidebarNavigationTests|FullyQualifiedName~SidebarChromeRegressionTests|FullyQualifiedName~ShellAccessibilityTests|FullyQualifiedName~ConditionEmulationTests|FullyQualifiedName~PublicNavigationTests|FullyQualifiedName~AccessibilityScanTests"
```

Expected: the bar cases pass at 320px, 360px, 390px, 412px, and 767px and are absent at 768px, 992px, and 1280px; the existing sidebar tests pass unchanged; axe scans of the signed-in key screens pass in both themes at 360px and 1280px with no new exclusion. Record what ran and what skipped.

## 2. Presence and first paint

1. Signed out, 360px: no bar; the hamburger opens the public drawer (Home, FAQ, About, Sign in). Sign in.
2. Signed in, 360px: the bar is fixed at the bottom with Trips, Inbox, New Trip, Notifications, More, in that order; no hamburger; no sidebar.
3. Resize to 767px (bar), 768px (no bar; hamburger and drawer as before), 991px (same), 992px (rail and expanded sidebar as before), 1280px.
4. First paint with no script: in DevTools, block `_framework/blazor.web.js` (Network request blocking) and reload at 360px. The bar is there, Trips, Inbox, New Trip, and Notifications are plain links that work, More looks unavailable (`aria-disabled`), and no drawer list is visible. At 1280px the bar is not visible.
5. Throttle to Slow 4G and reload at 360px: at no point is a desktop sidebar or a drawer list visible; More enables when the page becomes interactive.

## 3. Tabs and current state

At 360px signed in, visit each address and confirm exactly the listed tab is marked (heavier label, top edge, tinted background), matching the sidebar item at 1280px for the same address:

| Address | Tab marked |
|---|---|
| `/trips`, `/trips?scope=shared`, a trip, a trip's edit and share pages | Trips |
| `/trips/new` | Trips (New Trip is never marked) |
| `/inbox/drafts`, `/inbox/history`, a draft's edit page | Inbox |
| `/notifications` | Notifications |
| `/favorites`, `/currency-converter`, `/faq`, `/about`, `/profile` | More |
| `/`, `/not-found` | none |

1. Tap Trips, Inbox, New Trip, and Notifications from any page: each opens its page on the first tap and the bar remains. New Trip opens the same entry page the sidebar's New Trip opens.
2. With unread notifications the badge shows the same number as the sidebar at 1280px (`99+` above 99) and the tab's accessible name includes it; with none, no badge. Mark all read on the Notifications page: the badge disappears with no reload.
3. Use the browser Back and Forward buttons: the marked tab follows the address, never two at once.
4. View the bar in grayscale (DevTools rendering: emulate vision deficiency "Achromatopsia"): the current tab is still obvious by shape and weight.
5. Make a form dirty (for example New Trip) and tap a tab: the same leave confirmation as a sidebar link appears.

## 4. More and the drawer

1. At 360px tap More: the existing drawer opens with every group (Plan, Review, Help, Account), every item, and the account block; More shows `aria-expanded="true"`; the page and the bar are inert (Tab does not reach them); the page behind does not scroll.
2. Escape, the backdrop, and Close each dismiss it and focus lands on More. Choosing Favorites, Currency converter, FAQ, About, Profile Settings, or Sign out behaves as in the sidebar.
3. With the drawer open at 700px, widen to 800px: the drawer closes, the bar disappears, the page is interactive, and focus is on the page (not on a hidden control). Narrow to 700px again: the bar returns with the current tab marked. Repeat across 768px about twenty times on three different pages: no stuck drawer, no inert page, no console errors.

## 5. Keyboard, text fields, and the on-screen keyboard

1. Tab through a page at 360px: skip link first, then content, then the bar tabs in visual order, then (when present) the banner, chat button, and notices. Each tab shows the blue 2px focus ring fully, including the first and last tab at the screen edge.
2. Open New Trip at 360px and click the trip name field: the bar disappears; Tab to the next text field: no flash of the bar; Tab to a button: the bar returns; no content moves at any point. Focus a select, checkbox, or radio: the bar stays.
3. On a real phone (section 8) tap a text field: the on-screen keyboard opens with no bar above it; leaving the field brings the bar back.
4. Focus a field near the bottom of a long form with the keyboard: it scrolls clear of the bar (scroll padding); focus is never hidden behind it.

## 6. Layering

At 360px signed in:

1. Chat button: sits above the bar with its own gap and overlaps no tab; the open chat panel covers the bar and its tabs are not reachable; closing the panel restores the bar.
2. Notices: trigger a save (for example Profile) and confirm the notice is fully visible above the bar and keeps its auto-dismiss and focus pause behavior.
3. Dialogs: open a confirmation (discard a draft in the Inbox) and the editor sheet where available (it is 992px and up only, so at 360px confirm the full-page forms); the dialog and its scrim cover the bar.
4. Error banner: in DevTools set `#blazor-error-ui` to `display: block`: it is visible above the bar.
5. Map: open a trip's map view and scroll it under the bar: the zoom controls never paint over the bar.
6. Dropdowns: on a trip page open the Add and More menus; if a menu ever opens partly under the bar, apply the contingency in research D9 and note it.

## 7. Bottom space and sizes

1. Scroll to the end of Trips, a trip, the Inbox, Notifications, Favorites, Currency converter, Profile, and a long form (New Trip): the last element, including any button, is fully visible above the bar.
2. Measure each tab (DevTools): at least 44px by 44px at 320px, 360px, 390px, 412px, and 767px; no horizontal scroll at any of them.
3. Text size: set the browser default font size to the largest and zoom text to 200% at 320px: every label is visible (tabs wrap to a second row if needed), targets stay 44px, nothing is truncated, the chat button and notices stay above the taller bar, and the page still scrolls to its end above it.
4. Print preview (Ctrl+P) on Trips and on a trip: no bar, no extra bottom space.

## 8. Accessibility conditions and real devices

1. **Screen reader**: at 360px with the drawer closed only "Quick navigation" is exposed (not "Primary navigation"); the current tab is announced as current; the Notifications tab announces its count; More announces expanded or collapsed. With the drawer open only the dialog "Main navigation" is exposed. At 1280px only "Primary navigation" is exposed and there is no bar. At 800px with the drawer closed no sidebar navigation is exposed (the toggle is the entry point), as today.
2. **Forced colors** (DevTools rendering: forced-colors active, or a Windows contrast theme): the bar border, the current tab (3px top border), New Trip, the badge, and the focus ring are all visible in system colors.
3. **Reduced motion** (DevTools rendering: prefers-reduced-motion reduce): the bar shows, hides, and changes state with no animation.
4. **Day and Night**: switch in Profile Settings > Appearance and repeat sections 3 and 4 at 360px: identical structure, readable labels, visible indicator and focus ring. The axe scans in section 1 are the recorded evidence for contrast.
5. **Real devices** (the planning machine had none; record the model and browser for each):
   - A notched iPhone in Safari, portrait and landscape: the bar's tabs are fully tappable and clear of the home indicator; landscape insets do not clip the first and last tab; with the keyboard open the bar is hidden. If the home indicator overlaps a tab or the bar floats above a gap, see open question 1 in `research.md`.
   - An Android phone with gesture navigation and one with three-button navigation in Chrome: the bar sits above the system bar, no tab is under it.
   - A phone in portrait and landscape across 768px (a large phone or a small tablet): the bar and the sidebar switch cleanly on rotation with no reload.

## 9. Sidebar regression (768px and up)

At 768px, 992px, and 1280px compare with `main` side by side (same account, same page): rail, expanded sidebar, drawer toggle (768px to 991px), groups, order, badge, current marking, focus order, and collapse and expand behave identically. The unchanged `SidebarInventoryTests`, `SidebarResponsiveStateTests`, and E2E sidebar tests are the automated half of this check.

## 10. Record

Note in the feature's `tasks.md` which automated sets ran and passed, which E2E cases skipped (and why), the real-device results with model and browser, and any contingency applied (dropdown layer, safe area).
