# Feature Specification: Left Sidebar Navigation

**Feature Branch**: `032-left-sidebar-navigation`
**Created**: 2026-10-19
**Status**: Draft
**Input**: User description: "We need to adjust the user interface to use the space a little more efficiently. I want to make a switch from a top nav menu to a left vertical menu which includes some additional information. The footer will be removed."

**Clarification (2026-10-19)**: The menu is full-height, grouped and collapsible. Preserve all current links and account-dropdown destinations, move theme selection into it, add Shared for trips shared with (not owned by) the user, and prominently expose New Trip. Keep Sign in available on the home page. Breadcrumbs are the first content in the visually separate right-side page area. This clarification resolves the previously unspecified additional-information request; no other sidebar information is requested.

## User Scenarios & Testing

### User Story 1 - Navigate from a left-side menu (Priority: P1)

A traveler opens Trip Planner and uses a vertical menu along the left side of the application to reach the main pages and account destinations that are currently available from the top navigation and footer.

**Why this priority**: Replacing the top navigation is the central requested change. Users need their existing destinations to remain easy to find while the layout changes.

**Independent Test**: At a wide viewport, verify that the top horizontal navigation is replaced by a left-side vertical menu and that every existing global destination remains reachable from it.

**Acceptance Scenarios**:

1. **Given** a visitor is not signed in, **When** they view any standard application page, **Then** the left-side menu offers the same public destinations and sign-in action that are currently available.
2. **Given** a user is signed in, **When** they view any standard application page, **Then** the left-side menu offers the current signed-in destinations, account identity, sign-out action, and unread-notification indicator when applicable.
3. **Given** a user selects a destination in the menu, **When** that destination loads, **Then** the user reaches the same page and the active destination is distinguishable.
4. **Given** the unread-notification count cannot be obtained, **When** the menu is displayed, **Then** navigation remains usable and no stale count is presented.
5. **Given** a signed-in user has owned trips and trips shared with them, **When** they select Shared, **Then** only non-owned trips with current shared access appear; Trips remains the owned-trip list.
6. **Given** a signed-in user opens the menu, **When** they inspect its groups, **Then** New Trip is prominent and all existing account-dropdown destinations and the theme selector are directly reachable without an account dropdown.
7. **Given** a visitor opens Home, **When** navigation is collapsed, **Then** a Sign in link is still available in the home content.
8. **Given** a standard page has breadcrumbs, **When** it loads directly or in a new tab, **Then** the full breadcrumb trail is the first right-side page content, visually separate from the menu, and ancestor links retain normal browser link behavior.

### User Story 2 - Keep navigation usable on narrow screens (Priority: P1)

A traveler using a narrow screen can still reach the application destinations without the new left-side navigation obscuring the page or forcing horizontal scrolling.

**Why this priority**: The existing application supports phone-sized screens, so changing the global navigation must not make those users lose access.

**Independent Test**: At a 360-pixel-wide viewport, navigate to the public and signed-in destinations using the available responsive menu controls and verify that the page does not require horizontal scrolling to reach them.

**Acceptance Scenarios**:

1. **Given** the application is viewed at a narrow viewport, **When** the user opens or uses navigation, **Then** all destinations available to that user remain reachable through a layout appropriate to the viewport.
2. **Given** navigation is collapsed or otherwise adapted for a narrow viewport, **When** the user interacts with it by keyboard, **Then** its controls are operable and the menu's expanded or collapsed state is communicated.
3. **Given** an expanded desktop menu, **When** the user collapses it, **Then** the content area gains width and an accessible control can restore every menu item.
4. **Given** an open narrow-screen menu, **When** the user presses Escape or chooses a destination, **Then** it closes; dismissal restores focus to its opener and navigation moves focus to the destination heading.
5. **Given** a short viewport or many menu items, **When** the user scrolls the menu, **Then** every item and its controls remain reachable within a viewport-height menu without forcing horizontal page scrolling.

### User Story 3 - Use the application without a footer (Priority: P1)

A traveler views application pages without a page footer, with any useful destinations or controls previously available only in the footer still available elsewhere in the left-side menu.

**Why this priority**: Footer removal is an explicit part of the requested layout change, and removing it must not remove access to its useful controls.

**Independent Test**: Visit representative public and signed-in pages and verify that the application footer is absent while About, FAQ, and theme selection remain reachable from the left-side menu.

**Acceptance Scenarios**:

1. **Given** a standard application page is displayed, **When** the user reaches the bottom of its content, **Then** no application footer is rendered.
2. **Given** a user needs About, FAQ, or theme selection, **When** they use the left-side menu, **Then** those destinations or controls remain available under the same access conditions as before.

### Edge Cases

- A user signs in or out while using the application; the menu reflects the user's current authorization state and does not expose signed-in-only destinations to a visitor.
- The unread-notification count is zero or unavailable; the menu does not show an incorrect unread indicator and other navigation remains usable.
- A page is opened directly or reloaded; the global menu remains present and correctly identifies the current destination.
- At narrow viewports, menu controls do not cover the primary page content in a way that prevents reaching or using it.
- A keyboard-only user can reach, operate, and leave the navigation controls, with visible focus and an accessible indication of the current destination.
- Shared access is revoked, a trip is deleted, or the user has no shared trips; the list must not reveal unauthorized data and must provide an appropriate empty/error state.
- A print view or other intentionally shell-free document is opened; it stays free of global navigation and footer.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST replace the top horizontal global navigation with a vertical navigation menu positioned on the left side of standard application pages at wide viewports.
- **FR-002**: The menu MUST preserve the destinations currently available through global navigation: Home, Trips for signed-in users, FAQ, and About.
- **FR-003**: For signed-in users, the menu MUST preserve access to Profile, Favorites, Inbox, Notifications, and Sign out; for visitors, it MUST preserve the Sign in action and MUST NOT expose signed-in-only destinations.
- **FR-004**: The menu MUST continue to show the signed-in user's existing account identity and an unread-notification indicator when the unread count is greater than zero. If the count is unavailable, navigation MUST remain usable without presenting a stale count.
- **FR-005**: The theme-selection control currently available in the footer MUST remain reachable to signed-in users after the footer is removed.
- **FR-006**: The application footer MUST be removed from standard application pages, including its copyright notice and footer region. This change MUST NOT remove the About, FAQ, or theme-selection capabilities, which are covered by FR-002 and FR-005.
- **FR-007**: The left-side menu MUST show which destination corresponds to the current page in a way distinguishable from inactive destinations.
- **FR-008**: At narrow viewport sizes, the menu MUST adapt so all destinations available to the user remain reachable without requiring horizontal page scrolling. The menu MUST NOT prevent users from accessing the primary page content.
- **FR-009**: Navigation MUST remain operable by keyboard and expose a meaningful accessible name and menu state where it can be collapsed or expanded. Keyboard focus MUST remain visible, and the current destination MUST be programmatically identifiable.
- **FR-010**: The menu MUST group existing and requested items into meaningful categories: trip navigation and New Trip, account destinations and authentication actions, help/information, and appearance. All current account-dropdown destinations MUST be individually reachable from the menu. No unrelated sidebar information is required.
- **FR-011**: The navigation change MUST preserve existing destination behavior and access restrictions except for the explicitly requested separation of owned Trips from Shared; it MUST NOT change existing shared-trip viewing or editing permissions.
- **FR-012**: The expanded left menu MUST occupy the full available viewport height, with all items reachable when its content exceeds that height.
- **FR-013**: The menu MUST be collapsible at wide and narrow viewports and provide an accessible way to reopen it. Collapsing MUST reclaim content width at wide viewports; closing the narrow-screen menu MUST leave the primary page content unobscured.
- **FR-014**: Signed-in users MUST have a Shared destination listing trips currently shared with them, excluding trips they own. Trips MUST list their owned trips. Unrelated users and revoked memberships MUST NOT grant Shared visibility, and an empty Shared list MUST be clearly identified.
- **FR-015**: The signed-in menu MUST include a visually prominent New Trip link to the existing trip-creation flow. Visitors MUST NOT receive an unauthorized creation action.
- **FR-016**: The home page MUST provide a Sign in link in its content for visitors independently of whether the menu is open.
- **FR-017**: Breadcrumbs, where the page has a trail, MUST be the first content in the right-side page area, visually separated from the left menu. Existing full entry-page trails and normal anchor/new-tab behavior MUST be preserved; the menu MUST NOT replace breadcrumbs.
- **FR-018**: Intentionally shell-free print/document layouts MUST remain free of the global menu and footer; the redesign MUST NOT insert standard page chrome into them.

### Key Entities

- **Navigation destination**: A global page or action currently surfaced by the top navigation or footer, including its existing access conditions.
- **Signed-in user summary**: The existing account identity and unread-notification count shown in global navigation.
- **Trip list audience**: Owned trips versus non-owned trips accessible through a current sharing membership, preserving the existing trip and permission model.
- **Navigation presentation state**: Expanded/collapsed menu state and responsive open/closed state; not a new account preference.

## Success Criteria

### Measurable Outcomes

- **SC-001**: On wide viewports, 100% of the current global navigation destinations and footer-only capabilities remain reachable from the left-side menu.
- **SC-002**: On wide viewports, the global menu is vertical and left-aligned, and no application footer region is displayed on standard application pages.
- **SC-003**: At a 360-pixel-wide viewport, users can reach all destinations available to them without horizontal page scrolling.
- **SC-004**: In signed-in and visitor states, users can identify the current page and distinguish available destinations in 100% of the navigation checks.
- **SC-005**: Keyboard-only users can reach and operate the navigation controls, and can identify focus and the current destination, without using a pointer.
- **SC-006**: Except for the specified separation of owned Trips from Shared, existing access restrictions, destination behavior, account identity, unread-count behavior, and theme-selection availability are preserved.
- **SC-007**: For a fixture with owned, shared, revoked, and unrelated trips, Trips and Shared contain exactly their authorized, disjoint sets.
- **SC-008**: At wide viewports, collapsing navigation increases content width; at 360px, closing navigation leaves the primary page content unobscured. At both sizes, reopening restores all available items and keyboard dismissal leaves focus in a usable location.
- **SC-009**: Visitors can sign in from Home with the menu closed; signed-in users can reach New Trip directly from the menu.
- **SC-010**: Representative detail and entry pages show their breadcrumb before other right-side page content on direct load and in a new tab; print output contains no global menu or footer.

## Assumptions

- Existing global destinations and access rules are unchanged except for separating the owned and shared trip lists.
- About and FAQ move into the left-side menu because they currently appear in the footer as well as the top navigation.
- Theme selection moves out of the footer so signed-in users do not lose that existing control.
- The menu's narrow-screen presentation may adapt to the available width; the request does not prescribe a particular collapsed-menu interaction.
- Shared is a discovery view over existing trip memberships, not a new sharing or permissions system.
- Full-height refers to the available viewport, not stretching to the entire length of a long page. No persistence of collapse state across browser sessions is required.
