# Feature Specification: Signed-in Dashboard ("Home") Rework

**Feature Branch**: `048-dashboard-now` (cut from `main`, which already contains 046 and 047; features are not stacked)

**Created**: 2026-12-20

**Status**: Draft

**Depends on**: `006-timezone-configurations` (items store local wall-clock time, an IANA zone id, and a UTC instant), `010-trip-sharing` (owner, collaborator, viewer access), `016-trip-index-motivation` (the first-trip empty state), `021-email-event-ingestion`, `022-accept-email-content`, `024-email-item-leg-matching`, `044-inbox-review-efficiency` (the Inbox and its pending drafts), `035-design-tokens-theme-engine` (tokens, layers), `039-accessibility-quality-gates` (scan and contrast tests), `045-trip-page-navigation` (the trip page, the unassigned-items area), `046-trailhead-identity` (palette, display font, shape, focus ring), `047-mobile-bottom-nav` (the bottom bar and the `--tp-bottom-nav-offset` space value)

**Input**: User description: "Signed-in dashboard (Home) rework, mobile first. Today Home shows a marketing hero, a grid of the three most recent trips, planning tips, and, for visitors, three feature cards. For a signed-in traveler (a person and their family, planning on desktop and reviewing on a phone while travelling) the dashboard should immediately answer 'what is next?' and 'what needs me?'. A Now card shows the trip in progress, or the soonest upcoming one, with a countdown or progress and the next three items. A compact Needs attention strip summarises inbox drafts waiting for review and items not yet assigned to a leg. A trips rail replaces the recent-trips grid. Visitors keep a calm marketing hero in the Trailhead identity. One small server-side API slice returns the whole dashboard in a single request."

This is the third feature of the series that reshapes the app for families on phones (046 identity, 047 bottom navigation, 048 dashboard, then 049 trip surfaces and 050 gradual forms). The trip page, the forms, and the navigation are not touched. The new data is one read-only summary; no table, column, or write is added.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what is next the moment I open the app (Priority: P1)

A signed-in traveler opens Home, on a phone in a taxi or on a laptop at the kitchen table. At the top, a card names the trip that matters right now, says how far away it is or which day of it this is, and lists the next three things on the plan with their times. One tap opens the trip.

**Why this priority**: This is the reason for the feature. Today Home answers neither "what is next?" nor "when?" and the traveler must open a trip and find the right day.

**Independent Test**: With three trips (one in progress, one starting in 12 days, one that ended last month), open Home at 360px. The first thing under the page heading is the in-progress trip with its day count, a progress indicator, and the next three items; "Open trip" opens it. Change the data so no trip is in progress and the 12-day trip becomes the card with "12 days to go" and no progress indicator.

**Acceptance Scenarios**:

1. **Given** a signed-in traveler with a trip in progress today, **When** Home loads, **Then** the Now card shows that trip's name, the status line "Day 3 of 8", a progress indicator, up to three next-up items, and an "Open trip" action, and no hero or planning tips appear anywhere on the page.
2. **Given** no trip is in progress and at least one starts today or later, **When** Home loads, **Then** the Now card shows the soonest upcoming trip with a countdown status line ("12 days to go" or "Starts tomorrow"), no progress indicator, and the first three items of that trip.
3. **Given** a trip that ends today, **When** Home loads, **Then** its status line reads "Day 8 of 8 · Ends today" and the progress indicator is full.
4. **Given** the next-up list, **When** it renders, **Then** each item shows its title and its start in the item's own time zone using the design-system date format with the short zone name (for example "Mar 14, 2027, 9:40 AM EDT"), and items are in chronological order by their UTC instant.
5. **Given** an item that is a travel leg (a flight, train, bus, boat, or car), **When** it is in the next-up list, **Then** it shows the leg's title and its mode as the item type, the same way the trip page presents it.
6. **Given** the Now card, **When** the traveler activates "Open trip" (or the trip name), **Then** the trip page for that trip opens.
7. **Given** a trip in progress, **When** it has remaining items today and more tomorrow, **Then** today's remaining items appear first, followed by the next ones in chronological order, up to three in all.

---

### User Story 2 - Only my trips, and the ones shared with me (Priority: P1)

A traveler and their partner each plan some trips and share others. Home shows the trips each of them may open, never anyone else's, and the card for a trip shared with me says so.

**Why this priority**: The dashboard reads more private data in one place than any other page. A leak here is worse than a wrong countdown.

**Independent Test**: Seed owner A, collaborator B (shared by user id), viewer C (shared by email, before first sign-in), and stranger D. Request the dashboard as each person. Each sees only owned and shared trips, drafts, and counts that are theirs; D sees none of A's data; a forged identifier in any request value changes nothing.

**Acceptance Scenarios**:

1. **Given** a trip shared with the traveler as collaborator or viewer, **When** it is the trip in progress or the soonest upcoming, **Then** it can be the Now card, and its access (Shared, and Collaborator or Viewer) is shown wherever access badges are shown.
2. **Given** a share created by email for a person who signed in later, **When** that person opens Home, **Then** the trip is included, exactly as the Trips list includes it (user id or case-insensitive email match).
3. **Given** a trip the traveler neither owns nor has been shared, **When** the dashboard is requested, **Then** nothing about it appears in any part of the response: not as the Now trip, a rail card, a count, an item, or a name.
4. **Given** any request, **When** the server decides which trips, drafts, and items to include, **Then** it uses only the identity from the validated sign-in claims; no user, owner, or trip identifier in the request can widen the result.
5. **Given** an unauthenticated request, **When** the dashboard is requested, **Then** it is refused as every other signed-in request is, with no data.
6. **Given** a viewer on a shared trip, **When** the Now card shows that trip with no items, **Then** no "add" action is offered (the traveler cannot add), and the trip itself still opens.

---

### User Story 3 - "Today" and the countdown are right, wherever I am (Priority: P1)

A trip to Tokyo is "Day 1 of 8" when it is the 15th in Tokyo, whether I look from my kitchen in Ohio, from the airport in Paris, or from the hotel. A countdown never says "tomorrow" twice, and the day I travel through a daylight-saving change is still one day.

**Why this priority**: A traveler who sees "3 days to go" on the day of departure stops trusting the page. Trip dates are plain calendar dates, and the rule for what "today" means has to be the same everywhere.

**Independent Test**: With a fixed clock, request the dashboard for a table of cases (trips in zones from UTC-12 to UTC+14, the traveler's profile zone different from the trip's, a trip spanning a DST change, midnight boundaries in the trip's zone, a one-day trip). Every status line and phase matches the table in the rules below.

**Acceptance Scenarios**:

1. **Given** a trip whose reference time zone is Asia/Tokyo and a server instant that is the 14th at 23:00 UTC, **When** the dashboard is requested, **Then** "today" for that trip is the 15th, regardless of the traveler's own zone, their device, or UTC.
2. **Given** the same instant, **When** a second trip's reference zone is America/New_York, **Then** its "today" is the 14th, so two trips can disagree about the date and each is right for itself.
3. **Given** a trip that starts on the day a daylight-saving change happens in its zone, or spans one, **When** the dashboard is requested before, during, and after the change, **Then** the day counts ("Day 3 of 8", "12 days to go") change by exactly one per calendar day, never skipping or repeating a number because a day has 23 or 25 hours.
4. **Given** an item whose local time falls in the skipped hour or repeated hour of a daylight-saving change, **When** it is listed, **Then** its order comes from its stored UTC instant and its time displays as stored; the page never fails or reorders around it.
5. **Given** an item on a trip in another zone from the traveler's profile zone, **When** it is listed, **Then** its time shows in the item's own zone with that zone's short name, never converted to the traveler's zone or the device's.
6. **Given** a trip with no usable zone evidence (no legs, no items), **When** the rules look for its zone, **Then** the traveler's profile zone is used, and UTC if that is missing; the page never fails for lack of a zone.
7. **Given** an item whose stored zone id cannot be resolved, **When** it is listed, **Then** its stored local time still displays, without a zone name, and ordering uses the stored UTC instant.

---

### User Story 4 - A calm start when there is nothing yet (Priority: P1)

A new traveler, a traveler with only finished trips, and a traveler with a trip but no plan each see a friendly next step instead of an empty or broken card.

**Why this priority**: Every account starts here, and a dashboard that only looks right with full data fails the first minute of every new user.

**Independent Test**: Load Home for an account with no trips, one with only past trips, one with an upcoming trip with no items, and one with an in-progress trip whose items are all in the past. Each shows the states below.

**Acceptance Scenarios**:

1. **Given** a traveler with no trips (none owned, none shared), **When** Home loads, **Then** the first area is a friendly first-trip prompt with "Plan a trip" as the primary action leading to new-trip entry, and no Now card, no rail, and no error.
2. **Given** a traveler whose trips have all ended, **When** Home loads, **Then** the first area says there is no trip coming up with "Plan a trip" as the primary action, and the trips section lists the most recently ended trips.
3. **Given** the Now trip has no items at all, **When** Home loads, **Then** the card shows the trip, the status line, and "Nothing planned yet" with a link to add the first item (shown only to owners and collaborators), and "Open trip" still works.
4. **Given** the Now trip is in progress and every item has finished, **When** Home loads, **Then** the card shows "Nothing else planned" with the add-item link (owners and collaborators) and "Open trip".
5. **Given** a traveler with no trips but pending inbox drafts, **When** Home loads, **Then** the first-trip prompt shows and the Needs attention strip shows the draft row.

---

### User Story 5 - See what needs me without hunting (Priority: P1)

Under the Now card, a compact strip says "3 drafts to review" and "2 items need a leg", each one tap from the place where I fix it. When nothing needs me, the strip stays quiet.

**Why this priority**: The second question the dashboard must answer. Forwarded bookings sit in the Inbox and items sit without a leg until someone looks; today nothing on Home mentions them.

**Independent Test**: Seed two pending drafts and three unassigned items, and confirm the strip shows two rows with the right counts and links. Resolve them one by one and confirm the rows disappear, then "All caught up" appears.

**Acceptance Scenarios**:

1. **Given** inbox drafts waiting for review, **When** Home loads, **Then** a row reads "N drafts to review" ("1 draft to review" for one), shows an icon, and links to the Inbox drafts page.
2. **Given** items not assigned to a leg on trips the traveler can edit (owner or collaborator) that have not ended, **When** Home loads, **Then** a row reads "N items need a leg" ("1 item needs a leg" for one), adds "in M trips" when more than one trip is involved, shows an icon, and links to the unassigned-items area of the first affected trip.
3. **Given** both counts are zero and the traveler has at least one trip, **When** Home loads, **Then** the strip is replaced by a quiet "All caught up" line with an icon; **Given** both are zero and there are no trips, **Then** nothing is shown for this area.
4. **Given** a phone width (below 768px) and two rows, **When** Home loads, **Then** the region is collapsed to a one-line summary with a disclosure control, and opens to the rows by tap or keyboard; **Given** one row, **Then** it is always shown and nothing collapses.
5. **Given** a width of 768px or more, **When** Home loads, **Then** the region is expanded by default and can be collapsed.
6. **Given** any row, **When** it renders, **Then** the whole row is one link at least 44px high, the count is real text next to an icon, and nothing about the row depends on color.
7. **Given** a count of 100 or more, **When** it renders, **Then** it shows "99+" in the text.
8. **Given** unread notifications, **When** Home renders, **Then** the strip does not mention them (they are on the navigation badge already).

---

### User Story 6 - Browse my other trips without losing my place (Priority: P2)

Below, "Your trips" lists the other trips: a sideways-scrolling row of cards on a phone, a grid on a larger screen, with a link to all of them. The trip in the Now card is not repeated.

**Why this priority**: The list of recent trips is still how a traveler reaches a trip that is not next. It matters less than the two answers above, and the Trips page already exists.

**Independent Test**: With nine accessible trips, one of them the Now trip, load Home at 360px, 768px, and 1280px. Six other trips show, in the stated order, the Now trip is not among them, the row scrolls by touch, mouse, and keyboard, and "All trips" opens the Trips page.

**Acceptance Scenarios**:

1. **Given** accessible trips beyond the Now trip, **When** Home loads, **Then** "Your trips" shows up to six of them as cards with the existing card content (name, dates, description preview, item count, and access badges), and the Now trip is not among them.
2. **Given** a width below 768px, **When** the trips render, **Then** they form one row that scrolls sideways with scroll snapping, each card about four-fifths of the width so the next card peeks into view, and the page itself never scrolls sideways.
3. **Given** a width of 768px or more, **When** the trips render, **Then** they form a responsive grid (two columns from 768px, three from 992px) with no sideways scrolling.
4. **Given** the row, **When** a keyboard user presses Tab, **Then** focus reaches each card in order and scrolls it fully into view; **When** the user focuses the row itself, **Then** arrow keys scroll it.
5. **Given** any number of trips, **When** Home renders, **Then** an "All trips" link to the Trips page is always visible (never inside the scrolling row), so a trip beyond the limit is reachable without scrolling.
6. **Given** other trips of several kinds, **When** they are ordered, **Then** trips in progress come first by start date, then upcoming by soonest start, then past by most recent end, with ties broken the same way on every load.
7. **Given** the traveler's only trip is the Now trip, **When** Home loads, **Then** the trips section is not shown (the Trips tab, the sidebar, and "Open trip" reach it).

---

### User Story 7 - Loading, and failing, politely (Priority: P2)

The dashboard appears with a placeholder in the shape of the page, then fills in from one request. If the request fails, I see a plain message and a Retry button, never a stack trace, a half page, or a blank screen.

**Why this priority**: A phone on a weak connection sees this state often, and a page that shows raw errors would be a privacy and trust problem.

**Independent Test**: Throttle the network and see the placeholder, then fail the request and see the message and Retry. Press Retry with the service restored and the dashboard appears. Inspect the page and the network response for exception, SQL, or path text.

**Acceptance Scenarios**:

1. **Given** the dashboard is loading, **When** Home renders, **Then** a placeholder in the shape of the Now card, the strip, and the trips area shows, the layout does not jump when content arrives, and assistive technology hears one polite status, "Loading your dashboard".
2. **Given** the request fails for any reason except an expired session, **When** Home renders, **Then** a message says the dashboard could not be loaded, a Retry button (44px) repeats the request, the message is an alert, and it contains no exception, SQL, host, or identifier text.
3. **Given** Retry is pressed, **When** the request is in flight, **Then** the button is unavailable and a loading status shows; on success the dashboard replaces the message and focus moves to the first section heading.
4. **Given** the session has expired, **When** the dashboard is requested, **Then** the app's existing sign-in challenge applies, as on every other page.
5. **Given** a signed-in traveler, **When** Home loads, **Then** exactly one network request fetches the dashboard and no other trip, draft, or item request is made for the page.

---

### User Story 8 - Visitors get a calm welcome (Priority: P2)

A visitor who has not signed in sees a short, calm welcome in the Trailhead look with "Sign in" and "See how it works", and nothing that needs an account.

**Why this priority**: The hero is the first impression for anyone who arrives from a link, and it must stay correct and light while the signed-in page changes completely.

**Independent Test**: Load Home signed out at 360px and 1280px in Day and Night. The hero and the three value cards show, the actions work, no dashboard request is made, and the scan passes.

**Acceptance Scenarios**:

1. **Given** a signed-out visitor, **When** Home loads, **Then** a hero shows a short headline, one supporting sentence, a primary "Sign in" action, and a secondary "See how it works" action to the About page, and the headline is the page's only level-one heading.
2. **Given** the hero, **When** it renders, **Then** it uses Trailhead tokens only, the display font for the headline, and the same subtle contour background as the Now card instead of a photograph with a dark overlay.
3. **Given** a visitor, **When** Home renders, **Then** the three value cards (private, organized, anywhere) follow the hero and the planning tips are not shown.
4. **Given** a visitor, **When** Home renders, **Then** no dashboard, trip, or draft request is made and no signed-in destination is offered.
5. **Given** a visitor signs in, **When** Home reloads, **Then** the dashboard shows and the hero is gone; **Given** a traveler signs out, **Then** the hero shows.

---

### User Story 9 - It looks right, reads right, and fits with the shell (Priority: P2)

On a phone the dashboard sits above the bottom tab bar with nothing hidden; on a laptop it sits beside the sidebar. A keyboard or screen-reader user hears a sensible outline, a progress that says what it means, and no chatter. It holds up in Night, with forced colors, with reduced motion, and at large text.

**Why this priority**: The 039 quality gates apply to every page, and the dashboard adds a progress bar, a scrolling row, a collapsible region, and a decorative background, each of which is a known accessibility trap.

**Independent Test**: Run the accessibility scans on Home in every state in both themes at 360px and 1280px, then repeat with forced colors, reduced motion, and 200% text; scroll to the end at 360px and confirm the last element clears the bottom bar.

**Acceptance Scenarios**:

1. **Given** the signed-in page, **When** its structure is read, **Then** there is one level-one heading ("Home"), the Now card, the Needs attention region, and "Your trips" are sections each named by their own level-two heading, and trip names inside cards are level-three headings.
2. **Given** a trip in progress, **When** the progress indicator is read, **Then** it is a progress bar with a minimum of 0, a maximum equal to the trip's day count, a current value equal to today's day number, and a text alternative "Day 3 of 8"; before the trip starts, no progress bar exists.
3. **Given** the Now card, **When** it renders, **Then** the countdown and the day count are real text, never an image or a pseudo-element, and the progress fill is the only marigold use.
4. **Given** a phone, **When** Home is scrolled to its end, **Then** the last element sits fully above the 047 bottom bar using `--tp-bottom-nav-offset`, and no new fixed element is added.
5. **Given** a width of 768px or more, **When** Home renders, **Then** it sits correctly beside the sidebar at 768px, 992px, and 1280px, and no horizontal page scroll appears at any width down to 320px.
6. **Given** forced-colors mode, **When** the page renders, **Then** the Now card has a visible border, the contour background is not relied on, the progress bar's track and fill are distinguishable, rows and cards keep visible focus rings, and no information is lost.
7. **Given** reduced-motion, **When** the page renders, **Then** no animation, smooth scrolling, or shimmer plays; otherwise any motion uses the motion tokens.
8. **Given** Day and Night, **When** the page renders, **Then** every text pair is at least 4.5:1, every non-text and focus pair at least 3:1, the contour never lowers a text pair below its threshold, and no raw color appears in any style.
9. **Given** the text size is raised to 200% at 320px, **When** Home renders, **Then** nothing is clipped or overlapped, targets stay at least 44px, and long trip names wrap or clamp without pushing actions off the card.

---

### Edge Cases

- **Overlapping trips**: Two trips can be in progress at once (a weekend city break inside a long trip, or two zones). The Now card shows the one whose next unfinished item starts earliest; if none has an unfinished item, the one that started most recently, then the earlier end date, then the smaller trip id. The other appears first in "Your trips".
- **In progress beats upcoming**: A trip in progress is always the Now trip, even when another trip starts tomorrow.
- **Past-only trips**: With only ended trips, there is no Now trip; the "no trip coming up" state shows, and the most recently ended trips appear in the trips section.
- **Trip starts today, ends today, or lasts one day**: A trip that starts today is in progress and reads "Day 1 of N"; a one-day trip reads "Day 1 of 1 · Ends today".
- **Trip with only stay legs, or with legs but no items**: Stay legs are containers and are not listed as next-up items. A trip with only stay legs shows "Nothing planned yet", as the card cannot name a dated thing to do next. Travel legs are listed, as the trip page's item count counts them.
- **Trip with every item finished**: The card shows "Nothing else planned" and "Open trip".
- **Very long names**: Trip names and item titles wrap or clamp at two lines on the card, the full text is on the trip page, and no action is pushed off screen or clipped, including at 320px and 200% text. Names with markup characters are shown as plain text.
- **Large countdowns and counts**: "412 days to go" shows the full number; counts of 100 or more show "99+" in the strip.
- **Items the traveler cannot add to**: Viewers see no add link anywhere on the card.
- **Draft-only accounts**: A traveler with drafts but no trips sees the first-trip prompt and the draft row.
- **Many items or trips**: The response size does not grow with the number of items or drafts; the page shows at most one Now trip, three items, two attention rows, and six trips.
- **Data changes while the page is open**: The summary is computed at load and not refreshed on a timer; reloading, returning to Home by navigation, or pressing Retry fetches it again, so a card left open across midnight can show yesterday's day count until then.
- **Trip removed or access revoked after load**: Opening it lands on the trip page's existing not-found or not-allowed handling; the dashboard adds none.
- **Session expiry**: Handled by the existing challenge; no partial dashboard is shown.
- **First paint and interactivity**: The loading placeholder shows until the data arrives; the visitor hero does not flash for a signed-in traveler and the dashboard does not flash for a visitor.
- **Right-to-left**: Order follows reading order, and the rail scrolls in the reading direction.
- **Language and number format**: Day counts are text with the number as digits; no abbreviation hides the unit.

## Requirements *(mandatory)*

### Functional Requirements

**Page and audience**

- **FR-001**: For a signed-in traveler, Home MUST show, in this order: the page heading "Home" (level one), the first-area content (Now card, or the no-trips or no-upcoming-trip prompt), the Needs attention area, and the "Your trips" section. It MUST NOT show the marketing hero, the planning-tips cards, or the visitor value cards.
- **FR-002**: For a visitor, Home MUST show the hero and the three value cards and MUST NOT request or show any dashboard data. The planning-tips cards are removed for everyone (they duplicate the value cards and conflict with a short, calm welcome).
- **FR-003**: Signed-in Home MUST load all of its data with exactly one request to the dashboard summary. It MUST make no other trip, draft, count, or item request for the page.

**Which trips count, and what "today" means**

- **FR-004**: The dashboard MUST consider only trips the caller may open: trips the caller owns and trips shared with them at any access level (collaborator or viewer), matched by user id or by case-insensitive email, the same rule the Trips list uses. This is a deliberate widening of the old recent-trips list, which was owner-only.
- **FR-005**: Identity, ownership, and access MUST come from the validated sign-in claims on the server. The request MUST accept no user, owner, or trip identifier, and nothing in it MAY widen the result.
- **FR-006**: Trip start and end are date-only values. A trip's **reference time zone** MUST be resolved in this order: the start zone of its earliest stay leg; else the arrival (end) zone of its earliest travel leg; else the start zone of its earliest item; else the traveler's profile time zone; else UTC. A zone id that cannot be resolved is skipped to the next step. The result never depends on the viewer's device or browser zone.
- **FR-007**: A trip's **today** MUST be the calendar date of the server's current UTC instant expressed in that trip's reference zone. The server's clock MUST come from the application's injected clock so tests can fix it.
- **FR-008**: A trip is **in progress** when its start date is on or before today and its end date is on or after today; **upcoming** when its start date is after today; **past** when its end date is before today.
- **FR-009**: Day arithmetic (day number, day count, days to go) MUST be whole calendar days between date-only values. A trip spanning a daylight-saving change MUST still count one day per calendar day; no number is skipped or repeated because a day has 23 or 25 hours.
- **FR-010**: The Now trip MUST be chosen from trips that are in progress or upcoming: in-progress trips first; among them, the one whose next unfinished item starts earliest, else the latest start date, then the earliest end date, then the smaller trip id; if none is in progress, the upcoming trip with the earliest start date, then the smaller trip id. Past trips are never the Now trip.

**The Now card**

- **FR-011**: The Now card MUST show the trip name, the status line, the next-up list, and an "Open trip" primary action that opens the trip page. The trip name and the action both open the trip.
- **FR-012**: The status line MUST follow these rules, with `today` per FR-007 and `total` equal to the end date minus the start date plus one:

  | State | Status line |
  |-------|-------------|
  | Upcoming, start is 2 or more days away | "N days to go" |
  | Upcoming, start is tomorrow | "Starts tomorrow" |
  | In progress, before the last day | "Day D of total" |
  | In progress, last day | "Day total of total · Ends today" |

  The status line MUST be real text.
- **FR-013**: When the trip is in progress, the card MUST show a progress indicator with a track and a fill proportional to day number over `total`. Before the trip starts, it MUST show no progress indicator, only the countdown.
- **FR-014**: The next-up list MUST show up to three items, chosen as the first three items of the trip, in chronological order by UTC start instant, that have not finished. An item has finished when its end instant (or its start instant when it has no end) is before the server's current instant. For a trip in progress this puts today's remaining items first and then the next ones; for an upcoming trip it gives the first items of the trip. The list considers tracked items of every type and travel legs; stay legs are containers and are not listed.
- **FR-015**: Each next-up item MUST show its title, its item type (or travel mode), and its start in its own local time and zone, formatted as `MMM d, yyyy, h:mm tt` followed by the short zone name, as the design system specifies. The traveler's own zone and the device zone MUST NOT be used. An unresolved zone id displays the stored local time without a zone name.
- **FR-016**: Empty states of the card MUST be: no items at all, "Nothing planned yet" with a link to add the first item; items exist but none remain, "Nothing else planned" with the same link. The link is shown only when the caller's access to that trip is owner or collaborator.
- **FR-017**: With no trips at all, the first area MUST be a friendly first-trip prompt with "Plan a trip" as the primary action to new-trip entry. With trips but none in progress or upcoming, it MUST say there is no trip coming up with "Plan a trip" as the primary action.
- **FR-018**: Trip names and item titles MUST be shown as plain text, wrapping or clamping at two lines without clipping an action or overflowing the card.

**Needs attention**

- **FR-019**: The Needs attention region MUST include only states the product computes from existing data: (a) **drafts to review**, the count of the traveler's inbox drafts awaiting review, linking to the Inbox drafts page; (b) **items needing a leg**, the count of items with no leg on trips where the caller is owner or collaborator and which have not ended (by FR-008), linking to the unassigned-items area of the first affected trip (in-progress trips first, then the earliest start, then the smaller trip id). Notifications are not included.
- **FR-020**: Each row MUST show an icon and real text with its count ("N drafts to review", "N items need a leg", with the singular forms for one, and "in M trips" appended when more than one trip is involved), and the whole row MUST be one link at least 44px high. A count of 100 or more shows "99+".
- **FR-021**: With both counts zero and at least one trip, the region MUST show a quiet "All caught up" line with an icon; with both zero and no trips, it MUST show nothing.
- **FR-022**: Below 768px with two rows, the region MUST be collapsed by default to a one-line summary with a disclosure control that has an accessible state and works by keyboard; with one row it MUST be always visible. From 768px it MUST be expanded by default and collapsible.

**Your trips**

- **FR-023**: "Your trips" MUST list up to six accessible trips other than the Now trip, ordered: in progress by start date, then upcoming by soonest start, then past by most recent end, with a stable tie-break by trip id. It MUST be omitted when there are none, and the Now trip MUST NOT be repeated.
- **FR-024**: Each card MUST keep the existing trip-card content (name, dates, description preview, item count, and the owned or shared access badges), restyled only as needed to fit the rail and grid.
- **FR-025**: Below 768px the cards MUST form a single sideways-scrolling row with scroll snapping, each card sized so the next card peeks into view, and a visible scroll indicator; the page MUST NOT scroll sideways. From 768px they MUST form a grid, two columns from 768px and three from 992px.
- **FR-026**: The row MUST be a labelled, keyboard-focusable scrolling region with a visible focus ring; every card MUST be reachable by Tab and scroll fully into view when focused; scrolling MUST NOT be the only way to reach a trip.
- **FR-027**: An "All trips" link to the Trips page MUST be always visible, outside the scrolling row, whenever the traveler has at least one trip.

**Visitors**

- **FR-028**: The visitor hero MUST contain one headline (the page's level-one heading), one supporting sentence, a primary "Sign in" action, and a secondary "See how it works" action to the About page. It MUST use Trailhead tokens only, the display font for the headline, and the same contour treatment as the Now card, not a photograph with a dark overlay.

**Loading and failure**

- **FR-029**: While loading, the page MUST show a placeholder in the shape of the Now card, the strip, and the trips area, with a stable layout, with the placeholder shapes hidden from assistive technology and one polite status "Loading your dashboard".
- **FR-030**: On failure the page MUST show a short message that the dashboard could not be loaded and a Retry button that is at least 44px, with the message as an alert, no exception, SQL, host, or path text, and Retry unavailable while a request is in flight. After a successful retry, focus MUST move to the first section heading. An expired session MUST use the existing sign-in challenge.

**API slice**

- **FR-031**: The server MUST provide one authenticated, read-only dashboard summary endpoint, built as a vertical feature slice matching adjacent features: a thin endpoint handler, a focused service, and database access in the Database project, with request and response contracts in `TripPlanner.Contracts` and no database entity in the contract.
- **FR-032**: The summary MUST contain: the generation instant; the Now trip (when there is one) with its identity, name, dates, reference zone, phase, day number and total days or days until start, caller access, total item count, whether the caller may add items, and up to three next-up items; the attention counts (drafts, unassigned items, trips involved, and the first affected trip's id and name); up to the limit of other trips using the existing trip-summary shape; and the total number of accessible trips.
- **FR-033**: The endpoint MUST accept an optional limit for the trips area (default 6, maximum 12); out-of-range values MUST be coerced into range and non-numeric values MUST be refused with a ProblemDetails response. It MUST accept no identity or trip identifier.
- **FR-034**: Database access MUST use parameterized Dapper queries from SQL files with explicit column lists and snake_case names, scoped by the caller's id and the share rule in SQL for every trip, leg, item, and draft read. It MUST be asynchronous with the cancellation token passed through every layer, and it MUST use a number of database round trips that does not grow with the number of trips, items, or drafts.
- **FR-035**: The response size MUST be bounded: at most one Now trip, three next-up items, the trips limit, and the fixed attention counts, whatever the account holds.
- **FR-036**: Failures MUST return ProblemDetails with no exception, SQL, or implementation detail; the endpoint MUST record the same read audit event the trip list reads record, with no trip content.
- **FR-037**: The existing recent-trips endpoint MUST remain unchanged. No table, column, or migration is added; if planning finds that an index is warranted, it MUST be additive, justified by a query plan on realistic data, and recorded in the plan.

**Visual**

- **FR-038**: Only Trailhead tokens MAY be used: no raw color, radius, spacing, shadow, or duration. The Now card and the visitor hero MUST use a subtle contour background built as a repeating radial gradient from `color-mix` of `--tp-primary` over the raised surface, behind the content and decorative only; the headings MUST use the display font; the 44px target minimum applies to every action and row.
- **FR-039**: The marigold accent MUST appear only as the progress fill, MUST be decorative (the text carries the information), and MUST never signal state; the progress track MUST be visible at 3:1 against its surface in both themes.
- **FR-040**: The page MUST add no fixed or sticky element, MUST leave the sidebar and the bottom bar unchanged, and MUST take its bottom space from `--tp-bottom-nav-offset` so the last element clears the bar.
- **FR-041**: Under forced colors the Now card MUST keep a visible border and not depend on the background image; under reduced motion no animation or smooth scrolling plays; motion otherwise uses motion tokens. Print is not required.

**Accessibility**

- **FR-042**: Heading order MUST be: page "Home" at level one; the Now card, Needs attention, and "Your trips" as sections named by their own level-two headings (`aria-labelledby`); trip names in cards at level three.
- **FR-043**: The progress indicator MUST be `role="progressbar"` with `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and a text alternative equal to the status text. Live regions MUST be used only for the loading status and the error; countdown and counts MUST NOT be live regions.
- **FR-044**: Every link and action MUST have an accessible name that contains its visible label ("Open trip" may add the trip name; row links include their counts), and every count MUST be conveyed in text and with an icon, never by color alone.
- **FR-045**: The next-up list MUST be a real list; the rail's cards MUST be links with the card's trip name as the link name; the collapsible region's state MUST be exposed to assistive technology.

**Tests and documentation**

- **FR-046**: API and service tests MUST cover: success; the status rule table (FR-012) over a fixed clock; the time-zone cases of User Story 3 including a DST-spanning trip, midnight boundaries, a traveler zone different from the trip zone, a one-day trip, and zone-fallback order; next-up selection (unfinished items, ordering, travel legs, stay legs excluded, none, all finished); Now selection including overlapping trips and in progress over upcoming; limit validation and coercion; unauthenticated refusal; owner, collaborator, viewer, email-matched, and stranger isolation for every part of the response; attention counts and their scope; empty accounts; and bounded response size and round trips, using real PostgreSQL where SQL semantics matter and following the existing test projects' patterns.
- **FR-047**: Web rendering tests (bUnit, per the repository pattern) MUST cover every state: loading, error with Retry, no trips, no upcoming trip, in progress, upcoming, no items, all items finished, viewer without add link, the strip with zero, one, and two rows, collapsed and expanded, the trips area with and without other trips, and the visitor hero; plus the structure (headings, progress attributes, live regions, link names). Static CSS tests MUST follow the repository style (no raw colors, tokens only, the offset variable used, forced-colors and reduced-motion blocks present, the progress-fill-only accent rule). A browser test MUST cover the visitor hero at 360px and 1280px in both themes; signed-in browser cases MUST skip without a stored sign-in state, per the repository convention.
- **FR-048**: Existing tests that pin the old Home (the hero copy and structure, the recent-trips list, the planning tips) MUST be updated to the new behavior with no other loosening, and the existing accessibility scans MUST pass on Home with no new exclusions.
- **FR-049**: `docs/design/design-system.md` MUST be updated with the dashboard's rules (the Now card, the status table, the zone rule, the strip, the rail and grid, the contour treatment, the accent rule). This is implementation work, not part of this specification step.

### Out of Scope

- Trip page surfaces (049), forms and gradual disclosure (050), changing the sidebar or the bottom bar, notification logic and notification counts, sharing behavior, inbox behavior, and the Trips page.
- New database tables, columns, or migrations (an additive index only if planning proves it is needed).
- A live-updating dashboard, push updates, or a timer-driven refresh.
- Removing the recent-trips endpoint, changing the trip-card content, or changing how items are stored or edited.
- Weather, maps, check-in links, document wallets, or any new kind of trip data.
- Print layout for Home.

### Key Entities

- **Dashboard summary**: The one read-only response behind Home. Behavior only: it carries the generation instant, the Now trip (or none), the attention counts, the other trips, and the total accessible trips.
- **Now trip**: The single trip shown at the top. It has the trip's identity, name, dates, reference zone, phase (in progress or upcoming), day number and day count (in progress) or days to go (upcoming), the caller's access, the trip's total item count, a flag for whether the caller may add items, and up to three next-up items.
- **Next-up item**: One upcoming or current thing on the plan: a tracked item or a travel leg. It has a title, a type or mode, a start in its own local time with zone id, and its UTC start and end instants; it is never a stay leg.
- **Attention summary**: The count of drafts awaiting review, the count of items without a leg on editable, unfinished trips, the number of trips involved, and the first affected trip's id and name.
- **Trip summary (existing)**: The card shape already used by the Trips list (id, name, dates, updated time, item count, access level, owner flag, description); used unchanged for the other trips.
- **Reference time zone**: The zone chosen for a trip by the rule in FR-006, used only to decide that trip's today, phase, and day counts.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: At 360 by 640 pixels with the bottom bar showing, the trip name, status line, first next-up item, and "Open trip" action are all visible without scrolling, and "Open trip" is one tap from Home.
- **SC-002**: For 100% of the rows in the status-and-phase table (every combination of upcoming, in progress, last day, one-day trip, midnight in the trip's zone, DST-spanning trip, and a traveler zone different from the trip's), the status line, phase, and day numbers match the rules in FR-006 to FR-012.
- **SC-003**: Across the isolation scenarios (owner, collaborator, viewer, email-matched share, stranger, and forged request values), 0 trips, items, drafts, counts, or names belong to someone the caller may not see, in 100% of runs.
- **SC-004**: Home loads its data with 1 network request and no other trip or draft request, in 100% of signed-in loads; and the number of database round trips is the same for accounts with 1, 10, and 200 trips and with 0, 5, and 5,000 items.
- **SC-005**: For an account with 200 trips and 5,000 items on the test database, the dashboard summary responds in 500 ms or less at the 95th percentile, and the response never exceeds one Now trip, three next-up items, the trips limit, and the fixed counts.
- **SC-006**: Every state (loading, error, no trips, no upcoming trip, in progress, upcoming, nothing planned, nothing else planned, strip with 0, 1, and 2 rows, trips area absent and present, visitor) renders correctly in automated rendering tests, and the same states pass the accessibility scans in Day and Night at 360px and 1280px with 0 violations and 0 new exclusions where signed-in browser state is available.
- **SC-007**: Every target (actions, rows, cards, Retry, the disclosure control) measures at least 44px by 44px at 320px, 360px, 390px, and 1280px, and no page-level horizontal scroll appears from 320px upward, including at 200% text size.
- **SC-008**: A keyboard user reaches every action, row, card, and the "All trips" link in reading order with a visible focus ring, and a screen reader announces the progress as "Day D of N" and the counts as text; the page has one level-one heading and no skipped heading level.
- **SC-009**: At 360px, scrolling Home to its end leaves the last element fully visible above the bottom bar, and at 768px, 992px, and 1280px the page sits beside the sidebar with no overlap and no change to either navigation.
- **SC-010**: In both themes, every text pair measures at least 4.5:1 and every non-text and focus pair at least 3:1 (including the progress track and the text over the contour background); the static checks find 0 raw colors and the marigold accent only on the progress fill.
- **SC-011**: With 0 trips, 1 past trip, 1 upcoming trip with no items, and 1 in-progress trip with all items finished, each shows its designed state and a primary next step, with 0 blank areas and 0 error messages.
- **SC-012**: When the request fails, the page shows the plain message and Retry and exposes 0 characters of exception, SQL, host, or path text; Retry succeeds on the next attempt once the service is back.
- **SC-013**: A visitor's Home makes 0 dashboard requests and shows the hero, the three value cards, and no planning tips; a signed-in traveler's Home shows none of them.
- **SC-014**: All existing automated tests pass; the only tests changed are those that asserted the old Home (hero, recent trips, planning tips), and they now assert the new behavior.

## Assumptions

- **Trip zone**: Trips have no time-zone field of their own, so the reference zone is derived from the trip's legs and items (FR-006), falling back to the traveler's profile zone and then UTC. The rule favors where the traveler stays over where they depart from. It can disagree with a traveler's feeling for the date within a few hours of midnight; this is accepted so the answer is the same on every device and is testable.
- **Items**: The trip page counts travel legs and tracked items together as a trip's items, so "next up" does the same. Stay legs are containers and are excluded.
- **Finished items**: An item is finished when its end instant (or start instant when it has none) has passed. An item that has begun and has no end time therefore drops off the list at its start time, which is accepted.
- **Unassigned items**: "Not yet assigned to a leg" means an item whose leg is empty, the same state the trip page calls "needs a leg". Only trips where the caller can assign (owner or collaborator) and that have not ended count, so a viewer is never asked to act on something they cannot change and old trips do not nag forever.
- **Drafts**: "Waiting for review" means the Inbox's pending drafts for the signed-in traveler. Failed or discarded emails and unread notifications are not counted; the first has no review action here and the second is already on the navigation badge.
- **Shared trips**: Widening the old owner-only recent list to shared trips is intentional, because the Now card must be able to show a shared trip in progress and the Trips list already treats them as the traveler's own. Access badges show on the rail cards, as they do on the Trips list.
- **Limit**: The trips area holds six other trips (twelve at most, if a caller asks for more); the Now trip is extra. Six fills a three-column grid twice and is a reasonable phone rail.
- **Breakpoints**: The rail and the collapse apply below 768px (Bootstrap `md`), the same line as the bottom bar; the grid's third column starts at 992px, as the existing trip cards do.
- **Planning tips and photo**: The planning tips are removed for everyone, and the visitor hero drops the photograph and its dark overlay for the token-built contour surface so it reads as part of the Trailhead identity. Whether the unused image file is deleted is a planning decision.
- **Headline**: The visitor headline keeps its current words unless planning finds a reason to change them; the pinned text in existing tests changes only with that decision.
- **Dates**: Dates in the next-up list follow the design-system format with the short zone name; no relative words ("Today", "Tomorrow") are added, because an item's own zone date can differ from the trip's today.
- **Refresh**: The summary is computed at load. It is not refreshed on a timer, so it may be a day stale on a page left open overnight until the traveler reloads or returns to Home.
- **No data change**: Nothing is persisted or migrated. The service reads trips, legs, items, shares, drafts, and the traveler's profile zone; it writes only the same read audit event the trip list writes.
- **Branching**: Cut from `main` (which contains 046 and 047) and merged to `main`, independent of any other open feature branch.
- **Manual checks**: A real phone check (the rail's touch scrolling, the collapse, and the bottom bar) and a signed-in browser run with stored sign-in state supplement the automated tests and are recorded in the feature's quickstart during planning.
