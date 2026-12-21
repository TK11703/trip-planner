# Quickstart: Trip Surfaces in the Trailhead Look

Validation guide for the finished feature. Start the app with the Aspire AppHost (`dotnet run --project src/TripPlanner.AppHost` or the `watch (Aspire hot reload)` task) or the Web project. Contracts: [`trip-surfaces.md`](contracts/trip-surfaces.md) and [`contrast-evidence.md`](contracts/contrast-evidence.md).

## 0. Prerequisites

- .NET SDK from `global.json`; no Node, npm, or new tool.
- For the opt-in browser tests: `pwsh tests/TripPlanner.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium` once, and the app running.
- For signed-in cases: an isolated authenticated Playwright storage-state file kept outside version control, and the id of a trip that account owns (the repo convention, see `E2EEnvironment`). Without them the signed-in cases skip and the visitor-safe harness cases still run.
- A trip with several legs, items with every column filled, items with empty columns (a Location, a Confirmation), an unassigned item, an item outside its leg, and items in all sixteen colors makes the manual pass complete. The shared fixture ("E2E Fixture (safe to delete)", 8 legs, 10 items) covers most of it; create a second trip for the 150-character name, the 40-item leg, and the sixteen colors, then delete it.
- For manual checks: Chromium DevTools device emulation (or Edge), a signed-in session, and for section 8 a real phone.

## 1. Automated checks

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme|FullyQualifiedName~Timeline|FullyQualifiedName~Trips"
dotnet test tests/TripPlanner.Web.Tests
```

Expected: all green. The Theme run covers the static CSS and script checks (table, stacked block, timeline, map, Trips list, forced colors, reduced motion, print scope), the chip, attribution, and Today contrast, raw colors, `!important`, and the stylesheet-order and Leaflet-untouched checks. The Timeline and Trips runs cover the Today marker, counts, hooks inventory, and every unedited behavior test. `TripTimelineCssTests`, `TripTimelineChipTests`, `TripMapTests`, `TripItineraryTableStackedTests`, and the summary-card test in `TripDetailsTableViewTests` must pass with no edits: that is the evidence behavior did not change. The only edited existing tests are the two listed in the plan.

Browser checks (opt-in; skipped without the base URL, signed-in cases skipped without the storage state):

```powershell
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
$env:TRIPPLANNER_E2E_STORAGESTATE = "C:\absolute\private-test-state\owner.json"   # signed-in cases
$env:TRIPPLANNER_E2E_TRIP_ID = "<guid of a trip that account owns>"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~TripSurfaces|FullyQualifiedName~TripMapRendering|FullyQualifiedName~TripPageNavigationFlow|FullyQualifiedName~InPlaceEditFlow|FullyQualifiedName~TripUpdatesOverviewFlow|FullyQualifiedName~TripTableViewFlow|FullyQualifiedName~Timeline|FullyQualifiedName~TripLocationMapFlow|FullyQualifiedName~PrintTripFlow|FullyQualifiedName~BottomNavigation|FullyQualifiedName~AccessibilityScan|FullyQualifiedName~ConditionEmulation"
```

Expected: the harness cases pass at 320, 360, 768, and 1280 in both themes; the signed-in cases pass on the real trip page and `/trips`; the existing flows pass unchanged; axe reports 0 serious or critical violations on Overview, Itinerary Table, Itinerary Timeline, Map, and `/trips` in both themes at 360px and 1280px with no new exclusion. Record what ran and what skipped in the pull request.

## 2. Baseline to record before editing (research "Baseline" values; re-measure on the branch)

Record the "Before" column on the branch under test before changing code, then the "After" column when done. The "Before" values below were measured on 2026-12-20 (main plus 047, Chromium headless, fixture trip).

| Measure | Before | After |
|---|---|---|
| Table region client / table width at 768, 900, 992, 1100, 1280, 1440 (expanded sidebar from 992) | 696/694, 821/819, 643/688 (45px inner scroll at 992 with the expanded sidebar), 744/742, 913/911, 1064/1062; no cell overflow (re-measured 2026-12-21) |
| Cost column visible without scrolling at 1280 | no (re-measured) | yes at 768, 900, 1100, 1280 and 1440; no at 992 (45px inner scroll) |
| First item row height at 1280 / at 360 | 77px / 217px (re-measured) | 90px / 261px (airier rows by design) |
| Item row cell count in the 360px accessibility tree (row with two empty cells) | 4 (and captions read twice); row cell counts across the fixture rows: 6,1,6,5,6,6,4,6,6,5,6,5,4,5 (cells named "Location ..." etc.: caption read as part of the name) | 6 for every item row (the empty-cell row keeps all six); silent captions via `content: ... / ""` |
| Trip title visible characters at 360 (h1 beside breadcrumb) | 0 of 28 (h1 client 5px, scroll 231px, nowrap) | 28 of 28 (h1 client 257px, wraps, 20px) |
| Timeline label column at 360 / 1280; track visible at 360 | 220px / 220px; 114px (day width 1248px) | 168px / 220px; 166px (day width 1248px). Owner-approved refinement of FR-019 |
| Timeline chip `left`, `width`, `top` for every chip on the fixture trip, day width, lane heights | recorded in `$env:TEMP\049-baseline\timeline-geometry.json` | every chip `left`, `width` and `top` identical at 360 and 1280; day width identical; lane heights identical at 1280; at 360 two label-driven lanes grow (163 to 209px and 84 to 104px) because the lane labels wrap in the narrower 168px column |
| Chip border contrast on the lane (Day / Night) | 1.45 / 1.35 | at least 3:1 (tightest 3.08:1, Night against the leg band) per `contracts/contrast-evidence.md`, enforced by `TimelineChipContrastTests` |
| Map canvas at 360x640 / 1280x800 | 310x448 / 1230x560 in the injected skeleton (the fixture trip has no resolvable locations locally: Azure Maps geocoding is not configured, so the real Map tab shows its no-locations state) | not re-measurable on the fixture (same no-locations state); the harness tests measure the same canvas in the injected skeleton at 360x640 and 1280x800 and pass |
| Map marker size, zoom button, popup close, Open item link | 25x41, 30x30, 24x24, 67x23 (re-measured) | measured in the harness skeleton by `TripSurfacesHarnessTests` (token marker, 44px controls); not renderable on the live fixture |
| Map container `z-index` / `isolation` | auto / auto (re-measured) | auto / isolate, asserted by the harness stacking test |
| Popup on Space / Enter on a focused marker | does not open / opens (re-measured) | unchanged: does not open / opens (pinned by a test) |
| `/trips` document width at 320px, and at 320px with 200% text | 320, 350 (re-measured) | 320, 320 (no offenders) |

## 3. Overview

At 360px and 1280px in Day and Night, signed in as the owner:

1. The title is the largest text on the page, in the display face. Below 768px it wraps (up to three lines) with the breadcrumb under it; from 768px it wraps to two lines before an ellipsis. Edit the trip name to 150 characters, then to one unbroken 80-character string: no sideways scroll, no clipped action, and the full name is in the title attribute. Restore the name.
2. Order: title, description, travel dates, count chips ("N legs", "N items" with an icon), the section tabs, then Travel Legs, Updates, Sharing. Create an empty trip: both chips show 0, the guidance and Add leg remain, and there are no gaps.
3. Open a trip shared with you as Viewer and as Collaborator: the access chip shows an icon and its text, and no control appears that you could not use before.
4. Tabs, the Add and More menus, and the header actions are at least 44px high and wrap at 320px and at 200% text; the current tab has the inset edge in addition to the tab shape (check in grayscale).
5. Cards use the same radius, border, and shadow; the leg list keeps its mode icons, connector, and dates in tabular numerals; the Updates card still refreshes, collapses, and lists categories with an icon and a label.

## 4. Itinerary table

1. At 1280px (expanded sidebar) Itinerary then Table: six columns in order, sentence-case semibold header, soft dividers, no alternating row background, the Cost column visible without scrolling, dates and money aligned. Hover a row (tint) and Tab into a row (ring on the control).
2. At 768px: the same table with no inner scroll. At 992px with the expanded sidebar: the table may scroll about 45px inside its named region ("Itinerary table"); the page never scrolls sideways. Switch the sidebar to the rail and confirm there is no scroll.
3. At 360px: each item is a card. The title and its type icon lead; every filled column shows as a caption and value; an empty Location or Confirmation shows no lone caption; nothing is clipped at 320px or at 200% text; the title link, the leg link, Add item, the toggle, and for an unassigned item the leg select and Assign button are at least 44px.
4. Screen reader at 360px (NVDA or VoiceOver): the table reads as a table with six column headers; moving across a row reads each value once under its header (no "Location Location"); a row with an empty cell still reads the later cells under the right header.
5. Unassigned group, "No items for this leg", and "No trip legs yet": copy, icon, and the in-place Assign control are intact.
6. Print the trip (Print trip from More): the printed output is identical to `main`.

## 5. Timeline

1. At 1280px and 360px, Itinerary then Timeline for a trip with all sixteen colors, an item outside its leg, an unassigned item, and a long title: every chip title, icon, and boundary is legible in Day and Night; the title is cut with an ellipsis and its full text is in the tooltip; outside-leg chips show the warning icon and a dashed outline.
2. Hour lines are visibly softer than day lines; the day header is bolder than the hour labels; the label column is 168px at 360px and keeps a usable part of the track in view; scrolling happens only inside the timeline frame.
3. Hover and Tab to a chip: a darker border and a ring drawn inside the chip (not clipped at the frame edge); no brightness change.
4. Today: use a trip whose dates include today. The day header shows "Today" with a dot, and no marker appears on a trip outside today's range. Jump to date then Today: the shortcut and the marker agree. Print the trip: no marker.
5. Step days, Jump to date, click a lane to add an item, and open an item: behavior, scroll position, and result are as before. Compare each chip's `left`, `width`, and `top` to the baseline in section 2: identical.

## 6. Map

1. At 360x640 and 1280x800, Day and Night: the frame, controls, popup, and attribution use the app's colors; the canvas is between 320px and the viewport height minus the bar at 360px, and at least 480px at 1280x800; the corners clip the map.
2. Markers are a pine teardrop with a raised ring in both themes (not inverted in Night), their tip on the location. Click a marker or focus it and press Enter: the popup opens with the same title, location, and Open item link. Open item opens the entry page. (Space does not open it, as before.)
3. Below 768px the zoom buttons, the popup close button, and the Open item link are at least 44px; at 320px the popup fits inside the map.
4. Scroll the page so the map is under the bottom bar: the bar stays on top and tappable; the sticky header, an open dropdown, a notice, the chat button, and the drawer also sit above the map controls.
5. Tab from Refresh: focus enters the map, passes the controls and markers, and leaves; it is never trapped. The accessible names "Trip map", "Map of trip locations", and Refresh are unchanged.
6. Loading, failed (block the trip map request), and no-locations states keep their text and roles. Show the map after another section: it sizes correctly. Open a place map from Favorites: it works and its canvas size is unchanged.

## 7. Trips list

At 320px and at 320px with 200% text (browser zoom or `html { font-size: 200% }`), signed in:

1. My trips and Shared with me, with a long search term, filters set, and many trips: the page never scrolls sideways; the scope links share the width or stack, wrap their labels, and are at least 44px high; the current link is marked by `aria-current`, the filled style, and more than color.
2. A trip card with a long name and the Owned, Shared, and access badges: the title and description wrap or clamp inside the card, the badges wrap inside it, and the arrow stays inside.
3. Empty, error, and loading states fit. At 768px and 1280px the list looks and behaves as before (same cards, switch, filters, paging).

## 8. Conditions and real devices

1. **Forced colors** (DevTools rendering emulation, or Windows contrast themes): table dividers, stacked cards, chips, the Today marker, the map frame, controls, popup, and marker all show a boundary; the current tab, current scope link, and focus remain distinguishable.
2. **Reduced motion**: nothing new animates.
3. **200% text and 320px**: every section wraps with no sideways page scroll; the last element of each section is fully visible above the bottom bar (the 047 content bottom space).
4. **Sidebar states**: rail and expanded (992px and up) and the drawer toggle (768px to 991px): the table, timeline, and map fit the content area with no sideways page scroll.
5. **Real phone** (owner task): a phone in portrait with the text size raised and, if available, a notched screen; and one phone with a screen reader. Confirm sections 3 to 7 on it, including one-finger scrolling past the map and tapping bar tabs over the map.

## 9. Manual pass record (FR-048)

Fill in when the implementation is done; every cell is a pass, or a defect id that is closed before merge.

| Section | 360px Day | 360px Night | 768px Day | 768px Night | 1280px Day | 1280px Night |
|---|---|---|---|---|---|---|
| Overview | | | | | | |
| Itinerary table | | | | | | |
| Timeline | | | | | | |
| Map | | | | | | |
| Trips list | | | | | | |

| Condition | Result |
|---|---|
| Forced colors | |
| Reduced motion | |
| 320px and 200% text, all sections | |
| Sidebar rail, expanded, and drawer states | |
| Screen reader table read at 360px | |
| Real phone (portrait, raised text, notch) | |
