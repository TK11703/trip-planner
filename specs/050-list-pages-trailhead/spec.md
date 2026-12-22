# Feature Specification: List Pages in the Trailhead Look

**Feature Branch**: `050-list-pages-trailhead` (cut from `main`, which already contains 046 to 049; features are not stacked, and this one does not depend on the open PRs for docs (#27), the trip header size (#28), or the E2E seeds and skip-link fix (#29))

**Created**: 2026-12-21

**Status**: Draft

**Depends on**: `016-trip-index-motivation` (the Trips list and its empty states), `030-favorite-destinations` (the Favorites page), `021-email-event-ingestion` and `044-inbox-review-efficiency` (the Inbox drafts and history, grouped review cards, bulk add), `035-design-tokens-theme-engine` (tokens, `--tp-target-min`), `037-core-components-refresh` (shared component rules), `039-accessibility-quality-gates` (scan and contrast tests), `045-trip-page-navigation` (the My trips and Shared with me switch), `046-trailhead-identity` (palette, display face, shape scale), `047-mobile-bottom-nav` (bottom bar, `--tp-bottom-nav-offset`), `048-dashboard-now` (the card grid rhythm and the empty-state pattern this feature matches), `049-trip-surfaces-trailhead` (the stacked-table technique, the fixed Trips list overflow, the standard page header)

**Input**: User description: "Trailhead-look pass over the pages not covered by 046 to 049: the Trips list, My trips and Shared with me, Favorites, and the Inbox (draft review and history). Presentation only: behavior, data, routes, API, filters, sorting, search, import, discard and confirm flows, bulk actions, notifications, and sharing are frozen. Adventurous and warm; mobile first with desktop as a gradual upgrade; avoid dense tables; avoid pink and purple; the same standard page header on every page; 44px targets; light and dark."

## Clarifications

### Session 2026-12-21 (owner-approved)

- **No dense tables on phones**: Below 768px no list page shows a multi-column table. The Trips list is already cards. Favorites and Inbox history are real tables from 768px (airy, no stripes) and stacked cards below 768px, using the same CSS-only technique as the 049 itinerary table with its table semantics kept. The Inbox draft review is already cards.
- **Trip state label**: The Trips list does not show a state label ("in progress", "upcoming", "past"). The data on the page (`StartDate`, `EndDate`) cannot give a correct answer by itself, because "today" depends on a trip reference time zone that the Trips list does not carry; the dashboard (048) defines "today" in that zone and a second, different rule here would disagree with it at day boundaries. Adding the zone to the list response would be a data and API change, which is out of scope. A later feature can add it.
- **Standard page header**: Every page here keeps the standard header (title at `--tp-text-lg`, a band of at least 4rem, breadcrumb, subtitle) that the trip details page was just brought to match. No page here opts into the wrapping title used by the trip page.
- **Stylesheet order**: `list-pages.css` is a new stylesheet linked directly after `dashboard.css` (before `app.css`).
- **Favorites desktop rows**: From 768px the place-name link and the address button are small inline links with a 24px minimum target so rows stay about 50px tall; below 768px, in the stacked-card state, the name and address are 32px targets (owner decision 2026-12-22; the checkbox stays 44px).
- **Select all on phones**: A real visible `<span>` label inside the header checkbox label, visible below 768px; no CSS-generated text.
- **Forms and form disclosure** (the idea once numbered 050) were skipped and do not exist; this is the fifth feature of the reshaping series (046 identity, 047 bottom bar, 048 dashboard, 049 trip surfaces, 050 list pages).

This feature reshapes the pages a family uses to find and manage things: which trips exist, which places are saved, and which forwarded emails still need a decision. 046 gave every surface the Trailhead palette and type, but these pages still look like the earlier generation: a Trips filter row of small fields, a Favorites table with stripes and an 80-character-wide address column, draft cards inside a framed card, and a history table that needs sideways scrolling on a phone. This feature gives them the calm, warm, airy presentation of the dashboard and the trip surfaces, phone first. It changes how they look and how they fit a screen. It changes nothing about what they do.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Everything on these pages works exactly as it does today (Priority: P1)

A traveler who uses the Trips list, Favorites, and the Inbox opens each one after the change and finds every control, link, key command, and result where and as it was. Only the look is different.

**Why this priority**: The brief is "presentation only". A prettier page that moves or breaks one action is a failure, so this story guards every other one.

**Independent Test**: Run the full existing test suites for these pages (component, API, and browser flows) with no edits to behavior tests. Then exercise by hand at 360px and 1280px: search and filter trips, switch My trips and Shared with me, page through results, open a trip; search favorites, select several and delete them (with the confirmation), open a place on the map and remove it, open Import and the New and Edit forms; refresh drafts, choose a leg, add one draft, add all ready drafts, edit and discard a draft (with the confirmation), open History, re-process a failed email. Each does what it did before.

**Acceptance Scenarios**:

1. **Given** the four pages after this feature, **When** any existing behavior test (component, API, or browser) runs, **Then** it passes without edits; only tests that assert an old presentation value may change, and each such change is listed with its reason in the plan and the pull request description.
2. **Given** `/trips`, **When** the user searches, sets dates, applies or clears filters, switches scope, or pages, **Then** the same query values are produced, the same request is made, and the same trips appear in the same order as before.
3. **Given** `/favorites`, **When** the user searches, selects, deletes, opens a place on the map, removes it from the map dialog, or follows New, Edit, or Import, **Then** the request made, the result shown, the confirmation asked, the notice raised, and the place the user lands are the same as before.
4. **Given** `/inbox/drafts` and `/inbox/history`, **When** the user refreshes, chooses a leg, adds, bulk-adds, edits, discards, or re-processes, **Then** the request made, the dialog asked, the notice raised, the per-draft message shown, and the result are the same as before.
5. **Given** a keyboard user, **When** they tab through each page, **Then** the order of focusable controls is the same as before (presentation-only markup adds no focus stop) and every key command that worked still works.
6. **Given** the dashboard, the trip page, Notifications, trip sharing, and every other page that is not in scope, **When** they render at 360px and 1280px, **Then** they look and measure exactly as before this feature.

---

### User Story 2 - The Trips list is a calm grid of cards on a phone and a desktop (Priority: P1)

A traveler opens Trips on a phone and sees one airy card per trip with the name, dates, a short description, and its badges, in a single column, with a scope switch and filters that are easy to tap. On a tablet and a desktop the same cards form two and then three columns, like the Your trips area on Home.

**Why this priority**: The Trips list is the main door to every trip, and it is the first of these pages a family opens.

**Independent Test**: Open `/trips` as a signed-in traveler with several trips (including one with a very long name and description, one with no description, and one shared with you as Viewer) at 320px, 360px, 768px, 992px, and 1280px, in Day and Night, in My trips and in Shared with me, with and without filters, and on a second page of results. Compare column counts, card height, and tap targets; open a trip from each card.

**Acceptance Scenarios**:

1. **Given** the list has results, **When** it renders, **Then** the cards are in one column below 768px, two columns from 768px to 991px, and three columns from 992px, matching the Home dashboard grid, with cards in one row the same height and a gap of at least `--tp-space-3` between them.
2. **Given** a trip card, **When** it renders, **Then** it uses the raised surface, 1px border, `--tp-radius-lg`, and `--tp-shadow-1`; the trip name is set in the display face; the dates are in tabular numerals; the badges (item count, Owned, Shared, Collaborator, Viewer) carry their text; and the whole card is one link at least 44px high.
3. **Given** a trip name of 150 characters or one unbroken 80-character string, **When** the card renders at 320px, **Then** the name wraps to at most two lines and then ends with an ellipsis, its full text stays in the title attribute, and nothing leaves the card; the description clamps at two lines as today; the badge row wraps inside the card.
4. **Given** a card, **When** the pointer rests on it or keyboard focus is on it, **Then** it shows a border tint and, for the keyboard, the 046 focus ring (never clipped by the grid), so hover is never the only cue.
5. **Given** the scope switch, **When** it renders at 320px and at 200% text, **Then** the two links share the width, wrap their labels, are at least 44px high, and the current link is marked by `aria-current="page"` and a filled style (not color alone).
6. **Given** the filter form, **When** it renders at any width, **Then** the search field, the two date fields, and the Apply and Clear buttons are each at least 44px high (the buttons also 44px wide) and wrap inside the page, with the layout rules as today: the search field on its own row below 992px, the two dates side by side at half width each at every width, the two buttons after them, and all of it on one row from 992px.
7. **Given** a trip list with no trips, the Shared scope with none shared, filters that match nothing, an invalid filter, loading, or a load failure, **When** the page renders, **Then** each state has its existing copy and role, and shares one pattern: a raised surface with `--tp-radius-lg`, an icon with the text, and the same spacing as the dashboard's empty states; the first-run state keeps "Create your first trip" at 44px or more.
8. **Given** more than one page of trips, **When** the pager renders, **Then** "Page X of Y (N trips)" reads in full, and Previous and Next are at least 44px high with a disabled state that is shown by more than color.
9. **Given** the list at any of these widths, **When** the user reads it, **Then** no wide table appears, there is no state label on the card (see Clarifications), and the order, filters, and paging are exactly as before.
10. **Given** the dashboard Your trips rail, **When** it renders after this feature, **Then** it is unchanged (the shared trip card keeps its own rules there).

---

### User Story 3 - Favorites is readable on a phone without a wide table (Priority: P1)

A traveler opens Favorites on a phone and reads each saved place as a card with its name, address, city, and country, and can select, open, edit, and delete without sideways scrolling. On a desktop it is the same real table with the same columns, with room to breathe.

**Why this priority**: Favorites is where places are kept for the next trip, it is often opened on a phone, and its five-column table is the densest thing left in the app.

**Independent Test**: Open `/favorites` with several favorites (including one with a 150-character name, one with a web link as its address, one with no address, and one with no city and country), then with none, then with a search that matches none, at 320px, 360px, 768px, and 1280px in Day and Night, and at 200% text. Select two, delete them through the dialog, open a place on the map, and follow Edit. Run the accessibility scan and read the 360px list with a screen reader.

**Acceptance Scenarios**:

1. **Given** a width of 768px or more, **When** the list renders, **Then** it is a real table with the same columns (select, Name, Address, City, Country) in the same order, with sentence-case semibold headers of at least `--tp-text-sm`, rows with at least `--tp-space-3` of vertical padding on each side and 1px `--tp-border` dividers, no alternating row background, and a `--tp-hover` tint on hover and on keyboard focus within the row (focus also shows the 046 ring on the control).
2. **Given** a width below 768px, **When** the list renders, **Then** each favorite is a stacked card using only CSS: the checkbox sits alone in the top-left corner, the name (a link to Edit, wrapping in full) is directly below it, the address (a full-width control that opens the map and wraps) is directly under the name, and City and Country share one muted line with no visible captions (the column headers still name the cells for assistive technology); an empty City or Country takes no space.
3. **Given** a width below 768px, **When** the page renders at 320px and at 200% text, **Then** neither the page nor the list scrolls sideways, long values wrap, and every filled value of every favorite is visible; no information is lost.
4. **Given** a width below 768px, **When** assistive technology reads the list, **Then** it is still exposed as a table with five column headers, row groups, rows, and cells in column order (explicit roles in the markup keep this when the cells are displayed as blocks), the stacked captions are not announced a second time on top of the column headers, and the accessibility scan reports no violation.
5. **Given** a width below 768px, **When** the list renders, **Then** "Select all" stays visible and usable with a visible text label and a 44px target (it is not hidden with the other column headers), each row's checkbox has a 44px by 44px activatable area, and the selected state is shown by the checked box and a tint, not by color alone.
6. **Given** the toolbar (search, New, Delete), **When** it renders, **Then** the search field and both buttons are at least 44px high; Delete stays disabled until something is selected and shows its count as before; at 768px and wider the toolbar stays reachable while a long list scrolls, sits directly under the page chrome with no gap and no overlap, and never paints above the bottom bar, the sidebar, the drawer, a notice, or a dialog; below 768px it scrolls with the page.
7. **Given** the Favorites and Import tab strip, **When** it renders at 320px and at 200% text, **Then** each tab is at least 44px high, the strip wraps instead of overflowing, the current tab is marked by `aria-current` plus a visible shape or weight, and the favorite count badge and the import badges (to review, in progress, failed) keep their text.
8. **Given** the empty list, the empty search result, and the saved-or-removed notice, **When** they render, **Then** they keep their copy and roles and use the shared empty-state pattern; "Add your first favorite" and the notice's dismiss button are at least 44px.
9. **Given** the address control, **When** the address is a web link ("Unmatched Destination - Click here to view"), is empty ("View on map"), or is a normal address, **Then** it shows the same text as before and opens the same map dialog; the dialog, its actions, and its confirmation are unchanged and work from the stacked card.

---

### User Story 4 - Draft review is calm, grouped, and readable on a phone (Priority: P1)

A traveler opens the Inbox and sees drafts grouped as Ready to add, Needs a choice, and Needs details, each group with a count, each draft a clear card with one sentence that says what to do next and three easy buttons. On a phone the cards stack and the buttons fill the width.

**Why this priority**: The Inbox is where forwarded bookings become itinerary items, and its review cards are dense text with small controls.

**Independent Test**: With drafts of every kind (a ready item, an item needing a leg choice with several long-named candidates, an item missing its start, an item outside every trip's dates, a travel leg with origin and destination, a draft with a refusal message, and a draft with every optional field empty), open `/inbox/drafts` at 320px, 360px, 768px, and 1280px in Day and Night. Read each card at 320px, use every button, and run the accessibility scan.

**Acceptance Scenarios**:

1. **Given** drafts in several groups, **When** the page renders, **Then** each group has a heading (display face, at least `--tp-text-lg`) with its count as a pill badge, groups are separated by at least `--tp-space-5`, drafts inside a group by at least `--tp-space-3`, and the group heading and the "Add N ready items" button wrap together at 320px without overflow.
2. **Given** the page, **When** it renders, **Then** each draft card is the raised surface (1px border, `--tp-radius-lg`, `--tp-shadow-1`) and there is no second framed card around the groups: the draft cards are the only raised surfaces on the page, and the page header, toolbar, and groups sit directly on the page background.
3. **Given** a draft card, **When** it renders, **Then** the title leads in the display face and wraps in full, followed by its kind badges (Trip leg with its transport mode, or the item type), then the route or location, the start and end with their zone, the confirmation code, and the confidence, in small muted text with icons where they exist today; every optional line is omitted when empty; no line is clipped at 320px; long titles, locations, and codes wrap.
4. **Given** each draft, **When** it renders, **Then** it carries one status sentence with its icon (success when ready, info when the traveler must choose, warning when details are missing), set as a soft tinted line using only token pairs that already meet 4.5:1 in both themes, with the same text as today; the sentence is not shown by color alone.
5. **Given** a draft whose leg choice is ambiguous, **When** it renders at 320px, **Then** the visible "Trip leg" label, the select, and its options (long trip, leg, and date window text) fit the card width with the select at least 44px high and nothing overflowing.
6. **Given** a draft, **When** its actions render, **Then** Add to itinerary, Edit, and Discard keep their labels, hidden title suffixes, and `aria-describedby`; at 576px and wider they sit beside the details as a column, and below 576px they fill the card width, all at least 44px high with comfortable spacing; a disabled Add shows a clear disabled state that still reads.
7. **Given** a refusal message on a draft, **When** it shows, **Then** it sits inside that draft's card with its `alert` role, a danger surface, and an icon or the existing text, at the same place as before.
8. **Given** the toolbar (Refresh, History), **When** it renders, **Then** each control is at least 44px high and wide enough to wrap safely, and the controls keep their text or hidden text.
9. **Given** no drafts, loading, or a load failure, **When** the page renders, **Then** each state keeps its copy, link ("See processed emails"), and role, and uses the shared empty-state pattern.
10. **Given** the bulk-add dialog and the discard dialog, **When** they open, **Then** they are unchanged, and the cards behind them stay readable when they close.

---

### User Story 5 - Inbox history is readable on a phone (Priority: P2)

A traveler opens History and reads each received email as a card with its subject, sender, arrival time, and processing status, and can re-process a failed one with a single tap. On a desktop it is the same real table, airier.

**Why this priority**: History is opened less often than drafts, but its five-column table forces sideways scrolling on a phone.

**Independent Test**: Open `/inbox/history` with emails in every status (Parsed, Failed, Unsupported), one with a 150-character subject and one with a long sender address, then with none, at 320px, 360px, 768px, and 1280px in Day and Night. Re-process a failed email.

**Acceptance Scenarios**:

1. **Given** a width of 768px or more, **When** the table renders, **Then** it keeps its columns (Subject, From, Received, Status, and the action column) and its label "Inbox email history", with the same airy table rules as Favorites: semibold sentence-case headers, at least `--tp-space-3` row padding, soft dividers, no alternating background, hover tint, and tabular numerals for the received time.
2. **Given** a width below 768px, **When** the table renders, **Then** each email is a stacked card using only CSS with the subject leading and wrapping in full, then From, Received, and Status as caption and value pairs from each cell's `data-label`; the re-process control sits within the card and is at least 44px by 44px; no horizontal scroll occurs at 320px or at 200% text.
3. **Given** a width below 768px, **When** assistive technology reads the table, **Then** the table, column headers, rows, and cells are still exposed in column order, the captions are not announced twice, and the accessibility scan reports no violation.
4. **Given** an email status, **When** it renders, **Then** it shows the status text with an icon (never color alone) using the existing success, danger, and warning token pairs, and keeps its accessible name.
5. **Given** a long subject or sender (150 characters, or an unbroken 80-character string), **When** it renders at 320px, **Then** it wraps inside its card and the page keeps no sideways scroll.
6. **Given** no emails, loading, or a load failure, **When** the page renders, **Then** each state keeps its copy and role and uses the shared empty-state pattern.

---

### User Story 6 - The four pages feel like one family (Priority: P2)

A traveler moving between Trips, Favorites, Inbox, and History finds the same header, the same spacing, the same cards, the same buttons, and the same empty states, in the same Trailhead look as Home and the trip page.

**Why this priority**: Consistency is what makes the app feel finished; each page alone could be tuned and still disagree with its neighbors.

**Independent Test**: Open the four pages in order at 360px and 1280px in Day and Night. Compare the header band, the gap under it, the surface treatment, the button sizes, the empty states, and the bottom clearance.

**Acceptance Scenarios**:

1. **Given** each of the four pages, **When** it renders, **Then** the page header is the standard one: the title is `--tp-text-lg` (18px) on one line, the band is at least 4rem (64px), the breadcrumb and subtitle are unchanged, and the measurements are identical to before this feature.
2. **Given** the four pages, **When** they render, **Then** the gap under the header, between blocks, and inside cards come from the spacing tokens and agree with each other and with the dashboard (at least `--tp-space-4` between stacked blocks below 768px and `--tp-space-5` from 768px).
3. **Given** the 047 bottom bar below 768px, **When** any of the four pages is scrolled to its end, **Then** its last element (the last card or row, the pager, or the empty state) is fully visible above the bar, using the existing content bottom space with no new fixed offset.
4. **Given** the sidebar at 992px and wider (expanded or rail) and the drawer toggle between 768px and 991px, **When** the pages render, **Then** the cards and tables fit the content area with no sideways page scroll.
5. **Given** any two of the four pages, **When** the same kind of control appears (a filled primary action, an outline secondary action, an outline danger action, an icon-only action, a count badge, a status line), **Then** it has the same size, radius, weight, and colors on both.

---

### User Story 7 - It still works for every person and condition (Priority: P2)

Whoever opens these pages (with a screen reader, a keyboard, forced colors, reduced motion, bigger text, dark mode, a narrow phone, or a printer) gets pages that are readable and operable.

**Why this priority**: The 039 gates apply to any UI change, and tables turned into cards are the place semantics are easiest to lose.

**Independent Test**: Run the accessibility scans on `/trips` (My trips and Shared with me), `/favorites`, `/inbox/drafts`, and `/inbox/history` in Day and Night at 360px and 1280px, then repeat with forced colors, reduced motion, and 200% text, and print each page.

**Acceptance Scenarios**:

1. **Given** the four pages in Day and Night at 360px and 1280px, **When** the accessibility scan runs on each (and on both Trips scopes), **Then** it reports no serious or critical violation and adds no exclusion.
2. **Given** forced-colors mode, **When** the pages render, **Then** cards, stacked rows, table dividers, the scope switch, tabs, badges, status lines, and selected rows keep visible boundaries using system colors, and current, selected, and focus states remain distinguishable.
3. **Given** a reduced-motion preference, **When** the pages render and change state, **Then** no new animation plays, and the card lift that exists today is the only motion and runs only inside the no-preference query.
4. **Given** text at 200% or a 320px viewport, **When** any of the four pages renders in any state, **Then** text is not clipped or overlapped, long text wraps, and there is no sideways page scroll.
5. **Given** Day and Night, **When** the pages render, **Then** every text pair is at least 4.5:1 and every non-text, state, and focus pair at least 3:1, using only tokens.
6. **Given** a browser print of any of the four pages, **When** it prints, **Then** the printed output is the same as before this feature.

---

### Edge Cases

- **Very long names**: A trip name, trip description, place name, address, draft title, location, confirmation code, email subject, or sender, or one unbroken 80-character string, wraps or clamps inside its container at 320px; clamped text keeps its full value in a title attribute or in place; no sideways scroll.
- **Zero results, one result, many items**: The empty, no-match, and first-run states render in the shared pattern; a single trip card or favorite does not stretch or leave a broken grid; a list of 100 trips (page size 100), several hundred favorites, or 50 drafts renders without clipping and without script (the stacking is CSS only).
- **Trip with no description**: The card keeps "No description yet." in muted italic and the same height as its neighbors.
- **Shared trips**: Viewer and Collaborator badges keep their text; no control appears that the user could not use before.
- **Second page of results, filters applied, scope switch**: The query values, the filters kept on switch, and the paging text are unchanged.
- **Invalid filter values and an unbroken 100-character search**: The error message and the "Correct the filter values" status wrap at 320px.
- **Search field and date placeholders**: The overlaid "From date" and "To date" text stays readable (4.5:1), is not announced, and does not cover the picker.
- **Favorites with a web-link address, an empty address, or no city and country**: The address control keeps its text; empty cells show no lone caption and stay in the table tree.
- **Selection with a search filter**: Selected favorites that the search hides are not deleted (as today); the stacked list and the Delete count behave the same.
- **Import tab states**: The review badge, the progress spinner, and the failed badge keep their text and accessible names at 320px.
- **Drafts of every kind**: Item and travel-leg drafts; with and without location, route, start and end, confirmation code; matched, ambiguous, insufficient data, no leg covers, outside trip dates; with a refusal message; busy (every button disabled); the only draft; many drafts in one group; a group with one draft (no bulk button below two eligible).
- **Emails of every status**: Parsed, Failed (re-process shown), Unsupported (re-process shown); an empty subject keeps the other fields and the row.
- **200% text and 320px**: Cards and badges wrap; the tab strip, scope switch, and toolbars wrap; action buttons stay at least 44px high and full width where designed.
- **Forced colors**: Boundaries do not depend on background color; the selected favorite, the current scope link, the status lines, and the focus ring remain visible.
- **Dark mode**: Cards, badges, status lines, and tables use token pairs that meet their ratios; the soft status tints are not lighter than their text.
- **Print**: Each page prints as before; no new element appears in print (there is none new).
- **Reconnect and enhanced navigation**: Styles survive Blazor enhanced navigation and a dropped connection as the scoped styles do today.
- **Bottom bar hidden by text entry**: The reserved bottom space stays in place (unchanged from 047), so no content jumps when the search or a date field has focus.
- **Right-to-left**: Not required; logical properties are used where the surrounding styles already use them.

## Requirements *(mandatory)*

### Functional Requirements

**Behavior is frozen**

- **FR-001**: The feature MUST NOT change data, routes, query values (`q`, `from`, `to`, `scope`, `page`, `pageSize`, `returnUrl`), API calls or their number, filters, result order, paging, search, selection, bulk delete, the map dialog, import, refresh, leg choice, confirm, bulk add, discard, edit, re-process, notifications, sharing, dialogs and their copy, focus handling, or what a click, key, or form submission does. The Trips list has no sort control and none is added; the Favorites page has an Import tab and no export, and none is added.
- **FR-002**: Every existing element id, `data-testid`, `data-tp-*` attribute, `aria-label`, accessible name, link target, and visible text on the four pages MUST remain. Markup may gain presentation-only wrappers, classes, or attributes (for example explicit table roles and `data-label`); it MUST NOT lose or rename a hook, reorder focusable controls, or add a focus stop. Visual order MUST equal reading and focus order (no CSS reordering that diverges). Class names that existing tests read (for example `trip-card`, `trips-scope-switch`, `trips-filter-card`, `favorites-table`, `tp-card-table`, `table-striped`, `tp-table-card`, `draft-review-card`, `draft-review-actions`, `draft-review-status`, `draft-group`) MUST remain in the markup.
- **FR-003**: Existing behavior tests MUST stay unedited and green. A test that asserts an old presentation value (a size, a rule body, a markup shape) MAY change only when it is listed in the plan and the pull request description with its reason; where a markup-shape test can stay unedited by a different placement (for example keeping `table-striped` in the markup and removing the stripes in CSS), that placement MUST be preferred.
- **FR-004**: Pages and components that are not in scope MUST look and measure exactly as before: the dashboard and its trips rail, the trip page and its sections, Notifications, trip sharing, profile, the forms, and every other user of the shared trip card, `tp-table-card`, and `tp-card-table`. New rules MUST be scoped to hooks of the four pages (or to rules those pages alone use) so no other page changes.

**Page frame (all four pages)**

- **FR-005**: Each page MUST keep the standard page header: the shared heading component with the title at `--tp-text-lg` on one line, a band of at least 4rem, and the breadcrumb and subtitle as today. No page here MAY pass the wrapping-title option or override the heading size or band.
- **FR-006**: Spacing MUST come from `--tp-space-*` only and agree across the pages and the dashboard: at least `--tp-space-4` between stacked blocks below 768px and at least `--tp-space-5` from 768px, and at least `--tp-space-4` of padding inside cards.
- **FR-007**: Cards and panels MUST use the raised surface, 1px `--tp-border`, `--tp-radius-lg`, and `--tp-shadow-1`. No page MAY show a card framed inside another card.
- **FR-008**: The empty, no-results, first-run, loading, and failure states of all four pages MUST share one presentation: a raised surface with `--tp-radius-lg`, an icon with the text, and the spacing of the dashboard's empty states. Each state MUST keep its copy, its role (`status` or `alert`), and its actions, and a first-run action MUST be at least 44px high. No new copy, skeleton, or control is added.
- **FR-009**: Every button, link styled as a button, form field, select, tab, scope-switch link, and pager link on the four pages MUST be at least `--tp-target-min` high at every width, and icon-only controls at least `--tp-target-min` wide. A checkbox MUST have an activatable area of at least 44px by 44px below 768px and at least 24px by 24px from 768px. The one stated exception: the Favorites place-name link and address button in the table from 768px are small inline links with a 24px minimum target (44px below 768px, in the stacked state). Plain text links inside a sentence MUST be at least 24px high.
- **FR-010**: Each page MUST fit the 047 bottom bar by using the existing content bottom space (no new fixed offsets), and fit the sidebar states (rail and expanded from 992px, drawer from 768px to 991px) with no sideways page scroll.
- **FR-011**: Long text (names, descriptions, addresses, locations, codes, subjects, senders, options) MUST wrap or clamp inside its container at 320px with no sideways page scroll and no loss of the full value (in place or in a title attribute).
- **FR-012**: Icons MUST come from the existing icon component; no emoji is used as an interface icon; no pink or purple is introduced (the chrome stays inside the palette hue band).

**Trips list and My trips / Shared with me**

- **FR-013**: The result grid MUST have one column below 768px, two from 768px, and three from 992px, the same breakpoints and column counts as the dashboard rail grid, with cards in a row of equal height and a gap of at least `--tp-space-3`. It MUST NOT be a table.
- **FR-014**: A trip card MUST use the card surface in FR-007, padding of at least `--tp-space-4`, the name in the display face, the dates in tabular numerals, the item-count and access badges as text, and one link target covering the whole card. Presentation SHOULD be done by CSS scoped to the list; the card markup, its `HeadingId` link naming, and its tests MUST stay as they are unless a minimal change is justified in the plan and its tests are listed (FR-003).
- **FR-015**: In the list, a trip name MUST wrap to at most two lines and then clamp with an ellipsis, with the full name in its title attribute; the description MUST clamp at two lines and an absent description MUST keep "No description yet." in muted italic; the badge row MUST wrap inside the card. The dashboard rail keeps its own name rule.
- **FR-016**: A card MUST show a hover border tint and, on keyboard focus, the 046 focus ring (not clipped by the grid); any lift MUST run only under `prefers-reduced-motion: no-preference`.
- **FR-017**: The card MUST NOT show a trip state label (in progress, upcoming, past); see Clarifications.
- **FR-018**: The scope switch MUST keep its two links, labels, `title` text, `aria-current`, filled current link, and placement; it MUST share the available width, wrap its labels, and be at least 44px high at 320px and at 200% text.
- **FR-019**: The filter form MUST keep its controls, labels, placeholders, `title` attributes, and layout rules (search on its own row below 992px, the two dates side by side at half width each at every width, all controls on one row from 992px), gain the Trailhead surface and field styling, and make every field and both action buttons at least 44px high at all widths. The date placeholders MUST stay at least 4.5:1.
- **FR-020**: The pager MUST keep its text and links; Previous and Next MUST be at least 44px high and show their disabled state by more than color.
- **FR-021**: The Trips list MUST NOT scroll the page sideways at 320px or at 200% text in either scope and in any state (the 049 fix stays fixed); the plan MUST keep the existing test that pins it.
- **FR-022**: The tips tiles under the list MUST use the same surface and radius tokens, and the first-run state MUST keep its illustration, copy, button, and tips.

**Favorites**

- **FR-023**: The Favorites and Import tab strip MUST keep its links, counts, badges, and `aria-current`, be at least 44px high per tab, wrap instead of overflowing, and mark the current tab by shape or weight in addition to color.
- **FR-024**: The toolbar MUST keep its search field, New, and Delete controls, and Delete MUST keep its disabled state and count; the search field and the buttons MUST be at least 44px high. From 768px the toolbar MAY stay sticky only if it sits directly beneath the page chrome (no gap showing content above it, no overlap), reads its layer from the `--tp-z-*` scale (no literal `z-index`) below the bottom bar, sidebar, drawer, notices, and dialogs; below 768px it MUST scroll with the page.
- **FR-025**: From 768px the list MUST remain a real table with the same columns in the same order and the airy rules of FR-028; the select column MUST stay the first column.
- **FR-026**: Below 768px each favorite MUST be a stacked card by CSS only: the select checkbox and the name (the Edit link, wrapping in full) lead, the address control follows at full width, and City and Country follow as caption and value pairs from each cell's `data-label`; an empty cell MUST keep its place in the accessibility tree and take no visible space; there MUST be no horizontal scroll at 320px or 200% text.
- **FR-027**: Below 768px the table semantics MUST remain exposed (table, five column headers, row groups, rows, cells in column order); explicit roles MAY be added to the markup for this; the stacked captions MUST NOT be announced in addition to the headers; "Select all" MUST stay visible with a visible text label (a real text element, not CSS-generated text) and a 44px target (it MUST NOT be hidden with the other headers); the technique and its caveats MUST be recorded in the plan and verified with an accessibility scan and a tree check.
- **FR-028**: Table rules (Favorites and History, from 768px): sentence-case semibold header of at least `--tp-text-sm` (not small capitals with letter spacing), vertical cell padding of at least `--tp-space-3` on each side, 1px `--tp-border` dividers, no alternating row background (the stripe class MAY stay in the markup if its effect is removed in CSS), a `--tp-hover` tint on row hover and keyboard focus within the row, tabular numerals for dates, and a one-line row at least 3rem high. A table that cannot fit its columns MAY scroll inside its own focusable, named region from 768px up; the page MUST NOT scroll sideways and no column MAY be hidden or reordered.
- **FR-029**: The selected state of a favorite MUST be shown by the checked box and a tint (never color alone); the address control MUST keep its three texts and open the same map dialog; the map dialog and its confirmation MUST be unchanged.

**Inbox draft review**

- **FR-030**: The draft cards MUST be the only raised surfaces on `/inbox/drafts`: the surrounding card frame MUST NOT show a border, shadow, or fill of its own, and the page toolbar, the groups, and the states MUST sit on the page background. The existing wrapper markup MUST remain (FR-002).
- **FR-031**: Each readiness group MUST keep its heading text, count badge, `data-testid`, and order, and MUST show the heading in the display face at least `--tp-text-lg` with the count as a pill; the group header MUST wrap its heading and its "Add N ready items" button at 320px; groups MUST be separated by at least `--tp-space-5` and drafts within a group by at least `--tp-space-3`.
- **FR-032**: A draft card MUST show, in this order and omitting any empty line, the title (display face, wrapping in full), the kind badges, the route or location, the start and end with their zone, the confirmation code, the confidence, the refusal message, the leg chooser, and the status sentence; secondary lines use the muted text token at 4.5:1; every line wraps at 320px.
- **FR-033**: The status sentence MUST keep its text, icon, `role="status"`, `data-placement`, `data-tone`, and `id`, and be presented as a soft tinted line with the success, info, or warning icon using existing token pairs that meet 4.5:1 for text and 3:1 for the icon in both themes.
- **FR-034**: The leg chooser MUST keep its label, options, and disabled-while-busy behavior; the select MUST be at least 44px high and never wider than its card, with long option text wrapping or truncating inside the control at 320px.
- **FR-035**: Card actions MUST keep their labels, hidden title suffixes, titles, and `aria-describedby`; at 576px and wider they MUST sit beside the details in one column without squeezing the details below 14rem (otherwise they drop beneath), and below 576px they MUST fill the card width; each MUST be at least 44px high with at least `--tp-space-2` between them; the disabled state MUST remain legible.
- **FR-036**: The toolbar (Refresh, History) MUST keep its text or hidden text and its placement, and each control MUST be at least 44px high; the bulk-add and discard dialogs, the per-draft refusal, the success and warning notices, and the progress line MUST be unchanged.

**Inbox history**

- **FR-037**: From 768px the history table MUST keep its columns, label "Inbox email history", and the empty action column, with the table rules of FR-028.
- **FR-038**: Below 768px each email MUST be a stacked card by CSS only with the subject leading and wrapping in full, then From, Received, and Status as caption and value pairs from each cell's `data-label`; the re-process control (shown only for Failed and Unsupported) MUST stay inside the card at least 44px by 44px with its name "Re-process"; the table semantics rules of FR-027 apply (the select-all rule does not).
- **FR-039**: The status MUST be shown as text with an icon in the existing success, danger, and warning token pairs, keeping its accessible name; the received time MUST be in tabular numerals.

**Cross-cutting**

- **FR-040**: Every color MUST come from tokens (no raw color outside `tokens.css`); vendored Bootstrap and the stylesheet order (`bootstrap.min.css`, `leaflet.css`, `tokens.css`, `bootstrap-bridge.css`, `base.css`, `components.css`, `trip-surfaces.css`, `dashboard.css`, `list-pages.css`, `app.css`, scoped bundle) MUST remain untouched and in order (`list-pages.css` is the one new sheet); Bootstrap utilities and components MUST be preferred over custom CSS; `!important` MUST NOT be added except to beat a vendor `!important` with a reason on the same line; no Sass, font, or dependency is added. A new non-color token MAY be added to `tokens.css`; a new color token MUST be avoided and, if unavoidable, MUST exist in both themes with its RGB companion and be recorded in the 046 palette contract and its sync test.
- **FR-041**: Day and Night MUST both work: every text pair at least 4.5:1 and every non-text, state, and focus pair at least 3:1.
- **FR-042**: Under `forced-colors: active`, cards, stacked rows, dividers, the scope switch, tabs, badges, status lines, selected rows, and the focus ring MUST keep visible boundaries using system colors only. Under `prefers-reduced-motion: reduce` no new motion MUST run; any transition MUST use the motion tokens only inside the no-preference query.
- **FR-043**: At 320px and at 200% text none of the four pages MAY scroll the page sideways in any state (tables that scroll do so inside their own focusable, named region).
- **FR-044**: Print output of all four pages MUST be unchanged; stacked-card rules MUST apply on screen only.
- **FR-045**: `docs/design/design-system.md` MUST be updated with the list-page rules (the Trips grid, the airy table and its stacked form, the shared empty-state pattern, the review-card presentation, and the page-frame rules); the section "Review cards and bulk actions" and "Page actions and navigation" MUST stay consistent with it. This is implementation work, not part of this specification step.

**Quality gates**

- **FR-046**: Static tests MUST cover: no raw colors; the tokens-only and no-new-`!important` rules for the new styles; the Trips grid breakpoints and gap; the name and description clamps; the 44px rules for the filter form, scope switch, tab strip, toolbars, pager, and card actions; the table rules (no stripes, header size and weight, padding, tabular numerals); the stacked-card blocks and their `data-label` captions for Favorites and History; the group, card, and status-line rules; the scoping rule (nothing leaks to out-of-scope pages); the standard-header rule; the forced-colors and reduced-motion blocks; and the contrast of every pair introduced or changed in both themes (extending the existing palette contrast tests).
- **FR-047**: Component tests MUST cover that every existing hook (ids, test ids, `data-*`, accessible names, class names listed in FR-002) is still rendered on each page, the new presentation attributes (roles, `data-label`) are present and correct, and the document order of focusable elements is unchanged.
- **FR-048**: Browser tests MUST cover, signed in (skipping without storage state per repo convention): the four pages at 360px, 768px, and 1280px; the Trips columns at each breakpoint and the card heights; target sizes; the stacked Favorites and History cards and their accessibility trees; the draft cards of every kind at 320px; no sideways scroll at 320px and at 200% text on each page and each state that can be reached; accessibility scans of `/trips` (both scopes), `/favorites`, `/inbox/drafts`, and `/inbox/history` at 360px and 1280px in both themes with no new exclusions; and before and after measurements (columns, card and row heights, target sizes, header size and band, request counts) recorded in the quickstart. Cases that need data the account lacks (favorites, a failed email, drafts of a kind) MUST create it in a disposable way or skip with a stated reason; the shared fixture trip is never modified.
- **FR-049**: A manual pass at 360px, 768px, and 1280px in both themes MUST be recorded in the feature's quickstart during planning.

### Out of Scope

- The dashboard and Home (048), the trip page and its sections (049), the navigation shell, the sidebar, and the bottom bar (047).
- Forms and gradual form disclosure (skipped), the New and Edit pages of trips and favorites, the Import page, and the draft editor.
- The notifications page, the profile pages, the Currency converter, FAQ, and About.
- New features, new data (including a trip state label or a trip reference time zone on the list), the data model, the API, authorization, and new routes.
- Changing sort, filter, search, or paging semantics; adding a sort control or an export.
- The map provider or the map dialog's own layout.
- Rewording copy, including the existing "N itinerary items" count text.
- The print layout.

### Key Entities

- **Trip summary**: Name, dates, description, item count, and the user's access (owner, collaborator, or viewer), as listed today. Read only here.
- **Favorite destination**: A saved place with name, address, city, and country, and the import state of the open import. Read only here.
- **Inbox email**: A received message with subject, sender, received time, and processing status (Parsed, Failed, Unsupported). Read only here.
- **Parsed item draft**: A proposed item or travel leg from an email, with its readiness group (Ready to add, Needs a choice, Needs details), status sentence, and placement. Read only here.
- **Design token**: A named color, size, radius, shadow, layer, or motion value in `tokens.css` that all presentation reads.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On `/trips` (My trips and Shared with me), `/favorites`, `/inbox/drafts`, and `/inbox/history` at 320px, 360px, 768px, and 1280px in Day and Night, and at 320px with 200% text, the page never scrolls sideways (scroll width no greater than client width) in the loading, empty, no-match, error, and filled states that can be reached.
- **SC-002**: 100% of existing behavior tests pass without edits; every edited test is one that asserted an old presentation value and is listed with its reason; the existing browser flows for Inbox review, Favorites, trips, and the dashboard pass unchanged.
- **SC-003**: The Trips list shows 1 column at 320px, 360px, and 767px, 2 at 768px and 900px, and 3 at 992px and 1280px; the cards in a row have identical height; and the dashboard rail at the same widths measures identically to before this feature.
- **SC-004**: At 360px every button, field, select, tab, scope-switch link, and pager link on the four pages measures at least 44px high (icon-only controls 44px wide), every checkbox has a 44px by 44px activatable area, and at 1280px the Trips filter fields and buttons also measure at least 44px high.
- **SC-005**: At 360px a favorite with every field filled shows its name, address, city, and country with none clipped and no table-wide horizontal scroll; at 1280px the table has the same five columns in the same order, a one-line row at least 3rem high, and no two adjacent rows differ in background at rest; the same holds for an inbox email with the subject, From, Received, and Status.
- **SC-006**: At 320px every draft card of the seeded kinds shows its title, kind badges, status sentence, and three actions, each action at least 44px high and the full card width; the count in each group heading equals the number of cards in that group; and no card or leg select is wider than its container.
- **SC-007**: The accessibility scans of `/trips` (both scopes), `/favorites`, `/inbox/drafts`, and `/inbox/history` in Day and Night at 360px and 1280px (20 combinations) report 0 serious or critical violations and 0 new exclusions.
- **SC-008**: The raw-color scan finds 0 literals outside `tokens.css`; 0 new color tokens are added (or each one is recorded with both themes and its RGB companion); the vendored Bootstrap files are byte-identical to `main`; the stylesheet-order test passes; and 0 dependencies and fonts are added.
- **SC-009**: Every token-level contrast pair introduced or changed (status lines, muted secondary text on the raised surface, badges and status chips, table header and divider, tab and scope-switch states, date placeholders, disabled buttons) meets its threshold in Day and Night, enforced by tests.
- **SC-010**: With forced colors on, every card, stacked row, divider, tab, scope link, badge, status line, and selected row shows a boundary; with reduced motion on, 0 new animations run; the print output of each page is identical to `main`.
- **SC-011**: The feature adds 0 network requests, 0 routes, and 0 API, database, or authorization changes; each page makes the same number of requests as before.
- **SC-012**: On all four pages at 360px and 1280px the page title computes to 18px, the header band is at least 64px, and both match the measurements taken before this feature.
- **SC-013**: With the Notifications page, the dashboard, and the trip page measured at 360px and 1280px before and after, 0 differences are found.
- **SC-014**: The manual pass at 360px, 768px, and 1280px in both themes is recorded in the quickstart with no open defect.

## Assumptions

- **Trip state label skipped**: The list data holds dates but no reference zone, so any state label would need a "today" rule that can disagree with the dashboard at day boundaries (048 research). The brief allows skipping when it cannot be derived from data already on the page; adding the zone is a data and API change and is out of scope.
- **Existing grid already matches**: The Trips list already places cards at one, two, and three columns at the same breakpoints as the dashboard rail, so the change is surface, spacing, and type, not a new layout. The gap is set to at least the dashboard's, which is slightly smaller than the current gutter; matching the dashboard is the intent.
- **Favorites keeps its table at 768px and up**: The real markup is a five-column table with a select column, bulk selection, and sorting by the server's order. A table is the right shape for scanning many saved places on a desktop, and cards on a phone follow the 049 approach (CSS only, explicit roles, empty-alt captions). The page has no export and no sort control today and none is added.
- **"Select all" stays visible on phones**: Hiding the whole header row (as the itinerary table does) would hide the select-all checkbox from sighted users. The first header cell therefore stays visible as a labelled control (a real visible text span, hidden from 768px) and the other four headers stay in the accessibility tree only.
- **Sticky toolbar**: The Favorites toolbar is sticky today with a literal offset and layer. It stays sticky from 768px only if it can sit directly under the real page chrome; below 768px, where two wrapped rows at large text would fill a quarter of the screen, it scrolls with the page. This is a deliberate presentation change worth review.
- **Inbox frame is flattened by CSS**: The draft cards sit inside a framed card today. Existing tests pin that wrapper markup, so the frame is neutralized visually (no border, shadow, or fill) rather than removed, which keeps FR-002 and avoids test edits.
- **Status lines reuse existing pairs**: The tinted status sentence uses the success, info, and warning soft backgrounds with their paired text colors that already back the `tp-badge-*` classes, so no new color token is needed.
- **Filter fields are 44px at every width**: Today the Trips filter fields are 31px from 768px and 44px below. Raising them to 44px at all widths follows the owner's "44px targets"; the small-field class stays in the markup because tests read it, and the size is set in CSS.
- **Icon-only toolbar buttons stay icon-only**: The Trips Apply and Clear buttons and the Refresh buttons are icon-only today with accessible names. Giving them visible text is a copy and layout change outside this brief, so they keep their form and gain size and focus styling only.
- **Known copy defect left alone**: The card says "1 itinerary items" for one item. Copy is frozen here; it can be fixed separately.
- **Data for browser tests**: The owner's development account already holds drafts and trip updates; favorites and emails of each status may need to be created in a disposable way or the cases skip with a reason. Seed scripts under `tests/TripPlanner.E2E.Tests/Seed/` will exist on `main` once the E2E seeds PR (#29) merges; this feature neither needs nor includes them.
- **Existing tests that change**: exactly two, each listed with its reason (FR-003): `FavoritesPageTests.SavedFavorites_RenderAsTable_AndNameOpensEditModalWithNotes` (the select header cell now holds the visible "Select all" span) and `BrandingPaletteCssTests.StylesheetsLoadInTheDocumentedOrder` (the pinned stylesheet order gains `dashboard.css` and `list-pages.css`). Tests that read `table-striped`, `favorites-table`, and `tp-table-card` stay unedited by keeping those class names (FR-002).
- **Branching**: Cut from `main` (which contains 046 to 049) and merged to `main` when complete; not stacked on the open PRs.
- **Manual checks**: Real-device checks (a phone in portrait, with larger text, and with a notched screen) supplement the emulated browser tests and are recorded in the quickstart during planning.
