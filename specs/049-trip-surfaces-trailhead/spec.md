# Feature Specification: Trip Surfaces in the Trailhead Look

**Feature Branch**: `049-trip-surfaces-trailhead` (cut from `main`, which already contains 046 and 047; features are not stacked, and this one does not depend on the open 048 branch)

**Created**: 2026-12-20

**Status**: Draft

**Depends on**: `007-trip-leg-events`, `009-timeline-leg-adjustments`, `014-timeline-date-navigation` (the timeline), `019-trip-location-maps` (the map), `027-table-trip-entry` (the itinerary table), `033-trip-detail-updates` (the updates card on Overview), `035-design-tokens-theme-engine` (tokens, layers, `--tp-target-min`), `038-trip-surfaces-refresh` (chips, stacked table, map theming), `039-accessibility-quality-gates` (scan and contrast tests), `045-trip-page-navigation` (Overview, Itinerary, and Map sections, header actions, Trips scope switch), `046-trailhead-identity` (palette, display face, shape scale, map tile filter), `047-mobile-bottom-nav` (bottom bar, `--tp-bottom-nav-offset`)

**Input**: User description: "Trip surfaces restyle (Trailhead), presentation only, mobile first. The user loves how the trip details experience works (overview, tabular layout of trip information, timeline visualization, map of all places) and wants it to keep working exactly the same; only appearance and presentation change. Restyle the Overview with Trailhead tokens and a calm hierarchy; keep the real tables with the same columns at 768px and up but make them less dense, and present each row as a stacked card below 768px with table semantics intact; restyle the timeline bands, gridlines, and day headers so items are legible at 360px and 1280px with every item color readable in both themes; restyle the map frame, controls, popups, and markers with tokens while keeping the existing light and dark tile filter. Also fix the known sideways scroll on the Trips list at 320px and at 200% text."

## Clarifications

### Session 2026-12-20 (owner-approved)

- **Map marker keyboard**: Markers open their popup by click and Enter exactly as today. Space does not open it today and is not added, because a behavior change is out of scope (FR-001).
- **Timeline label column**: The 168px label width at 576px and below that the CSS already declared never applied, because an inline `--ttl-label-w:220px` overrode it. This feature removes the inline value so 168px is real. It is a deliberate, owner-approved refinement of FR-019 (the label width at each breakpoint is no longer fixed at 220px on phones) and delivers FR-025. Item position, width, lane, row height, slot width, and track width are unchanged, and chips do not move relative to the time grid.

This is the fourth feature of the series that reshapes the app for families on phones (046 identity, 047 bottom navigation, 048 dashboard, 049 trip surfaces, 050 gradual forms). 046 gave every surface the Trailhead palette and type, but the trip page was only re-tinted: its tables are dense, its timeline chips are small and flat, its map frame is plain, and its overview reads as a stack of cards with no hierarchy. This feature gives the four things a family opens a trip for (what is on the trip, what happens when, where it is, and what changed) a calm, readable, phone-first presentation. It changes how they look and how they fit a screen. It changes nothing about what they do.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Everything on the trip page works exactly as it does today (Priority: P1)

A traveler who loves the trip page opens it after the change and finds every control, link, keyboard shortcut, and result where and as it was. Only the look is different.

**Why this priority**: The brief is "keep working exactly the same". A prettier page that moves or breaks one action is a failure, so this story guards every other one.

**Independent Test**: Run the full existing test suites for the trip page (component, API, and browser flows) with no edits to behavior tests. Then exercise by hand, at 360px and 1280px: open Overview, Itinerary (Table and Timeline), and Map; edit a leg and an item in the panel (1280px) and on the full page (360px); assign an unassigned item; step through days and use Jump to date in the timeline; open a map marker popup and follow Open item; share, print, and delete from More. Each does what it did before.

**Acceptance Scenarios**:

1. **Given** the trip page after this feature, **When** any existing behavior test (component, API, or browser) runs, **Then** it passes without edits; only tests that assert an old presentation value may change, and each such change is listed with its reason in the plan and the pull request description.
2. **Given** any trip, **When** the Overview, Itinerary (Table or Timeline), or Map section is opened by link, by the section tabs, or by a shared address with the same `tab`, `view`, `date`, and `edit` values as before, **Then** the same section, view, date, and panel open as before.
3. **Given** the trip page, **When** the user acts (edit, add, assign, expand or collapse a leg, step days, jump to a date, open a popup, share, print, delete, refresh the map), **Then** the request made, the result shown, the notice raised, and the place the user lands are the same as before this feature.
4. **Given** a keyboard user, **When** they tab through the trip page, **Then** the order of focusable controls is the same as before (new presentation-only markup adds no focus stops) and every key command that worked still works.
5. **Given** a trip, **When** the page is printed or opened as the print view, **Then** the printed output is unchanged.

---

### User Story 2 - The Overview is calm and readable at a glance (Priority: P1)

A traveler, or a family member on a phone at the airport, opens a trip and immediately sees what it is called, when it happens, and how big it is, in a clear order: title first, then dates, then counts, then the legs, updates, and sharing. Nothing is cramped, and a very long name does not break the page.

**Why this priority**: The Overview is the first thing opened for every trip and is where the Trailhead identity should feel most welcoming.

**Independent Test**: Open Overview for a typical trip, an empty trip, a trip with one very long name and description, and a trip shared with you as Viewer, in Day and Night at 360px and 1280px. In each, the title is the most prominent text, dates and counts follow, section order is title, dates, counts, section tabs, then content, and nothing overflows, clips unreadably, or overlaps.

**Acceptance Scenarios**:

1. **Given** the Overview, **When** it renders, **Then** the trip title is set in the display face and is the most prominent text on the page, followed by the description and travel dates, then key counts, then the section tabs, then the Travel Legs, Updates, and Sharing cards.
2. **Given** the Overview, **When** it renders, **Then** the primary pine color carries the main action and icons, the secondary lake color carries meta text (dates and count labels), and the marigold accent appears only as decoration (never to signal state), with every text pair meeting 4.5:1 in both themes.
3. **Given** a trip, **When** the Overview renders, **Then** key counts for legs and items are shown as chips with an icon and text (for example "3 legs", "12 items"), derived from trip data already loaded for the page, with correct singular and plural forms, and shown also at zero.
4. **Given** a trip with no legs and no items, **When** the Overview renders, **Then** the page shows the existing guidance and its Add leg action, the counts show zero, and the layout stays balanced with no empty gaps.
5. **Given** a trip name or description of 150 characters or more, or one unbroken 80-character string, **When** the page renders at 320px, **Then** the text wraps or clamps within its container, the full text stays available (wrapped in place, or through its title attribute when clamped), and there is no sideways scroll, clipping of actions, or overlap.
6. **Given** a trip shared with the user as Viewer or Collaborator, **When** the Overview renders, **Then** the access chip carries its text and an icon (never color alone), and no control the user could not use before appears.
7. **Given** the section tabs (Overview, Itinerary, Map), the Table and Timeline toggle, and the Add and More menus, **When** they render at 320px and at 200% text, **Then** each is at least 44px tall, wraps or shares the width without overflow, and the current section or view is marked by `aria-current` plus a visible shape or weight (never color alone).
8. **Given** the Overview cards (Travel Legs, Updates, Sharing), **When** they render, **Then** they use the airier spacing, card radius, border, and shadow tokens consistently, the leg list keeps its mode icon, dates, route or stay summary, and connector, and the Updates card keeps its behavior and categories (icon and label, as built in 038).

---

### User Story 3 - The itinerary table is easy to read on a phone and a desktop (Priority: P1)

On a desktop, a traveler reads the same real table with the same six columns, but each row has room to breathe, the header is easy to read, and the numbers line up. On a phone, each itinerary row is a labelled card with every detail visible, so nothing needs sideways scrolling and no column is lost.

**Why this priority**: The table is the densest surface, and phones are where families read it while travelling.

**Independent Test**: Open Itinerary (Table) for a trip with several legs, items with every column filled, items with empty columns, an unassigned item, and a very long title. At 1280px compare to the pre-change build; at 360px and 320px check each row card. Run the accessibility scan in both themes at 360px and 1280px, and read the table with a screen reader at 360px.

**Acceptance Scenarios**:

1. **Given** a width of 768px or more, **When** the table renders, **Then** it is a real table with the same six columns (Title, Location, Start, End, Confirmation, Cost) in the same order, the same leg headers, counts, add-item actions, and expand or collapse toggles.
2. **Given** a width of 768px or more, **When** the table renders, **Then** rows are less dense than before (vertical padding of at least `--tp-space-3` on each side), separated by soft 1px dividers, with no alternating row backgrounds, a header row at least `--tp-text-sm` in size and semibold (not small capitals with letter spacing), and Start, End, and Cost values set in tabular numerals so times and money align.
3. **Given** a row, **When** the pointer rests on it or keyboard focus is inside it, **Then** the row shows the hover tint; keyboard focus additionally shows the 046 focus ring on the focused control, so hover is never the only cue.
4. **Given** a width below 768px, **When** a leg's items render, **Then** each item is a stacked card using only CSS: the title (with its type icon) leads without a caption, and every other filled column appears as a caption and value pair (Location, Start, End, Confirmation, Cost) using the cell's existing `data-label`.
5. **Given** a width below 768px (down to 320px, and at 200% text), **When** the table renders, **Then** the page and the table region have no horizontal scroll, long values wrap, and every filled column for every row is visible; no column's information is lost.
6. **Given** a width below 768px, **When** a cell is empty, **Then** it is omitted from the card (nothing to show), and no caption appears alone.
7. **Given** a width below 768px, **When** assistive technology reads the table, **Then** it is still exposed as a table with six column headers, row groups, rows, and cells in column order (explicit roles stay in the markup and the stacked presentation keeps them exposed), the stacked captions are not announced a second time on top of the column headers, and the accessibility scan reports no violation.
8. **Given** a width below 768px, **When** the row actions render (the title link that edits an item, the leg title link, Add item, the leg expand toggle, and the Assign control and button for an unassigned item), **Then** each is at least 44px tall and the icon-only ones at least 44px wide.
9. **Given** the unassigned group or the "No items for this leg" and "No trip legs yet" states, **When** they render, **Then** they keep their copy, their warning or info icon plus text, and the in-place Assign control, restyled with tokens.
10. **Given** a width between 768px and the width at which six columns fit, **When** the table renders, **Then** it may scroll inside its own focusable region (as it does today) but the page never scrolls sideways; no column is hidden or reordered.

---

### User Story 4 - The timeline is legible on a phone and a desktop, for every item color (Priority: P1)

A traveler reads the day-by-day timeline at 360px or at 1280px. Leg bands, gridlines, day headers, and today's marker are clear, item chips are readable, and every one of the sixteen item colors stays readable in Day and Night.

**Why this priority**: The timeline is the unique view of the product and the hardest one to keep legible at phone widths and across user-chosen colors.

**Independent Test**: Open Itinerary (Timeline) for a trip with items in all sixteen colors, an item outside its leg, an unassigned item, and a very long item title, at 360px and 1280px in Day and Night. Every chip's title, icon, and boundary is legible, the outside-leg items show an icon and hidden text, and stepping and jumping through days works as before.

**Acceptance Scenarios**:

1. **Given** the timeline, **When** it renders, **Then** leg bands, gridlines (hour lines softer than day lines), day headers, hour labels, the corner cell, the sticky leg labels, and the Add leg and Add item controls are styled only with tokens, and the day header is visibly stronger than the hour labels.
2. **Given** the timeline, **When** it renders, **Then** every item chip keeps the same position, width, lane, and order as before (geometry is computed by the component from times and is unchanged); only typography, color, border, radius, and non-positional spacing change.
3. **Given** any of the sixteen item colors in Day and in Night, **When** a chip renders, **Then** its title text is at least 4.5:1 against the chip fill, its boundary (a 1px token border in addition to the 4px color edge) is at least 3:1 against the lane and band behind it, and its outside-leg icon and dashed outline are at least 3:1 against the chip fill; hover, focus, and selected states keep these ratios.
4. **Given** the item colors, **When** the feature ships, **Then** the sixteen swatch values, their tinted chip fills, the color picker, and the stored color names are unchanged; only text colors and borders may be adjusted to reach the ratios.
5. **Given** a chip, **When** its title is longer than the chip, **Then** it is cut with an ellipsis on one line, its full title stays available in its title attribute as before, and its type icon stays visible.
6. **Given** a chip, **When** it is hovered, keyboard-focused, or selected, **Then** the state is shown by a border and the 046 focus ring (drawn inside the scroll frame so it is never clipped), not by a brightness filter or color alone.
7. **Given** an item that falls outside its leg or is unassigned, **When** it renders, **Then** it keeps the warning icon, the hidden text "(outside leg range)", and a dashed outline, so the state is never color alone.
8. **Given** today falls within the trip's dates (using the same check the Jump to date menu uses for its Today shortcut), **When** the timeline renders, **Then** that day's header shows a visible "Today" marker (text plus a shape, with `aria-current="date"`); when today is outside the trip, no marker appears, and the Today shortcut and scrolling behave as before.
9. **Given** a width of 360px, **When** the timeline renders, **Then** the sticky leg-label column is 168px at 576px and below (which the earlier inline style prevented), so a usable part of the time track stays visible beside it, and horizontal scrolling happens only inside the timeline's own frame.
10. **Given** the timeline, **When** the user steps a day, jumps to a date, clicks a lane, or opens an item, **Then** the behavior, scroll position, and result are as before.

---

### User Story 5 - The map matches the app and fits the screen (Priority: P2)

A traveler opens the Map section on a phone or a laptop and sees all of the trip's places in a frame that matches the rest of the page, with controls and popups that look like the app in Day and Night, and a height that suits the screen.

**Why this priority**: The map is a favorite part of the trip page, and its default frame and markers look like a different product.

**Independent Test**: Open the Map section at 360×640 and 1280×800 in Day and Night. The frame, zoom controls, popup, attribution, and markers use the app's colors, radius, border, and shadow; the map height suits each screen; Tab moves through the page without getting stuck in the map; the bottom bar stays tappable when the page is scrolled over the map.

**Acceptance Scenarios**:

1. **Given** the Map section, **When** it renders, **Then** the frame (card) and the map canvas use the radius, border, and shadow tokens, the map's corners clip its content to the frame, and the canvas border uses a token, not a Bootstrap default.
2. **Given** a width below 768px, **When** the map renders, **Then** its canvas is at least 20rem tall and no taller than the viewport height minus the bottom bar (`--tp-bottom-nav-offset`), so the user can scroll the page above and below it; from 768px it grows with the screen (at least 30rem, and at least 480px on a 1280×800 window).
3. **Given** the map controls (zoom in and out) and the popup close button, **When** they render below 768px, **Then** each is at least 44px by 44px; elsewhere at least 24px; they use the raised surface, text, border, hover, and disabled tokens, and a visible focus ring.
4. **Given** a marker popup, **When** it opens, **Then** it uses the overlay surface, text, link, radius, and shadow tokens, fits inside the map at 320px, shows the same title, location, and Open item link as before, and the Open item link is at least 44px tall below 768px.
5. **Given** the map attribution, **When** it renders, **Then** the OpenStreetMap attribution text and link remain visible and unchanged, with at least 4.5:1 contrast against their backing in both themes.
6. **Given** the markers, **When** they render, **Then** they are drawn from the app's tokens (a primary fill with a surface-colored ring so they stand out on any tile, in both themes), sit at the same coordinates with the same popup anchor, and open their popup by click and Enter, as before; their activatable area is at least 44px by 44px below 768px and at least 24px by 24px elsewhere.
7. **Given** Day and Night, **When** the map renders, **Then** the existing tile filter mechanism is used (`--tp-map-tile-filter` set per resolved theme and applied only to the tile pane); no other provider, tile source, or library is introduced.
8. **Given** the map is on the page, **When** the page is scrolled so the map is under the 047 bottom bar, the sticky header, the sidebar, an open drawer, a notice, the chat button, or a dialog, **Then** none of the map's own layers or controls paint above them and the bar remains tappable.
9. **Given** keyboard use, **When** the user tabs through the page, **Then** focus enters the map (its container, controls, and markers as before), leaves it with Tab or Shift+Tab (it is never trapped), and the map keeps its accessible names (the "Trip map" section, the "Map of trip locations" canvas, the Refresh button).
10. **Given** the loading, failed, and no-locations states of the map, **When** they render, **Then** they keep their text and roles and use the alert, status, and card tokens; Refresh behaves as before; the map is correctly sized when its section is shown after being hidden.

---

### User Story 6 - The Trips list no longer scrolls sideways at 320px or 200% text (Priority: P2)

A traveler with a narrow phone, or with larger text turned on, opens the Trips list and can read and reach everything by scrolling down only.

**Why this priority**: This is a known defect on the trip surfaces that blocks the 320px reflow gate; it is small and belongs with this restyle.

**Independent Test**: Open `/trips` as a signed-in user at 320px, and at 360px with the text size at 200%, in My trips and Shared with me, with filters set, with a long trip name, with many badges, and in the empty, error, and loading states. The page does not scroll sideways and every control stays reachable.

**Acceptance Scenarios**:

1. **Given** `/trips` at 320px or at 200% text, **When** the page renders in either scope and in any of its states, **Then** the document does not scroll sideways (its scroll width is no more than its client width).
2. **Given** the scope switch (My trips, Shared with me), **When** it renders at 320px or at 200% text, **Then** the two links share the available width, their labels wrap rather than overflow, each is at least 44px tall, and the current link is marked by `aria-current` and more than color.
3. **Given** a trip card, **When** it renders with a long name and with several badges (item count, Owned or Shared, access level), **Then** the title and description wrap or clamp inside the card and the badge row wraps inside the card at 320px and at 200% text.
4. **Given** the filter row, **When** it renders at 320px or at 200% text, **Then** fields and actions wrap inside the page width and keep their 44px targets.
5. **Given** the Trips list at 768px and 1280px, **When** it renders, **Then** it looks and behaves as before (same cards, scope switch, filters, paging).

---

### User Story 7 - It still works for every person and condition (Priority: P2)

Whoever opens a trip (with a screen reader, a keyboard, forced colors, reduced motion, bigger text, dark mode, a notched phone, or a printer) gets a trip page that is readable and operable.

**Why this priority**: The 039 gates apply to any UI change, and the trip page has the most varied content.

**Independent Test**: Run the accessibility scans on the trip page (Overview, Itinerary Table, Itinerary Timeline, Map) and on `/trips` in Day and Night at 360px and 1280px, then repeat with forced colors, reduced motion, and 200% text, and print a trip.

**Acceptance Scenarios**:

1. **Given** the trip page in Day and in Night at 360px and at 1280px, **When** the accessibility scan runs on each section, **Then** it reports no serious or critical violation and adds no exclusion.
2. **Given** forced-colors mode, **When** the trip page renders, **Then** table row dividers, stacked cards, timeline bands and chips, the Today marker, map frame, controls, popup, and markers keep visible boundaries using system colors, and focus and current states remain distinguishable.
3. **Given** a reduced-motion preference, **When** the trip page renders and changes state, **Then** no new animation plays; motion that remains uses the motion tokens only inside the no-preference query.
4. **Given** the text size at 200% (or a 320px viewport), **When** any trip section renders, **Then** text is not clipped or overlapped, long text wraps, and there is no sideways page scroll.
5. **Given** the 047 bottom bar below 768px, **When** any section is scrolled to its end, **Then** its last element (the last row card, the timeline's footer, the Sharing card, or the map frame) is fully visible above the bar; this uses the existing content bottom space with no new fixed offsets.
6. **Given** the sidebar at 992px and wider (expanded or rail) and the drawer toggle between 768px and 991px, **When** the trip sections render, **Then** the table, timeline, and map fit the content area with no sideways page scroll.
7. **Given** Day and Night, **When** the surfaces render, **Then** every text pair is at least 4.5:1 and every non-text, state, and focus pair at least 3:1, using only tokens.

---

### Edge Cases

- **Very long names**: A trip name, description, leg title, item title, location, confirmation code, person name, or one unbroken 80-character string wraps or clamps inside its container at 320px; clamped text keeps its full value in a title attribute or in place; no sideways scroll.
- **Trip with no items or legs**: Overview, table, timeline, and map each show their existing empty or guidance state, restyled; counts show zero.
- **Many items**: A leg with 40 or more items renders as 40 or more row cards (phone) or rows (desktop) without clipping, and a timeline lane with overlapping items keeps its lanes and height as computed.
- **Items outside legs or unassigned**: They keep the warning icon, the text, and the Assign control, in the table and in the timeline.
- **Trip with only one location, or none, on the map**: One marker centers at a reasonable zoom as before; none shows the existing no-locations message.
- **Viewer and Collaborator**: The same controls render as before for each role (no new control; none shown that the server would refuse).
- **Right-to-left**: Not required; logical properties are used where the surrounding styles already use them.
- **200% text and 320px**: Cards and chips wrap; the sticky leg label column in the timeline keeps its width and the track scrolls inside its frame.
- **Forced colors**: Boundaries do not depend on background color; current and focus states remain visible; marker and popup remain visible.
- **Dark mode**: The tile filter darkens tiles only; markers, popups, and controls keep their token colors and are not filtered.
- **Print**: The print view and the browser print output are unchanged; new elements added for presentation (counts, Today marker) are excluded from print where the existing layout is hidden.
- **Zero-width map before it is shown**: A map in the hidden Map section is sized correctly when revealed.
- **Reconnect and enhanced navigation**: Styles survive Blazor enhanced navigation and reconnect as the Leaflet styles do today.
- **Bottom bar hidden by text entry**: The reserved bottom space stays in place so no content jumps (unchanged from 047).
- **Today outside the trip, or in another time zone**: The Today marker uses the same date check as the Jump to date Today shortcut, so the marker and the shortcut can never disagree.

## Requirements *(mandatory)*

### Functional Requirements

**Behavior is frozen**

- **FR-001**: The feature MUST NOT change data, routes, query values (`tab`, `view`, `date`, `edit`, `legId`, `startLocal`), API calls or their number, interactions, keyboard behavior, the editor panel, in-place editing and assignment, map point selection and popup content, timeline stepping, jumping, and scrolling, sharing, deleting, or the print layout.
- **FR-002**: Every existing element id, `data-testid`, `data-tp-*` attribute, `aria-label`, accessible name, link target, and visible text on the trip page MUST remain. Markup may gain presentation-only wrappers, classes, or attributes; it MUST NOT lose or rename a hook, reorder focusable controls, or add a focus stop. Visual order MUST equal reading and focus order (no CSS reordering that diverges).
- **FR-003**: Existing behavior tests MUST stay unedited and green. A test that asserts an old presentation value (a size, a selector, a markup shape) MAY change only when it is listed in the plan and the pull request description with its reason; where a markup-shape test (for example the summary-card row) can stay unedited by a different placement, that placement MUST be preferred.

**Page frame and Overview**

- **FR-004**: The trip title MUST be set in the display face (`--tp-font-display`) and be the most prominent text of the page; on the trip page it MUST wrap to at most three lines below 768px and two from 768px before clamping with an ellipsis, with the full name in its title attribute. The description and travel dates MUST wrap in full.
- **FR-005**: The Overview MUST present a calm hierarchy: title, then description and travel dates, then key counts, then section tabs, then the Travel Legs, Updates, and Sharing cards, with airier spacing than today (at least `--tp-space-4` between cards below 768px and `--tp-space-5` from 768px). It MUST use the primary token for the main action and icons, the secondary token for meta text, and the accent token only decoratively.
- **FR-006**: The Overview MUST show key counts of legs and items as chips with an icon and text, computed from the trip data already loaded for the page (no new request), with singular and plural forms and shown at zero.
- **FR-007**: The section tabs, the Table and Timeline toggle, and the Add and More menus MUST use tokens, be at least 44px tall, wrap or share width without overflow at 320px and at 200% text, and mark the current item with `aria-current` plus a visible shape or weight.
- **FR-008**: The Travel Legs list, the Updates card, and the Sharing card MUST use the card radius, border, and shadow tokens consistently; chips that denote state or access MUST carry text and an icon.
- **FR-009**: Long text (names, descriptions, locations, codes, people) MUST wrap or clamp inside its container at 320px with no sideways page scroll and no loss of the full value.

**Itinerary table**

- **FR-010**: From 768px, the table MUST remain a real table with the same six columns in the same order, the same leg headers, counts, add-item actions, and toggles.
- **FR-011**: From 768px, rows MUST have at least `--tp-space-3` vertical padding on each side, 1px `--tp-border` dividers, no alternating row background, a header row of at least `--tp-text-sm` and semibold weight that is not set in capitals with letter spacing, and tabular numerals for Start, End, Cost, and the leg dates and cost.
- **FR-012**: Rows MUST show a `--tp-hover` tint on pointer hover and on keyboard focus within the row; keyboard focus MUST also show the 046 focus ring on the focused control.
- **FR-013**: Below 768px, each item row MUST present as a stacked card using CSS only, with the title (and its type icon) leading without a caption and each other filled column shown as a caption and value pair taken from the cell's existing `data-label`; there MUST be no horizontal scroll at 320px or 200% text; an empty cell is the only part that may be omitted.
- **FR-014**: Below 768px, table semantics MUST remain exposed to assistive technology: a table, column headers, row groups, rows, and cells in column order; the explicit roles in the markup MUST stay; the stacked captions MUST NOT be announced in addition to the column headers; the choice of technique MUST be justified in the plan and verified with an accessibility scan and a tree check.
- **FR-015**: Below 768px, the item title link, the leg title link, Add item, the leg toggle, and the Assign controls MUST be at least 44px tall, and icon-only ones at least 44px wide.
- **FR-016**: Between 768px and the width where six columns fit, the table region MAY scroll inside its own focusable, named region ("Itinerary table"); the page MUST NOT scroll sideways; no column may be hidden or reordered. The plan SHOULD reduce this range where wrapping allows.
- **FR-017**: The empty, no-items, and unassigned states MUST keep their copy, icons plus text, and the Assign control, restyled with tokens.

**Timeline**

- **FR-018**: Leg bands, gridlines (hour lines softer than day lines), day headers, hour labels, the corner cell, sticky leg labels, and the Add leg and Add item controls MUST use tokens only; the day header MUST be visibly stronger than the hour labels.
- **FR-019**: Geometry computed by the component (item position, width, lane, row height, slot width, track width) MUST NOT change; presentation changes MUST NOT shift chips relative to the time grid. (The label column width is the one owner-approved refinement: 168px at 576px and below, which the earlier inline style prevented; see Clarifications.)
- **FR-020**: Item chip titles MUST be at least `--tp-text-xs` on one line with an ellipsis, keep their title attribute and type icon, and the chip MUST carry a 1px token border in addition to the 4px item-color edge. Chips keep the existing target minimum for dense surfaces (at least 24px high) because the same items are reachable in the table view.
- **FR-021**: For each of the sixteen item colors in Day and Night: title text MUST be at least 4.5:1 against the chip fill; the chip boundary at least 3:1 against the lane and band behind it; the outside-leg icon and dashed outline at least 3:1 against the chip fill; hover, focus, and selected states MUST keep these. Swatch values, tinted fills, the picker, and stored names MUST NOT change; only text colors and borders may be adjusted.
- **FR-022**: Hover, focus, and selected states MUST use a border and the 046 focus ring (drawn inside the scroll frame so it is not clipped), not brightness filters or color alone.
- **FR-023**: Outside-leg and unassigned items MUST keep the warning icon, the hidden text "(outside leg range)", and a dashed outline.
- **FR-024**: When today falls within the trip's dates (by the check the Jump to date Today shortcut uses), the header of today's day MUST show a visible "Today" marker (text plus a shape) with `aria-current="date"`; otherwise no marker shows. The marker is presentation only and MUST NOT change the shortcut or scrolling. It MUST NOT appear in print.
- **FR-025**: The sticky leg-label column MUST be no wider than today (168px at 576px and below), and horizontal scrolling MUST remain inside the timeline frame.

**Map**

- **FR-026**: The map frame MUST use `--tp-radius-lg`, `--tp-border`, and `--tp-shadow-1`; the canvas MUST use a radius and a border token (not `--bs-border-color`), and clip its content to its rounded corners.
- **FR-027**: Below 768px, the map canvas MUST be at least 20rem tall and no taller than the viewport height minus `--tp-bottom-nav-offset`; from 768px it MUST be at least 30rem (and at least 480px at 1280×800) and grow with the screen.
- **FR-028**: Zoom controls and the popup close button MUST be at least 44px by 44px below 768px and at least 24px elsewhere, use the raised surface, text, border, hover, and disabled tokens, and show the 046 focus ring.
- **FR-029**: Popups MUST use the overlay surface, text, link, radius, and shadow tokens, fit inside a 320px map, show the same title, location, and Open item link as before, and the Open item link MUST be at least 44px tall below 768px.
- **FR-030**: Attribution MUST stay visible and unchanged in text, at least 4.5:1 against its backing in both themes.
- **FR-031**: Markers MUST be drawn from tokens (a primary fill and a surface-colored ring at least 3:1 against the fill in both themes), keep their coordinates and popup anchor, open the popup by click and Enter as before (Space does not open it today and is not added), and have an activatable area of at least 44px by 44px below 768px and 24px by 24px elsewhere. The marker's accessible name and focusability MUST NOT change. No route lines, clustering, or other marker logic is added.
- **FR-032**: The existing tile filter mechanism MUST be kept: `--tp-map-tile-filter` set per resolved theme in `tokens.css` and applied only to the tile pane. The feature MUST add no tile provider, no dependency, and no change to the vendored Leaflet files, and MUST change no tile request.
- **FR-033**: The map and every layer and control of it MUST sit in their own stacking context below the sticky header, the sidebar, the 047 bottom bar, the drawer, notices, the chat button, and dialogs, so none can paint above them and the bar stays tappable.
- **FR-034**: The map MUST NOT trap keyboard focus; Tab and Shift+Tab MUST pass through and out of it; its accessible names ("Trip map", "Map of trip locations", Refresh) MUST stay.
- **FR-035**: The loading, failed, and no-locations states MUST keep their text and roles and use tokens; a map shown after being hidden MUST size correctly.

**Trips list**

- **FR-036**: `/trips` MUST NOT scroll sideways at 320px or at 200% text in either scope and any state (loading, error, empty, list with long names and many badges, filters applied). The scope switch links MUST share the width, wrap their labels, and be at least 44px tall; trip card titles, descriptions, and badge rows MUST wrap or clamp inside the card; the filter row MUST wrap inside the page. The plan MUST identify the root cause (the switch's fixed padding and non-wrapping labels, and unwrapped badge rows are the suspects) and a test MUST pin the fix. At 768px and wider the list MUST look and behave as before.

**Cross-cutting**

- **FR-037**: Every color MUST come from tokens (no raw color outside `tokens.css`); vendored Bootstrap, vendored Leaflet, and the stylesheet order (`bootstrap.min.css`, `leaflet.css`, `tokens.css`, `bootstrap-bridge.css`, `base.css`, `components.css`, `trip-surfaces.css`, `app.css`, scoped bundle) MUST remain untouched and in order; Bootstrap utilities and components MUST be preferred over custom CSS; `!important` MUST NOT be added except to beat a vendor `!important` with a reason on the same line; no Sass, font, or dependency is added. A new non-color token MAY be added to `tokens.css`; a new color token MUST be avoided and, if unavoidable, MUST be recorded in the 046 palette contract and its sync test.
- **FR-038**: Day and Night MUST both work: every text pair at least 4.5:1 and every non-text, state, and focus pair at least 3:1.
- **FR-039**: Under `forced-colors: active`, dividers, cards, chips, bands, the Today marker, the map frame, controls, popup, and markers MUST keep visible boundaries, and current and focus states MUST remain distinguishable. Under `prefers-reduced-motion: reduce` no new motion MUST run; any added transition MUST use the motion tokens only inside the no-preference query.
- **FR-040**: At 320px and at 200% text, no trip section (Overview, Itinerary Table, Itinerary Timeline, Map) and not `/trips` MAY scroll the page sideways (timeline and table regions scroll inside their own frames).
- **FR-041**: Each section MUST fit the 047 bottom bar by using the existing content bottom space (no new fixed offsets), and fit the sidebar states (rail and expanded from 992px, drawer between 768px and 991px) with no sideways page scroll.
- **FR-042**: Primary touch controls MUST be at least 44px, and other targets at least 24px, using `--tp-target-min`.
- **FR-043**: Print output MUST be unchanged; new presentation-only elements MUST be hidden in print by the same means the surrounding page uses.
- **FR-044**: `docs/design/design-system.md` MUST be updated with the trip-surface rules (table presentation, timeline contrast rules, map frame, height and marker rules, stacking, the Trips list wrapping rules). This is implementation work, not part of this specification step.

**Quality gates**

- **FR-045**: Static tests MUST cover: no raw colors; the table rules (no zebra, tabular numerals, header size, the stacked block, `data-label` captions); the timeline rules (chip border token, geometry variables untouched, the Today marker styles); the map rules (frame tokens, height bounds, stacking context, filter only on the tile pane, marker ring contrast, control target sizes); the Trips list wrapping rules; the forced-colors and reduced-motion blocks; and the contrast rules in FR-021, FR-030, and FR-031 for both themes (extending the existing palette contrast tests).
- **FR-046**: Component tests MUST cover the counts chips (text, icon, singular and plural, zero), the Today marker present and absent, and that every existing hook (ids, test ids, `data-*`, accessible names) is still rendered.
- **FR-047**: Browser tests MUST cover: for the visitor-safe pieces (the map frame, controls, popup, and markers through the same on-page harness `TripMapRenderingTests` uses, in both themes), and, signed in (skipping without storage state per repo convention): the trip page at 360px, 768px, and 1280px for each section; the table's stacked cards and tree; the timeline's chips for all sixteen colors; the map's height, stacking, and Tab pass-through; accessibility scans of Overview, Itinerary Table, Itinerary Timeline, and Map, and of `/trips`, at 360px and 1280px in both themes with no new exclusions; and no sideways scroll at 320px and at 200% text on each trip section and on `/trips`.
- **FR-048**: A manual pass at 360px, 768px, and 1280px in both themes MUST be recorded in the feature's quickstart during planning.

### Out of Scope

- The dashboard and Home (048), the bottom bar (047), and forms and gradual disclosure (050).
- New features, new data, the data model, the API, authorization, or new routes.
- Map provider, tile source, or library changes; route lines; clustering; two-finger gestures; geolocation.
- Changing item swatch values, tinted fills, stored color names, or the color picker.
- A Sass build, new fonts, or new dependencies.
- The print layout.
- Any change to how items, legs, trips, or shares are edited, assigned, or saved.

### Key Entities

- **Trip**: Name, description, dates, legs, items, sharing, and the updates feed, as loaded for the trip page today. Read only here.
- **Trip leg**: A stay or travel segment with dates and, for stays, items. Presented as a leg list entry, a table group, and a timeline row.
- **Itinerary item**: A tracked item with a type, title, times, location, confirmation code, cost, and a display color (one of sixteen swatches). Presented as a table row or card, a timeline chip, and a map marker.
- **Item color swatch**: One of sixteen user-chosen data colors; its fill and edge values are data and do not change.
- **Map location**: A resolved coordinate for an item, shown as a marker with a popup.
- **Design token**: A named color, size, radius, shadow, layer, or motion value in `tokens.css` that all presentation reads.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On Overview, Itinerary Table, Itinerary Timeline, and Map at 360px, 768px, and 1280px in Day and Night, the page never scrolls sideways; at 320px and at 200% text the same holds; and `/trips` at 320px and at 200% text has scroll width no greater than client width in both scopes and in the loading, empty, error, and filled states.
- **SC-002**: 100% of existing behavior tests pass without edits; every edited test is one that asserted an old presentation value and is listed with its reason; the existing browser flows for editing, assigning, timeline navigation, sharing, and the map pass unchanged.
- **SC-003**: At 1280px the table has the same six columns in the same order, row height for a one-line row is at least 3rem, no two adjacent rows differ in background at rest, and Start, End, and Cost use tabular numerals; at 360px a row with every column filled shows all six values (title plus five caption and value pairs) with none clipped.
- **SC-004**: At 360px, every row action (title link, leg link, Add item, toggle, Assign) measures at least 44px high (icon-only controls 44px by 44px), checked on a trip with 40 or more items.
- **SC-005**: For 16 swatches in 2 themes (32 combinations), 100% meet: title text at least 4.5:1, chip boundary at least 3:1, outside-leg icon and outline at least 3:1; chip titles are at least 12px and at 360px and 1280px are neither overlapped nor clipped except by the single-line ellipsis.
- **SC-006**: The map canvas at 360×640 is at least 320px and at most the viewport height minus the bar; at 1280×800 it is at least 480px; Tab from the control before the map to the control after it passes through the map in a finite number of presses with no trap; with the map scrolled under the bottom bar, a tap on a bar tab at the map's position hits the bar 100% of the time.
- **SC-007**: The accessibility scans on Overview, Itinerary Table, Itinerary Timeline, Map, and `/trips`, in Day and Night at 360px and 1280px (20 combinations), report 0 serious or critical violations and 0 new exclusions.
- **SC-008**: The raw-color scan finds 0 literals outside `tokens.css`; the vendored Bootstrap and Leaflet files are byte-identical to `main`; the stylesheet-order test passes; and 0 dependencies, fonts, or tile providers are added.
- **SC-009**: Every token-level contrast pair introduced or changed (chip text and boundary, outside-leg icon, popup text, controls, attribution, marker ring, table header and divider, count chips, Today marker) meets its threshold in Day and Night, enforced by tests.
- **SC-010**: With forced colors on, the table, cards, chips, bands, Today marker, map frame, controls, popup, and markers all show a boundary; with reduced motion on, 0 new animations run; the print output of a trip is identical to `main`.
- **SC-011**: The feature adds 0 network requests, 0 routes, and 0 API, database, or authorization changes; the map requests the same tiles from the same source.
- **SC-012**: On a phone at 360×640 the trip title, travel dates, and key counts come before the section tabs, and for a trip with a name of 150 characters the title wraps within its container and the page keeps 0px of sideways scroll.
- **SC-013**: The manual pass at 360px, 768px, and 1280px in both themes is recorded in the quickstart with no open defect.

## Assumptions

- **No trip-level destination or time zone**: The trip record has a name, description, and dates only; destinations and time zones belong to legs and items. The calm hierarchy therefore uses title, description, travel dates, and key counts. No destination or zone is derived or added at trip level; legs keep showing their own routes and zones. Adding either would be new data and is out of scope.
- **Key counts**: Counts of legs and items are derived from the trip data the page already loads. Showing the estimated cost total, update counts, or sharing counts as chips is not added.
- **Today marker**: There is no current-day marker in the timeline today (only a Today shortcut in Jump to date). The brief asks to restyle one, so this spec adds a presentation-only marker driven by the same check as the shortcut. It is a decision worth review because it adds a visible element.
- **Marker styling**: The map's markers are Leaflet's default image today and cannot take tokens. Restyling them means a token-drawn icon in the map module with the same coordinates, anchor, popup, and keyboard behavior. This is the only script change the feature needs; if the plan finds the icon swap cannot meet FR-031, it records the reason and keeps the default image with only its target size and ring changed.
- **Route lines**: The map shows markers only today. Route styling is not added; the design system keeps the marigold accent reserved for decorative route lines should a later feature add them.
- **Stacking threshold**: The table stacks below 768px (the brief, matching 038) and keeps its columns from 768px. The width at which six columns fit with the sidebar is wider than 768px; the focusable, named scroll region keeps covering that range (FR-016) unless the plan's tuning of column wrapping removes it.
- **Empty cells in cards**: A card omits an empty cell because it holds no information; the column header and the card's other cells remain, so no information is lost and the semantics for filled cells are exact.
- **Map pan on touch**: One-finger drag still pans the map (behavior is frozen). The height bound leaves page content above and below the map for scrolling; changing the gesture model is out of scope.
- **Dense timeline targets**: Timeline chips stay at least 24px high, the repo's minimum for dense non-primary targets, because the same items remain reachable in the table at 44px rows; raising chip height would change the computed lane geometry.
- **Tile filter**: The Day filter is a light sepia and the Night filter is an inversion (046); both stay as built.
- **Existing tests that may change**: `TripSurfaceStylesTests` (the 64rem minimum width and the extent of the stacked block), `TripTimelineCssTests` (item height tokens), and `TripDetailsTableViewTests.DescriptionAndTravelDatesAppearAboveTabsWithActionsInSecondCardColumn` (summary card structure) assert presentation values or markup shape. They change only if the plan cannot keep them green; each change is listed with its reason (FR-003).
- **Related open work**: 048 (dashboard) and 047 touch other surfaces and are independent. 049 edits `docs/design/design-system.md` and may touch `tokens.css`, so a merge with the open 048 branch may need a textual merge in those files; there is no functional dependency.
- **Branching**: Cut from `main` (which contains 046 and 047) and merged to `main` when complete.
- **Manual checks**: Real-device checks (a phone in portrait, with larger text, and with a notched screen) supplement the emulated browser tests and are recorded in the quickstart during planning.
