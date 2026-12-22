# Quickstart: List Pages in the Trailhead Look

Validation guide for the finished feature. Start the app with the Aspire AppHost (`dotnet run --project src/TripPlanner.AppHost` or the `watch (Aspire hot reload)` task) or the Web project. Contract: [`list-pages.md`](contracts/list-pages.md). Decisions and measurements: [`research.md`](research.md).

## 0. Prerequisites

- .NET SDK from `global.json`; no Node, npm, or new tool.
- For the opt-in browser tests: `pwsh tests/TripPlanner.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium` once, and the app running.
- For signed-in cases: an isolated authenticated Playwright storage-state file kept outside version control (never printed or committed), and the id of a trip that account owns (the repo convention, see `E2EEnvironment`). Without them the signed-in cases skip and the visitor-safe harness cases still run.
- Data that makes the manual pass complete: several trips including one with a 150-character name and one with an unbroken 80-character name (create and delete a disposable trip); a trip shared with you as Viewer and one as Collaborator; favorites including a 150-character name, a web-link address, an empty address, and no city or country (create and delete disposable ones; never edit existing favorites in an automated run); drafts of each kind (a ready item, an item that needs a leg choice with long-named candidates, an item missing its start, an item outside every trip's dates, a travel leg, a draft with a refusal message, a draft with every optional field empty); history emails in every status (Parsed, Failed, Unsupported) with a 150-character subject and a long sender. Failed and Unsupported emails and Shared trips cannot be created from the UI: use the injected-DOM harness cases for them.
- Measured-account facts (2026-12-21): 6 trips (Mine; Shared is empty), 31 favorites, 4 pending drafts (2 ready, 1 needs a choice, 1 needs details), 27 parsed emails.
- For manual checks: Chromium DevTools device emulation (or Edge), a signed-in session, and for section 9 a real phone.

## 1. Automated checks

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme|FullyQualifiedName~Trips|FullyQualifiedName~FavoriteDestinations|FullyQualifiedName~EmailIngestion|FullyQualifiedName~Dashboard"
dotnet test tests/TripPlanner.Web.Tests
```

Expected: all green. The Theme run covers the static CSS checks (wiring, screen-only, one `!important`, grid gap, clamps, 44px rules, airy table, stacked blocks, frames, states, status tints, sticky toolbar, forced colors, reduced motion, scoping), the contrast math (hover mixes, tone pairs, disabled, tab edge), raw colors, `!important` usage, and the stylesheet-order and Dashboard checks. The Trips, FavoriteDestinations, and EmailIngestion runs cover the new markup tests and every unedited behavior test. Exactly two existing tests are edited (`FavoritesPageTests.SavedFavorites_RenderAsTable_AndNameOpensEditModalWithNotes` for the "Select all" header text and `BrandingPaletteCssTests.StylesheetsLoadInTheDocumentedOrder` for the two new sheets in the pinned order); both reasons go in the pull request.

Browser checks (opt-in; skipped without the base URL, signed-in cases skipped without the storage state):

```powershell
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
$env:TRIPPLANNER_E2E_STORAGESTATE = "C:\absolute\private-test-state\owner.json"   # signed-in cases
$env:TRIPPLANNER_E2E_TRIP_ID = "<guid of a trip that account owns>"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~ListPages|FullyQualifiedName~InboxReviewFlow|FullyQualifiedName~TripSurfaces|FullyQualifiedName~FavoriteDestination|FullyQualifiedName~BottomNavigation|FullyQualifiedName~AccessibilityScan|FullyQualifiedName~DashboardTests|FullyQualifiedName~TripPageNavigationFlow"
```

Expected: the harness cases pass at 320, 360, 768, and 1280 in both themes; the signed-in cases pass on the real pages; the existing flows pass unchanged; axe reports 0 serious or critical violations on `/trips` (both scopes), `/favorites`, `/inbox/drafts`, and `/inbox/history` in both themes at 360px and 1280px (20 combinations) with no new exclusion. Record what ran and what skipped in the pull request. After editing Razor files with the AppHost running, rebuild the web resource (the CSS is served live; Razor and scoped CSS need a rebuild).

## 2. Before and after measurements

"Before" was measured on 2026-12-21 (main `44d5206`, headless Chromium, the owner's development account; JSON in `%TEMP%\050-baseline`). "Prototype" is the measurement with the proposed rules injected into the live pages (research). "After" was recorded with the same probes (`050-baseline.ps1`, `050-widths.ps1`, `050-sticky.ps1`, `050-datew.ps1`, and the per-phase probe scripts) as each page was finished; numbers only, no screenshots, Day and Night giving the same layout numbers. The later changes (History, the print-only class on the Favorites "Select all" span, the Drafts count pill size) do not move these numbers, and the browser tests assert the same values on the finished build.

| Measure | Before | Prototype | After |
|---|---|---|---|
| **Header (all four pages)** title size / band at 360 and 1280 | 18px / 64px | unchanged | 18px / 64px (unchanged) |
| `.app-content` bottom space at 360 / 1280 | 81px / 20px | unchanged | unchanged (`app.css` untouched; the last element of every page ends above the bottom bar, asserted) |
| **Trips** columns at 320, 360, 767 / 768, 900 / 992, 1100, 1280, 1440 | 1 / 2 / 3, equal heights per row | same | 1, 1, 1 / 2, 2 / 3, 3 at 320, 360, 767 / 768, 900 / 992, 1280, one height per row (1100 and 1440 not re-captured, same breakpoint classes) |
| Trips card size at 360 / 1280; height at 992 with the expanded sidebar | 336x187 / 305x187; 208px | name may take 2 lines (211px with a long name) | 336x187 / 307.73x187 (wider with the smaller gap); at 992 cards 217.5px wide in rows of 207.75 and 231.75px high (equal within a row) |
| Trips gap (x, y) | 16px, 16px | 12px, 12px (`--tp-space-3`) | 12px, 12px |
| Trips name lines (normal / 150 chars / unbroken 80) | 1, 1, 1 (ellipsis) | 1, 2, 2 (clamped, full name in `title`) | 1, 2, 2 (clamped, full name in `title`) |
| Trips date numerals | normal | tabular | tabular |
| Trips filter: search, From, To height at 768 to 1440 / at 360 | 31px / 44px | 44px / 44px | 44px / 44px |
| Trips filter: Apply and Clear | 44x44 | 44x44 | 44x44 |
| Trips date field width at 992 / 1100 / 1280 (value needs about 115px at 14px) | 98 / 115 / 144 | at least 136 from 992 | field 128 / 126 / 144 (the column is at least 8.5rem = 136px; the field is the column minus the 8px gutter; the 126px client width holds the 115px value) |
| Trips scope links at 360 | 44px high, 168.5px wide each | unchanged | 44px high, 168.5px wide each |
| Trips pager Previous and Next height | 38px | 44px | 44px (Previous 86.14, Next 58.22px wide; a disabled one dashed) |
| Trips overflow at 320, 360, 576, 767, 768, 900, 992, 1100, 1280, 1440, and 200% text at 320, 360, 768, 1280 | 0px everywhere | 0px | 0px at 320, 360, 767, 768, 900, 992, 1280 and at 200% text at 320 and 360 (the overflow matrix asserts 320, 360, 768, 1280, and 320 at 200% in both themes) |
| **Favorites** toolbar: search height; New and Delete; height (two rows below 768) | 38px; 44px; 115px at 360, 69px at 768 and up | 44px; 44px; unchanged | 44px; New 62.36x44, Delete 75.95x44; 112px at 360, 60px at 768 and 1280 (120px at 768 and 1280, 328px at 320, with 200% text) |
| Favorites sticky toolbar: `top`, `z-index`, what is above it when stuck | 56px, 1010, table rows (`TH`, `TD`, `INPUT`) | 0, 900 (`--tp-z-sticky`), nothing; at 800 search starts at 81px, hamburger ends at 52px | `top: 0`, 900 (`--tp-z-sticky`), nothing above it (hit-tested at 768, 800, 992, 1280, under fixed probes at the bottom-bar and drawer layers); search starts 60px inside the card at 768 to 991px (hamburger edge at 52px); `position: static` below 768 |
| Favorites tabs height | 42px | 44px | 44px (139.77 and 106.86px wide) |
| Favorites table at 360: width / region / inner scroll | 468 / 334 / 134px (174px at 320, 662px at 360 with 200% text) | stacked cards, 336 / 336 / none | no table scroll: stacked cards 336px wide, wrapper 336 of 336 (272px cards at 320 with 200% text, 0px overflow) |
| Favorites row height at 1280 / 767 / 360 | 43 / 67 / 91px | about 50 (re-measured in T075; the 69 to 75 prototype value is superseded by option B) / (stacked) / 194 to 278px | 1280: 51px for a single-line row, 51 to 75px for the 31 real rows (first six 51, 51, 51, 73, 75, 73; median 73, a wrapped address makes the two-line rows, as before: 43 to 67px); 767 and 360: stacked cards about 151px for a card with a one-line address (checkbox in the top-left corner, name, address, then City and Country on one muted line; 169px with a wrapped address; revised 2026-12-22 from 136 to 224px, median 200). The 69 to 75px prototype value is superseded by option B |
| Favorites header cell | 16px bold, stripes (`rgba(…, .05)`) | 14px semibold, no stripes; header texts `Select all`, Name, Address, City, Country | 14px semibold (48.5px high), no stripes; header texts `Select all`, Name, Address, City, Country |
| Favorites checkboxes; name link; address control | 16x16; 26px; 26px | checkbox label 24x24 from 768px and 44x44 below; name link and address 24px inline from 768px and 44px below (option B) | checkbox label 24x24 from 768px (the header input 14x14) and 44x44 below; name link and address 26px high inline from 768px (24px minimum) and 32px below (owner decision 2026-12-22; the checkbox label stays 44x44; the name link up to 233x44 and the address up to 295x44 at 360 before this decision) |
| Favorites table fit at 768, 992, 1280 at 100% / 200% text | fits at 100% from 576 / scrolls at 200% | fits at 100% and 200% (12 of 12 with History) | no inner scroll at 768, 992, 1280 at 100% and 200% text (Favorites and History) |
| Favorites accessibility tree at 360 | native table (no roles) | `table` > 5 `columnheader` > per row `cell`, `rowheader`, `cell`, `cell`, `cell`; captions silent | `table` > 5 `columnheader` > per row `cell`, `rowheader`, `cell`, `cell`, `cell` (CDP tree and `GetByRole` counts); no cell name starts with its own caption; empty cells stay in the tree |
| **Drafts** frame | bordered, shadowed card around everything | none (transparent) | none (transparent, no border, shadow, radius, or padding) |
| Drafts card width at 360 / 1280 | 302 / 913px | 336 / 947px | 336 / 947.22px (296px at 320) |
| Drafts card height at 360 (ready, ready, choice, details) | 395, 395, 416, 324px | 414, 414, 435px, details card not captured (measure at implementation) | each card 18.4px taller from the status line padding: ready 413.59px (395.19 before); at 1280 ready 228.59px (210.19 before) |
| Drafts group heading | 16px weight 500 | 18px weight 600 (display face), pill count | 18px weight 600 (Bricolage Grotesque), pill count equal to the cards (2, 1, 1), 24px between groups |
| Drafts status sentence | colored text, no fill | tinted: success `rgb(27,122,75)` on `rgb(223,243,232)`, info and warning likewise | tinted: success `rgb(27,122,75)` on `rgb(223,243,232)`, info `rgb(29,106,154)` on `rgb(221,238,248)`, warning `rgb(132,83,10)` on `rgb(253,240,213)` (Night `rgb(91,215,159)` on `rgb(18,52,37)`, `rgb(124,200,242)` on `rgb(18,48,63)`, `rgb(244,183,64)` on `rgb(56,48,15)`); ratios 4.61, 4.93, 5.77 Day and 7.56, 7.50, 7.32 Night |
| Drafts action height / layout at 360 / 576 to 1280 | 44px, full width / 131px beside the details | 44px, full width / beside the details, details never under 14rem | 44px, full width (302px at 360) / 131.06px beside the details from 576 (details 366.16 at 576, 766.16 at 1280); at 200% text and 320px the actions are full width |
| Drafts overflow at 320, 360, 768, 1280 and at 200% text | 0 | 0 | 0 at 320, 360, 576, 768, 1280 in both themes and at 320 with 200% text |
| **History** table at 360: width / region / inner scroll | 622 / 334 / 288px (328 at 320, 79 at 576, 934 at 360 with 200%) | stacked cards, no scroll | no table: stacked cards 336px wide (296 at 320), wrapper 336 of 336, no scroll (272 of 272 at 320 with 200% text) |
| History row height at 1280 / 360 | 65 / 65px (113 for a long subject) | 73 / 162 to 213px | 73px (median 73, min 72.5, max 73) / stacked cards 155 to 234px (median 207); 289 and 337px rows at 200% text |
| History status | text only | text plus icon (`success`, `cancel`, `warning`) | icon plus word badge, 61.2x32.4px at 1280, one line (`success`, `cancel`, `warning`, `info` for any other status) |
| History re-process control | 44x44 (not measurable on the account: no Failed or Unsupported emails) | 44x44 inside the card (harness) | 44x44 inside the card (harness; the account has no Failed or Unsupported email) |
| **Cross-page**: requests per page, routes, API calls | baseline counts | identical | identical: 25 non-font files per page (the baseline's 24 plus `/css/list-pages.css`), only the two Blazor circuit calls beyond static files, the same routes, query keys, and (bUnit request counters) API calls |
| Dashboard, trip page, Notifications at 360 and 1280 | baseline | identical (SC-013) | identical title size, band, document and block sizes, and non-static requests in both themes (SC-013) |

## 3. Trips

At 360px, 768px, and 1280px in Day and Night, signed in:

1. **My trips and Shared with me**: the scope links share the width at 320px and at 200% text, are at least 44px high, and the current one is filled and carries `aria-current="page"`. Shared with me on the measured account shows its empty state: a raised surface with an icon and the unchanged text.
2. **Cards**: one column below 768px, two from 768px to 991px, three from 992px, equal heights per row, a 12px gap, the raised surface with 1px border, 12px radius, and the soft shadow. The name is in the display face and wraps to at most two lines then ends with an ellipsis (create a trip with a 150-character name, then an unbroken 80-character name, then delete it): no sideways scroll, the full name in the tooltip. Dates line up in tabular numerals. A trip without a description shows "No description yet." in muted italic at the same height. The badges wrap inside the card. There is no state label ("in progress", "upcoming", "past").
3. **Hover and focus**: the border tints on hover and keyboard focus; the focus ring is complete (not clipped by the grid); with reduced motion on, nothing lifts.
4. **Filters**: search, both dates, Apply, and Clear are at least 44px high at every width; on one row from 992px, with the date values readable at 992px and 1100px (type 12/28/2027 in both); the placeholder "From date" and "To date" stays readable and does not cover the picker; apply and clear behave as before.
5. **Pager** (use `/trips?pageSize=2` for a second page): "Page X of Y (N trips)" reads in full; Previous and Next are at least 44px high; a disabled one has a dashed border as well as a dimmer fill.
6. **States**: a search that matches nothing, an invalid date range, and (Mine on an empty account, or the harness) the first-run state with "Create your first trip" at 44px or more, its illustration, copy, and tips. Loading and load failure cannot be forced from the browser (the Web app calls the API server-side); the harness cases cover them.
7. The Home dashboard's Your trips rail looks and measures exactly as before.

## 4. Favorites

1. **Tabs**: Favorites and Import are at least 44px high, wrap at 320px and at 200% text, the current tab has the inset edge in addition to its bordered, semibold treatment (check in grayscale), and the count and import badges keep their text.
2. **Toolbar**: the search field and New and Delete are at least 44px high; Delete stays disabled until a row is selected and shows its count. From 768px scroll a long list: the toolbar stays at the top of the viewport with nothing scrolling above it, never over the sidebar, the drawer, a notice, or a dialog; at 800px the search field clears the hamburger. Below 768px the toolbar scrolls with the page.
3. **From 768px**: the same five columns in order; semibold 14px headers; rows of about 50px (at least 3rem) with soft dividers, small inline name and address links (24px minimum target) and no alternating fill; a hover and a keyboard-focus tint on the row; no inner scroll at 768px, 992px, and 1280px, also at 200% text.
4. **Below 768px**: each favorite is a card. The checkbox sits alone in the top-left corner, the name (a link to Edit) is directly below it, and the address is a full-width 32px control that opens the map directly under the name; City and Country share one muted line with no visible captions; an empty City or Country takes no space; nothing is clipped at 320px and at 200% text; "Select all" is a visible text label beside its checkbox (a real span, not generated text) and a 44px target; each row's checkbox is a 44px by 44px target; a selected row shows the checked box and a tint.
5. **Behavior**: select two (disposable) favorites, Delete, confirm in the dialog, see the notice; open a place on the map from the stacked card and from the table; Keep and Remove work; New, Edit, and Import open as before.
6. **States**: no favorites (first-run state with "Add your first favorite" at 44px or more), a search that matches nothing, loading, and the saved or removed notice with a 44px dismiss button.
7. **Screen reader** at 360px (NVDA or VoiceOver): the list reads as a table with five column headers; moving across a row reads each value once under its header ("City", then "Paris", not "City City Paris"); a row with an empty City still reads Country under Country; "Select all favorites" is announced for the visible "Select all".

## 5. Inbox drafts

1. At 320px, 360px, 768px, and 1280px: the groups (Ready to add, Needs a choice, Needs details) each have a display-face heading with a pill count equal to the number of cards; groups are at least 1.5rem apart; the group heading and "Add N ready items" wrap together at 320px.
2. There is no framing card: the draft cards are the only raised surfaces; the toolbar (Refresh, History) and the groups sit on the page background.
3. Each card: title in full, kind badges, route or location, start and end with zone, confirmation code, confidence, an optional refusal message, the leg chooser (the "Trip leg" select at least 44px high and inside the card at 320px with long candidate text), and a tinted status sentence with its icon (success, info, or warning). Every optional line is omitted when empty and nothing is clipped.
4. Actions: Add to itinerary, Edit, and Discard are at least 44px high; below 576px they fill the card; from 576px they sit beside the details, and with large text they drop beneath so the details never narrow below 14rem. A disabled Add is flat with muted text and a visible border, and still reads.
5. Behavior: refresh, choose a leg, add one, add all ready (dialog lists where each goes), edit, discard (dialog, Keep draft and Discard draft) behave as before, with the same notices and per-draft messages.
6. States: no drafts (icon and the "See processed emails" link), loading, load failure.

## 6. Inbox history

1. From 768px: the same five columns (Subject, From, Received, Status, and the action column) under the label "Inbox email history", airy rows, tabular received time, no alternating fill; no inner scroll at 768px, 992px, and 1280px, also at 200% text.
2. Below 768px: each email is a card with the subject leading (display face, wrapping in full), then From, Received, and Status as caption and value pairs; the status shows its icon and text (Parsed check, Failed cross, Unsupported warning); a Failed or Unsupported email shows a 44x44 Re-process control inside the card (use the harness when the account has none); no horizontal scroll at 320px and 200% text; a 150-character subject and an unbroken 80-character sender wrap.
3. Screen reader: five column headers, five cells per row including the empty action cell, captions silent.
4. States: no emails, loading, load failure.

## 7. Cross-page

1. Open Trips, Favorites, Inbox, and History in order at 360px and 1280px in Day and Night: the same header (18px, 64px band, breadcrumb, subtitle), the same spacing between blocks, the same card surface, the same button sizes and shapes (filled primary, outline secondary, outline danger, icon-only), and the same empty-state pattern.
2. Below 768px scroll each page to its end: the last card, row, pager, or state is fully visible above the bottom bar. At 992px and wider, with the sidebar expanded and as a rail, and from 768px to 991px with the drawer toggle: no sideways page scroll.
3. Print each of the four pages: the output matches `main`.

## 8. Conditions

- **Forced colors** (Edge or Chromium with `forced-colors: active`): cards, stacked rows, table region, dividers, group pills, status lines, status badges, the scope switch, tabs, the selected favorite, and the focus ring all keep visible boundaries; the Select-all label and the status icons stay visible.
- **Reduced motion**: nothing animates except the unchanged card lift (not when reduced motion is on).
- **200% text and 320px**: no page scrolls sideways in any state, tab strips and toolbars wrap, long text wraps.
- **Night**: every text, icon, state, and focus pair is legible; the soft status tints are not lighter than their text; the date placeholder reads.

## 9. Real device (supplement to emulation)

On a real phone in portrait, with larger system text, and with a notched screen: the bottom bar clears the last card on all four pages, the Favorites cards and Inbox cards scroll smoothly, the on-screen keyboard does not move content when the search or a date field has focus, tapping a checkbox in a stacked favorite toggles it, and "Select all" is easy to hit.

## 10. Record (filled in by the owner's manual pass)

| Pass | 360 Day | 360 Night | 768 Day | 768 Night | 1280 Day | 1280 Night | Defects |
|---|---|---|---|---|---|---|---|
| Trips (Mine, Shared) | | | | | | | |
| Favorites | | | | | | | |
| Inbox drafts | | | | | | | |
| Inbox history | | | | | | | |
| Forced colors, reduced motion, 200% text, print | | | | | | | |
| Real phone | | | | | | | |

The baseline, prototype, and "After" numbers in section 2 were recorded by the implementation (FR-049); this table is the owner's manual pass (tasks T078 and T079) and is left blank until it is done. SC-014 requires no open defect.
