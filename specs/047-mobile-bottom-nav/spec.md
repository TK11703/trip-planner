# Feature Specification: Mobile Bottom Tab Bar Navigation

**Feature Branch**: `047-mobile-bottom-nav` (cut from `main`, which already contains 046; features are not stacked)

**Created**: 2026-12-19

**Status**: Draft

**Depends on**: `032-left-sidebar-navigation` (destinations, drawer, route families), `035-design-tokens-theme-engine` (tokens, `--tp-target-min`, layers), `036-app-shell-refresh` (shell, landmarks, drawer focus rules), `039-accessibility-quality-gates` (scan and contrast tests), `045-trip-page-navigation` (the current sidebar groups: Plan, Review, Help, Account), `046-trailhead-identity` (palette, focus ring, navigation tokens)

**Input**: User description: "Mobile-first bottom tab bar navigation. On phones (below 768px) replace the drawer-as-primary-navigation with a fixed bottom tab bar for the frequent destinations, keeping the sidebar unchanged from 768px up. The user (a traveler and family, planning on desktop, reviewing on a phone while travelling) should reach the main destinations with one thumb tap and always see where they are. Tabs for signed-in users: Trips, Inbox, Add (new trip), Notifications with the existing unread badge, and More, which opens the existing navigation drawer so no destination is lost. No server, API, or database change; no change to trip pages, dashboard, or forms."

This is the second feature of the series that reshapes the app for families on phones (046 identity, 047 bottom navigation, then 048 dashboard, 049 trip surfaces, 050 gradual forms). Today every phone user must open a drawer from a toggle in the top corner before reaching any destination. The bar puts the five most frequent actions under the thumb and leaves the sidebar and its drawer as the single list of destinations. Nothing about the sidebar changes from 768px up.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Reach the main destinations with one thumb tap (Priority: P1)

A signed-in traveler on a phone, standing in an airport, taps Trips to see their trips, Inbox to review a forwarded booking, Notifications to check a change, or New Trip to start planning. None of these needs a drawer opened first.

**Why this priority**: This is the reason for the feature. The drawer costs two taps and a trip to the top corner of the screen for every move.

**Independent Test**: Sign in, open any signed-in page at 360px, and tap each of Trips, Inbox, New Trip, and Notifications in turn. Each opens its page on the first tap, and the bar is still there on the new page.

**Acceptance Scenarios**:

1. **Given** a signed-in user at a width below 768px, **When** any signed-in page loads, **Then** a bar fixed to the bottom of the screen shows five tabs in this order: Trips, Inbox, New Trip, Notifications, More.
2. **Given** the bar, **When** the user taps Trips, Inbox, or Notifications, **Then** the browser goes to the same address the sidebar link of the same name uses (`/trips`, `/inbox/drafts`, `/notifications`).
3. **Given** the bar, **When** the user taps New Trip, **Then** the browser goes to the same new-trip entry address the sidebar's New Trip link uses, with the same return address, and the page behaves as when reached from the sidebar.
4. **Given** the New Trip tab, **When** it renders, **Then** it is visually the primary action (the filled primary treatment the sidebar's New Trip link has) and still shows its text label.
5. **Given** unread notifications, **When** the bar renders, **Then** the Notifications tab shows the same count badge the sidebar shows (same number, same `99+` cap, same refresh behavior) and its accessible name includes the count.
6. **Given** zero unread notifications or a failed count request, **When** the bar renders, **Then** no badge shows and the tab works normally, exactly as in the sidebar.
7. **Given** the sidebar shows no pending indicator on Inbox, **When** the Inbox tab renders, **Then** it shows none either, and no new data request is made.

---

### User Story 2 - Always see where I am (Priority: P1)

On every signed-in page the tab for the section I am in is visibly marked, so I never wonder whether I am in Trips or the Inbox, including on a trip page, a draft being edited, or a list with filters in the address.

**Why this priority**: A bar without a reliable current marker is worse than a drawer, because the user trusts it at a glance.

**Independent Test**: Visit one address in each route family (including trip sub-pages, draft edit pages, and addresses with query strings) at 360px. Exactly the tab for that family is marked, the same item the sidebar marks at 1280px for the same address, and the marking is readable in grayscale.

**Acceptance Scenarios**:

1. **Given** an address in the Trips family (`/trips`, `/trips/{id}`, `/trips/new`, a trip edit or share page, with or without a query string), **When** the page loads, **Then** the Trips tab is marked current and no other tab is.
2. **Given** an address in the Inbox family (`/inbox`, `/inbox/drafts`, a draft edit page) or the Notifications family, **When** the page loads, **Then** the matching tab is marked current.
3. **Given** an address in a family that has no tab (Favorites, Currency converter, FAQ, About, Profile Settings), **When** the page loads, **Then** the More tab is marked current and no other tab is, and the matching item is marked current when the More drawer opens.
4. **Given** an address in no family (Home while signed in, a not-found or error page), **When** the page loads, **Then** no tab is marked current, as the sidebar marks nothing for it.
5. **Given** the New Trip tab, **When** the user is on the new-trip page, **Then** the Trips tab is the marked tab (the page belongs to the Trips family) and New Trip is not marked, matching the sidebar.
6. **Given** a marked tab, **When** it renders, **Then** it carries `aria-current="page"` (or `aria-current="true"` for More, which is not a page link), a visible indicator shape, and a heavier label, so the state is never conveyed by color alone.
7. **Given** the user navigates between pages without a full reload, **When** the address changes, **Then** the marked tab updates immediately and never shows two tabs as current.

---

### User Story 3 - More opens everything else, and nothing is lost (Priority: P1)

I tap More and the same navigation drawer I use today slides in with every destination: New Trip, Trips, Favorites, Currency converter, Inbox, Notifications, FAQ, About, Profile Settings, and Sign out. I can reach every page that I could reach from the sidebar on a desktop.

**Why this priority**: A bar with five slots only works if the rest is one tap away. Losing a destination, such as Favorites or Sign out, would be a regression.

**Independent Test**: At 360px, tap More, confirm the drawer lists every item the sidebar lists at 1280px in the same groups and order, open each one, and confirm Escape, the backdrop, the close button, and choosing a destination all close the drawer and return focus sensibly.

**Acceptance Scenarios**:

1. **Given** the bar, **When** the user taps More, **Then** the existing navigation drawer opens with the same groups (Plan, Review, Help, Account), items, labels, icons, and account block the sidebar shows, and nothing is added to or removed from it.
2. **Given** the open drawer, **When** it renders, **Then** it is a modal dialog: the rest of the page and the bar are inert, focus moves into it, Tab and Shift+Tab stay inside it, and the page behind does not scroll.
3. **Given** the open drawer, **When** the user presses Escape, taps the backdrop, taps Close, or chooses a destination, **Then** the drawer closes; for the first three, focus returns to the More tab.
4. **Given** the More tab, **When** it renders, **Then** it exposes `aria-expanded` (true while the drawer is open) and `aria-controls` pointing at the drawer, and its accessible name is "More".
5. **Given** the open drawer on a phone, **When** the user chooses Favorites, Currency converter, FAQ, About, Profile Settings, or Sign out, **Then** it behaves exactly as the same item does in the sidebar today.
6. **Given** a destination is added to or removed from the sidebar groups in future, **When** the drawer renders, **Then** it reflects the change with no second edit, because the sidebar groups remain the single list of destinations.

---

### User Story 4 - The bar never gets in my way (Priority: P1)

The bar sits where my thumb is, but it never hides the last line of a page, the save button of a form, a notice, a dialog, or the field I am typing in. On a phone with a notch or a home-indicator strip, it clears the system area.

**Why this priority**: A fixed bar that hides content or fights the on-screen keyboard makes the app worse than the drawer it replaces.

**Independent Test**: At 360px, scroll every key page (Trips, a trip, the Inbox, Favorites, Profile, a long form) to the end and confirm the last element sits fully above the bar. Focus a text field and confirm the bar does not sit over the keyboard. Trigger a notice, open the chat, and open a confirmation dialog and confirm none is covered by the bar. On an emulated notched device, confirm the bar's content clears the safe area.

**Acceptance Scenarios**:

1. **Given** the bar is visible, **When** a page is scrolled to its end, **Then** the main content has enough bottom space that its last element, including any button, is fully visible above the bar and its safe-area padding.
2. **Given** a notched phone or a device with a home indicator, **When** the bar renders, **Then** its tabs sit above the bottom safe-area inset, the bar's background extends under the inset, and no tab is cut off or overlapped by the system area.
3. **Given** a feedback notice (`FeedbackHost`) appears while the bar is visible, **When** it shows, **Then** it is fully visible above the bar, never behind it, and keeps its existing behavior.
4. **Given** the trip data chat button, **When** the bar is visible, **Then** the button sits above the bar and overlaps no tab; the open chat panel and the opened drawer cover the bar and make it inert; native dialogs (`AppDialog`, `ConfirmDialog`) cover it as they cover the rest of the page.
5. **Given** a text-entry field gains focus on a screen below 768px, **When** the on-screen keyboard opens, **Then** the bar is hidden (not left above the keyboard) and returns when focus leaves text entry; moving between two text fields does not make the bar flicker.
6. **Given** the bar is hidden because a field has focus, **When** the user finishes and focus moves to a button or leaves the field, **Then** the bar reappears and no content jumps (the bottom space reserved for the bar stays in place).
7. **Given** the unhandled-error banner appears, **When** it shows, **Then** it is visible above the bar.
8. **Given** the page is printed, **When** the print layout renders, **Then** the bar is not part of it.

---

### User Story 5 - Desktop and tablet are untouched, and resizing switches cleanly (Priority: P1)

At 768px and wider I see the same sidebar and behavior I see today. If I rotate my phone or resize a window across the 768px line, the navigation switches over cleanly: the bar appears or disappears, nothing stays stuck open, and the page I am on stays marked.

**Why this priority**: The sidebar is how the planning half of this app is used on desktop; a regression there defeats the purpose of making the phone better.

**Independent Test**: At 768px, 992px, and 1280px, compare the sidebar (rail, expanded, drawer toggle, groups, badge, focus behavior) with the pre-change build: no difference. Drag the window width across 768px (with the drawer open and closed, and on different pages) twenty times: the correct navigation shows each time, no drawer stays open, and the current item stays marked.

**Acceptance Scenarios**:

1. **Given** a width of 768px or more, **When** any page loads, **Then** the bar is not displayed or exposed, and the sidebar renders and behaves exactly as before this feature (collapse, expand, rail, drawer toggle between 768px and 991px, groups, badge, current marking, focus order).
2. **Given** a width from 768px to 991px, **When** the page loads, **Then** the drawer toggle and drawer behave exactly as today and there is no bar.
3. **Given** a width below 768px and a signed-in user, **When** the page loads, **Then** the drawer toggle (hamburger) is not displayed, because More replaces it as the way to open the drawer.
4. **Given** the drawer is open below 768px, **When** the width grows to 768px or more, **Then** the drawer closes, the bar disappears, the page behind is interactive again, and focus is not left on a control that is no longer displayed.
5. **Given** a width of 768px or more, **When** the width shrinks below 768px, **Then** the bar appears, the sidebar rail or drawer toggle for that width is replaced as described above, and the current item is marked on the bar.
6. **Given** a rotation from landscape to portrait on a phone, **When** the width crosses 768px, **Then** the same clean switch occurs without a reload.
7. **Given** Blazor prerendering and the moment before interactivity, **When** the first frame paints at a phone width, **Then** the bar is shown (decided by media query, not by script) and the page never shows a desktop sidebar or a duplicate navigation.

---

### User Story 6 - Screen reader, keyboard, and display preferences keep working (Priority: P2)

A screen-reader user finds the bar as one named navigation landmark, hears which tab is current and how many notifications are unread, and never meets two navigations at once. A keyboard user tabs through the bar in order with a visible focus ring. The bar looks right in Day and Night, with forced colors, with reduced motion, and at larger text sizes.

**Why this priority**: The 039 quality gates apply to every shell change, and a bar duplicated beside the sidebar would double the landmarks.

**Independent Test**: With a screen reader and keyboard at 360px, move through the landmarks, hear the bar's name, the current tab, and the unread count, and tab through all five tabs. Run the accessibility scans in both themes at 360px and at 1280px, then repeat with forced colors, reduced motion, and 200% text.

**Acceptance Scenarios**:

1. **Given** the bar, **When** its structure is read by assistive technology, **Then** it is a `nav` landmark named "Quick navigation", distinct from the sidebar's "Primary navigation" and the drawer's names, and each tab has a visible text label that is contained in its accessible name.
2. **Given** a width below 768px, **When** the page is read by assistive technology with the drawer closed, **Then** only the bar's navigation is exposed; the sidebar's navigation is hidden or inert; with the drawer open, only the drawer's navigation is exposed and the bar is inert.
3. **Given** a width of 768px or more, **When** the page is read, **Then** only the sidebar's navigation is exposed and the bar is absent from the accessibility tree.
4. **Given** keyboard focus, **When** the user tabs, **Then** the bar's tabs follow the main content in focus order, in visual order, each shows the 046 blue focus ring (2px, 2px offset) fully visible and not clipped by the screen edge, and Enter or Space activates More and Enter activates the links.
5. **Given** forced-colors mode, **When** the bar renders, **Then** all tabs, the current-tab indicator, the badge, and the focus ring remain visible using system colors, and the current tab is still distinguishable.
6. **Given** reduced-motion preference, **When** the bar shows, hides, or marks a tab, **Then** no animation plays; otherwise any motion uses the existing motion tokens.
7. **Given** Day and Night, **When** the bar renders, **Then** every text, icon, indicator, badge, and focus pair meets its contrast threshold (4.5:1 text, 3:1 non-text and focus) and the bar uses only design tokens and the existing icon set.
8. **Given** the text size is increased to 200% or the browser font size is set large, **When** the bar renders at 320px, **Then** every label stays fully visible (wrapping is allowed, truncation is not), targets stay at least 44px, and the page still scrolls to its end above the bar.

---

### User Story 7 - Visitors who are not signed in see no bar (Priority: P2)

A visitor who has not signed in sees the same public navigation as today and no bottom bar. They are never offered a tab the server would refuse.

**Why this priority**: The bar's tabs are all signed-in destinations; offering them to visitors would lead to sign-in redirects.

**Independent Test**: Load Home, FAQ, and About signed out at 360px: no bar, and the drawer toggle and the public destinations (Home, FAQ, About, Sign in) work as today. Sign in and see the bar; sign out and see it gone.

**Acceptance Scenarios**:

1. **Given** a signed-out visitor at any width, **When** any page loads, **Then** no bottom bar shows and the sidebar and drawer toggle behave exactly as today.
2. **Given** a signed-in user, **When** they sign out (or their session ends and the signed-out state loads), **Then** the bar is gone on the next render and the drawer toggle is back; **When** a visitor signs in, **Then** the bar appears on the next render.
3. **Given** a signed-out visitor, **When** the page renders, **Then** no signed-in destination appears anywhere in the navigation and no notification request is made (as today).

---

### Edge Cases

- **Page with no current tab**: Home while signed in, not-found, and error pages mark no tab, matching the sidebar. The bar is still shown so the user can move on.
- **More current while closed**: The More tab shows the current state when the page belongs to a family that has no tab; this is the only hint the user has that "I am in More's world", so it must not depend on color alone.
- **Query strings, fragments, and trailing slashes**: Current marking ignores query strings and fragments, and uses the same path rules as the sidebar for trailing slashes and letter case; the bar can never disagree with the sidebar for any address.
- **Unsaved changes**: Tabbing away from a form with unsaved changes triggers the same leave confirmation as a sidebar link does. The bar never bypasses a guard.
- **Notification count updates**: When the count changes while the user is on a page (a new notification arrives or items are read), the badge and the tab's accessible name update at once, without a reload; no new request is introduced.
- **Count of 100 or more, and failure to load**: The badge caps at `99+` as the sidebar does; on failure there is no stale or zero badge.
- **Interactivity not ready**: Before the interactive connection attaches, the link tabs (Trips, Inbox, New Trip, Notifications) work as plain links. A tap on More in that moment is not silently lost: it opens the drawer once interactivity is ready, or the control shows that it is unavailable until then. The drawer's destination list is not visible on first paint.
- **Text-entry focus on larger phones and tablets in portrait**: The hide-on-focus rule applies below 768px only; from 768px the bar is absent anyway.
- **Hardware keyboard on a narrow window**: The bar still hides while a text field has focus; it reappears when focus leaves the field. Tabbing out of the last field brings it back.
- **Select lists, checkboxes, radios, buttons**: Focusing these does not hide the bar; only controls that raise the on-screen keyboard do (text, search, email, URL, telephone, number, date and time inputs, text areas, and editable content).
- **Landscape phones**: A phone in landscape is below 768px wide in most cases and shows the bar; the bar stays compact in height, and content still clears it. Landscape widths of 768px and above show the sidebar.
- **Very narrow widths (320px)**: Five tabs fit without horizontal scrolling, each at least 44px high and wide enough for a 44px touch target; labels are fully visible, using the smallest legible size and content-based widths if needed.
- **Larger text**: At 200% text the bar may grow taller; the content's bottom space follows the bar's real height, so nothing is hidden.
- **Safe-area changes on rotation**: The inset is read live from the system, so a rotation never leaves a stale gap or an overlap.
- **Editor panel**: The right-hand editor panel opens only at 992px and wider, so it never meets the bar. If a panel is open and the window shrinks below 992px, the existing redirect to the full-page form applies and the bar appears normally.
- **Overlays**: The drawer, the chat panel, native dialogs, and feedback notices all sit above the bar; while any of them covers it, its tabs are not reachable by keyboard or screen reader.
- **Page content with its own fixed or sticky regions**: Existing sticky headers keep working. No existing fixed element may end up behind the bar; the trip chat button and notices are lifted above it.
- **Browser zoom and resize crossing 768px**: Crossing the line in either direction closes an open drawer, restores focus to a displayed control or the page, and never leaves the page inert.
- **Right-to-left**: Tab order follows reading order in either direction; layout uses logical properties where the rest of the shell does.
- **Print**: The bar is not printed and the print layout is unchanged.
- **Back and forward navigation**: Current-tab marking follows the address after history navigation without a reload.

## Requirements *(mandatory)*

### Functional Requirements

**Presence and breakpoints**

- **FR-001**: For signed-in users, the system MUST show a fixed bottom tab bar at viewport widths below 768px, and MUST NOT display or expose it at 768px and wider.
- **FR-002**: Showing and hiding the bar by width MUST be decided by CSS media queries (matching Bootstrap's `md` breakpoint at 768px) so the correct navigation appears on first paint, with no script width check required for visibility.
- **FR-003**: Signed-out visitors MUST NOT see the bar at any width; their navigation (sidebar and drawer toggle with Home, FAQ, About, Sign in) MUST be unchanged.
- **FR-004**: The bar MUST appear only when the same authorization state the sidebar uses reports a signed-in user, and MUST appear or disappear with that state.
- **FR-005**: At 768px and wider, the sidebar (rail, expanded, and the drawer toggle between 768px and 991px) MUST be visually and behaviorally unchanged, including its markup-driven accessibility, collapse and drawer behavior, groups, badge, and focus handling.
- **FR-006**: For signed-in users below 768px, the sidebar's drawer toggle MUST NOT be displayed; More MUST be the way to open the drawer.

**Tabs and destinations**

- **FR-007**: The bar MUST contain exactly five tabs, in this order: Trips, Inbox, New Trip, Notifications, More. Visible labels MUST match the sidebar's labels for the same destinations.
- **FR-008**: Each destination tab (Trips, Inbox, New Trip, Notifications) MUST be a link to the same address the corresponding sidebar link uses, MUST use icons from the existing `ActionIcon` set, and MUST NOT introduce a new route.
- **FR-009**: The destination list (label, address, icon, route family, audience) MUST be defined once and used by both the sidebar and the bar; the route-family logic that marks the current item MUST be shared, not copied, so that a destination or family change updates both.
- **FR-010**: The New Trip tab MUST be styled as the primary action using primary and on-primary tokens and MUST never be marked as the current page.
- **FR-011**: The Notifications tab MUST show the same unread count as the sidebar badge, from the same count state, with the same cap (`99+`), the same hiding at zero or on failure, and no additional request. Its accessible name MUST include the count when it is above zero, in the same form as the sidebar ("Notifications N total").
- **FR-012**: The Inbox tab MUST show no indicator unless the sidebar's Inbox item shows one; this feature adds none.
- **FR-013**: The More tab MUST be a button that opens the existing navigation drawer, with `aria-expanded`, `aria-controls`, and the accessible name "More". The drawer MUST list every destination in every group the sidebar lists, unchanged.
- **FR-014**: Below 768px, the drawer MUST keep its existing behavior: modal dialog semantics, focus moves in, focus is trapped, the rest of the page and the bar are inert while it is open, Escape, backdrop, and Close dismiss it, choosing a destination closes it, and the page behind does not scroll.
- **FR-015**: When the drawer is dismissed by Escape, the backdrop, or Close, focus MUST return to the More tab (not to the hidden hamburger toggle).

**Current state**

- **FR-016**: Exactly one tab at most MUST be marked current for any address. A page in the Trips, Inbox, or Notifications family MUST mark its tab; a page in a family with no tab (Favorites, Currency converter, FAQ, About, Profile Settings) MUST mark More; a page in no family MUST mark none.
- **FR-017**: For every address, the bar's current tab MUST be consistent with the sidebar's current item: the same route-family decision, including addresses with query strings, fragments, and trailing slashes, and including updates after in-app navigation, browser Back and Forward, and enhanced navigation without a reload.
- **FR-018**: A tab that is a page link MUST carry `aria-current="page"` when current; More, when current, MUST carry `aria-current="true"`. The current state MUST be shown by an indicator shape and a heavier label weight in addition to color, so it is visible without color.
- **FR-019**: When the drawer opens, the item for the current page MUST be marked as the sidebar marks it (`aria-current="page"`).

**Layout and overlays**

- **FR-020**: Every tab MUST have a touch target at least `--tp-target-min` (44px) high and wide, and all five MUST fit in the viewport width without horizontal scrolling from 320px upward.
- **FR-021**: Each tab MUST show an icon and a visible text label at all times (no icon-only tabs), and labels MUST NOT be truncated or clipped at 320px or at 200% text size; wrapping and content-based tab widths are allowed.
- **FR-022**: The bar MUST add bottom padding equal to the device's bottom safe-area inset (`env(safe-area-inset-bottom)`), with its background extending under the inset, and MUST NOT let tabs be cut off or overlapped by the system area.
- **FR-023**: While the bar is shown, the main content MUST have bottom space equal to the bar's actual height (including the safe-area inset and larger text), so the last element on every page is fully visible above the bar. The space MUST come from one layout value, not a fixed number repeated in several places.
- **FR-024**: The bar MUST sit above page content and sticky page headers, and MUST sit below the drawer and its backdrop, the trip chat panel, native dialogs, feedback notices, the skip link, and the unhandled-error banner, using the existing layer tokens.
- **FR-025**: While the bar is shown, feedback notices (`FeedbackHost`) and the trip data chat button MUST be positioned above the bar and its safe-area inset so neither is covered, and neither MUST overlap a tab.
- **FR-026**: While the drawer, the chat panel, or a modal dialog covers the bar, the bar MUST be inert (not focusable and not exposed to assistive technology); when they close, it MUST be restored.
- **FR-027**: Below 768px, while a text-entry control (text-like inputs, text areas, and editable content) has focus, the bar MUST be hidden so it does not sit above the on-screen keyboard, and MUST return when focus leaves text entry. Moving focus directly between text-entry controls MUST NOT make the bar flicker, and the bottom space reserved by FR-023 MUST stay in place so no content jumps.
- **FR-028**: The bar MUST NOT be displayed in print output.
- **FR-029**: Crossing the 768px boundary in either direction MUST close an open drawer, leave no part of the page inert, and not leave focus on a control that is no longer displayed. The existing 992px behavior (closing the drawer and resetting the rail) MUST be preserved.
- **FR-030**: Before the interactive connection is ready, the link tabs MUST work as plain links; a tap on More MUST NOT be silently lost (it opens the drawer when ready or is shown as unavailable until then); and below 768px the drawer's destination list MUST NOT be visible on first paint.

**Accessibility and theming**

- **FR-031**: The bar MUST be one `nav` landmark with the accessible name "Quick navigation", distinct from every other navigation name on the page, and placed after the main content in focus order.
- **FR-032**: At any viewport width, at most one of the sidebar navigation and the bar's navigation MUST be exposed to assistive technology and keyboard at a time (the other hidden or inert), and the skip link MUST remain the first focusable element.
- **FR-033**: The bar MUST use only design tokens (the navigation tokens the sidebar uses for background, text, muted text, and active state; primary and on-primary for New Trip; danger and on-danger for the badge; the border and focus tokens), MUST introduce no raw color, MUST prefer Bootstrap utilities (such as `d-md-none`) over custom CSS where they suffice, and MUST use only `ActionIcon` icons (no emoji).
- **FR-034**: Text and badge pairs MUST measure at least 4.5:1 and the current-tab indicator, icon, and focus ring at least 3:1 against the bar background in both Day and Night.
- **FR-035**: Focus MUST use the 046 focus ring (2px blue with a 2px offset) and MUST NOT be clipped by the bar's edges or the screen edge.
- **FR-036**: Under `forced-colors: active`, the bar MUST keep visible borders, a distinguishable current tab, and a visible focus ring using system colors. Under `prefers-reduced-motion: reduce`, the bar MUST show, hide, and change state with no animation; otherwise any motion MUST use the motion tokens.

**Scope guards, tests, and documentation**

- **FR-037**: The feature MUST make no server, API, authentication, authorization, or database change, MUST add no new network request (the count is the sidebar's), and MUST change no trip page, dashboard, form, or other page content. Only shell chrome (the bar, the toggle's visibility below 768px, bottom space, and the lifted chat button and notices) changes.
- **FR-038**: The feature MUST NOT change the sidebar's groups, labels, destinations, or routes, and MUST add no route.
- **FR-039**: Automated tests MUST cover: the tab inventory and order; that tab labels and addresses equal the sidebar's entries for the same destinations; current-tab parity with the sidebar over a table of addresses (all families, query strings, fragments, trailing slashes, none); badge count, cap, hiding, and accessible name; visitor absence; and that no second route-family definition exists. Existing tests that assert a single navigation landmark MUST be updated to assert unique landmark names and one exposed navigation per width, with no other loosening.
- **FR-040**: Browser tests MUST cover, at 360px (and 320px where noted): the five tabs and their targets, current-tab states, the More drawer open, dismiss, and focus return, the hide-on-focus behavior, notices and the chat button above the bar, bottom space on a long page, and switching across 768px with the drawer open and closed; and the existing accessibility scans MUST pass in both themes at 360px and 1280px with no new exclusions.
- **FR-041**: `docs/design/design-system.md` MUST be updated with the bar's rules: breakpoints, the five tabs, the single destination list, the landmark names, the keyboard and overlay rules, and the layer order. (This is implementation work, not part of this specification step.)

### Out of Scope

- The dashboard (048), trip surfaces (049), and gradual forms (050).
- Changing sidebar groups, labels, or destinations; adding routes; adding an Inbox pending count or any other new data.
- A bar for signed-out visitors, for tablets (768px and wider), or for desktop.
- Changes to the sidebar's look, rail, or drawer between 768px and 991px; swipe gestures; moving the Profile or account block out of the drawer; theme-selection changes.
- Any change to trip pages, forms, the editor panel, the timeline, or the table.

### Key Entities

- **Navigation destination**: A named place the user can go (label, address, icon, route family, audience: signed-in or public). The sidebar groups are the single list; the bar and the drawer present them.
- **Route family**: The set of addresses that mark one destination current (for example every address under `/trips`). Shared by the sidebar and the bar.
- **Quick tab**: One of the five bar slots. Four are destination links (Trips, Inbox, New Trip, Notifications); More is a button that opens the drawer.
- **Unread notification count**: The existing signed-in count shown on the sidebar badge; read-only here.
- **Bar height**: A single layout value (including the safe-area inset and larger text) that bottom space, notices, and the chat button are derived from.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: At 360px, a signed-in user reaches Trips, Inbox, New Trip, and Notifications with one tap from any signed-in page, and every other destination the sidebar offers (Favorites, Currency converter, FAQ, About, Profile Settings, Sign out) with two taps (More, then the item); 0 destinations are lost compared with the sidebar.
- **SC-002**: For 100% of the addresses in the parity table (every route family, trip sub-pages, draft edit pages, query-string and fragment variants, trailing-slash variants, and no-family pages), the bar's current tab is consistent with the sidebar's current item, and never more than one tab is marked.
- **SC-003**: Every tab measures at least 44px by 44px at 320px, 360px, 390px, 412px, and 767px wide, with no horizontal scrolling and no truncated or clipped label, including at 200% text size.
- **SC-004**: On every key page (Trips, a trip, Inbox, Notifications, Favorites, Currency converter, Profile, a long form), the last element scrolled to the end is fully visible above the bar with the safe-area inset in both orientations; 0 elements are hidden behind the bar.
- **SC-005**: Focusing a text field on a screen below 768px hides the bar every time, with no flicker when moving between fields, and the bar returns when focus leaves text entry; no content shifts when it does so.
- **SC-006**: Feedback notices, the chat button, the chat panel, the drawer, native dialogs, and the unhandled-error banner are never covered by the bar in 100% of the checked states, and the bar is inert while any of the covering ones is open.
- **SC-007**: In the accessibility scans in Day and Night at 360px and 1280px, the bar adds 0 violations and 0 exclusions; exactly one primary navigation landmark is exposed at each of 360px, 800px, and 1280px (plus the drawer's when open), with unique names; text pairs measure at least 4.5:1 and non-text and focus pairs at least 3:1.
- **SC-008**: At 768px, 992px, and 1280px, the sidebar in a side-by-side comparison with the pre-change build shows no visual or behavioral difference (rail, expanded, groups, badge, current marking, drawer toggle, focus).
- **SC-009**: Crossing the 768px line 20 times (with the drawer open and closed, and on different pages) always shows the correct navigation, leaves 0 stuck open drawers and 0 inert pages, preserves the current marking, and logs 0 script errors.
- **SC-010**: At first paint at 360px and at 1280px the correct navigation is visible with 0 frames showing the wrong one (no desktop sidebar on a phone, no bar on a desktop, no visible drawer list), with and without interactivity ready.
- **SC-011**: The change adds 0 network requests, 0 routes, and 0 API, database, or authorization changes; the notification count is requested exactly as often as before.
- **SC-012**: Printing any page produces output with no bar; forced-colors and reduced-motion checks pass with the bar's states visible and no animation.
- **SC-013**: All existing automated tests pass; the only tests changed are those that asserted a single navigation landmark, and they now assert unique names and one exposed navigation per width.

## Assumptions

- **Breakpoint**: The bar breakpoint is 768px (Bootstrap `md`, already used by the trip surfaces and Trips list). The sidebar's own drawer breakpoint stays at 992px, so between 768px and 991px the existing drawer toggle and drawer remain exactly as today, and the bar appears only below 768px.
- **Labels**: The brief names the third tab "Add" (the primary create action). Its visible label is the sidebar's existing label, "New Trip", so the label matches the destination and the accessible name contains the visible text; it also avoids confusion with the trip page's Add menu (045).
- **Destination list**: The existing sidebar destinations are authoritative: New Trip, Trips, Favorites, Currency converter, Inbox, Notifications, FAQ, About, Profile Settings, Sign out. The drawer is the sidebar content as is, so Trips, Inbox, New Trip, and Notifications appear in both the bar and the drawer; only their definition is shared, so this is not duplicated route knowledge.
- **Inbox indicator**: The sidebar shows only a notification badge today, so the bar shows only that. Adding an Inbox pending count would need a new data request and is out of scope.
- **Visitors**: A visitor has only Home, FAQ, About, and Sign in, which the existing drawer already serves; a bar would add little and risks exposing signed-in tabs. Visitors keep the drawer toggle at phone widths.
- **Hiding on focus**: Hiding (rather than lifting) the bar while a text field has focus is chosen because browsers differ in how they resize the viewport for the on-screen keyboard; hiding is consistent everywhere and never leaves the bar above the keyboard. It uses CSS where the browser supports it, with script only where CSS cannot express it, so the show and hide by width stays CSS-only.
- **Focus order**: The bar follows the main content in focus order, as bottom bars conventionally do, and is reachable through the landmark list; the skip link stays first. A keyboard user reaching the bar must tab through page content first, which is accepted for a phone-first control.
- **More marking**: Because More stands in for several pages, marking it current when the page belongs to its family is the only way a sighted user sees where they are; it uses `aria-current="true"` because it is a button, not a page link.
- **First-paint behavior**: Below 992px the drawer's list is shown until interactivity attaches today; this feature hides it on first paint below 768px for signed-in users and leaves 768px to 991px as is. This is confirmed against the running app during planning.
- **No data change**: Nothing is persisted or migrated; the notification count and authorization state are read, never changed.
- **Branching**: Cut from `main` (which contains 046) and merged to `main`, independent of any other open feature branch.
- **Manual checks**: Real-device checks (a notched phone in portrait and landscape, and an on-screen keyboard) supplement the emulated browser tests and are recorded in the feature's quickstart during planning.
