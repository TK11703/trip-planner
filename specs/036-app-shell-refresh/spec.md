# Feature Specification: App Shell Refresh

**Feature Branch**: `036-app-shell-refresh`

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `035-design-tokens-theme-engine` (tokens, bridge, theme control behavior)

**Input**: User description: "Reinvent the UI with a modern look in light and dark modes. Sidebar matched to the surface tokens. Remove the disabled topbar search box until global search exists. Keep the teal brand. Keep existing functionality intact."

This feature restyles and tidies the application chrome (sidebar, topbar, page header strip, page background, skip navigation). It supersedes the presentation decisions of `032-left-sidebar-navigation` that conflict with the new visual language (navy sidebar, purple accent, dotted profile panel, fixed white-on-teal shell buttons, disabled search placeholder, 14px uppercase page title). The navigation inventory, collapse and drawer behavior, route-family active state, and page-owned breadcrumbs from 032 are preserved.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A calm shell that matches my theme (Priority: P1)

A traveler uses the sidebar and topbar in light or dark mode. The chrome looks like part of the same product as the pages beside it: neutral surfaces, teal used for the active destination and primary actions, and no separate color family.

**Why this priority**: The shell is on every page; its look defines the product's modern feel and today it is the most visually inconsistent part (a navy and purple panel identical in both themes).

**Independent Test**: Load any signed-in page in light and dark; the sidebar, topbar, and page area share one palette, the active destination is clearly identified, and no color outside the palette appears.

**Acceptance Scenarios**:

1. **Given** light mode, **When** a page loads, **Then** the sidebar uses the sunken surface, the topbar and page header use the raised surface, and the active destination shows a soft teal fill with a teal edge.
2. **Given** dark mode, **When** a page loads, **Then** the same structure appears with the Night palette and all text remains readable.
3. **Given** the sidebar is collapsed to the icon rail, **When** a destination is active, **Then** its active state remains visible without its label.
4. **Given** unread notifications, **When** the badge shows, **Then** it is legible against its fill in both themes and announces its count to assistive technology.

---

### User Story 2 - Keyboard and screen-reader users reach content fast (Priority: P1)

A keyboard user can skip repeated navigation, always sees where focus is, and understands the page regions.

**Why this priority**: The audit found no skip link and an under-contrast focus ring in the chrome; accessibility is a non-negotiable target.

**Independent Test**: Tab from a fresh page load: the first stop is a visible "Skip to main content" link that moves focus into the content region; every shell control shows a focus indicator of at least 3:1.

**Acceptance Scenarios**:

1. **Given** a page load, **When** the user moves through the tab order, **Then** a skip link is the first focusable element, appears on focus, and activating it moves focus to the main content heading. (Blazor already focuses the heading after load, so keyboard users reach the skip link by moving backwards from it.)
2. **Given** any focusable shell control, **When** it receives keyboard focus, **Then** the two-ring focus indicator is visible in both themes.
3. **Given** a screen reader, **When** it lists landmarks, **Then** it finds one banner, one navigation for primary links, one navigation for quick actions, and one main region, each named.
4. **Given** the mobile drawer is open, **When** the user presses Escape, **Then** it closes and focus returns to the control that opened it (existing behavior preserved).

---

### User Story 3 - The topbar offers only working controls (Priority: P2)

The topbar shows the sidebar toggle, quick actions (New Trip, Inbox, Notifications), the theme control, and sign-out or sign-in. The permanently disabled search box is gone until global search exists.

**Why this priority**: A dead control in primary chrome erodes trust; removal is a small, safe change.

**Independent Test**: Inspect the topbar for signed-in and signed-out users; no disabled or placeholder control is present and the space is used by the page title area.

**Acceptance Scenarios**:

1. **Given** a signed-in user, **When** the topbar renders, **Then** it contains no search field.
2. **Given** the theme control from 035, **When** the topbar renders, **Then** it appears once in the quick actions area.
3. **Given** a signed-out visitor, **When** the topbar renders, **Then** only the sidebar toggle, theme control, and Sign in appear.

---

### User Story 4 - The shell works on phones and narrow windows (Priority: P2)

At 320-991px the shell uses the overlay drawer, touch targets are comfortable, and no part of the chrome causes horizontal scrolling.

**Why this priority**: Mobile entry pages (031) and the drawer (032) exist; the restyle must not regress them.

**Independent Test**: At 320px and 360px widths, load Home, Trips, and a trip: no horizontal scrolling caused by chrome; primary shell controls are at least 44px.

**Acceptance Scenarios**:

1. **Given** a 360px viewport, **When** the page loads, **Then** the topbar fits without wrapping or overflow.
2. **Given** the drawer, **When** it opens, **Then** the backdrop uses the scrim token and the rest of the page is inert.

---

### Edge Cases

- Collapsed rail with a long display name: the name is hidden, the avatar remains with an accessible name.
- Very large text (200% zoom): the topbar actions wrap or collapse into the icon set without clipping.
- Forced-colors mode: the active destination and focus indicators remain visible without relying on background fills.
- Print: all chrome stays hidden (existing behavior).
- Dedicated layouts (Print, Error, NotFound, auth fallback) keep their behavior.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The sidebar MUST use only theme tokens: sunken surface background, text and muted text tokens, and primary-soft plus a 3px primary edge for the active destination; no color outside the palette may be used.
- **FR-002**: The topbar and page header strip MUST use the raised surface with a single divider and no heavy shadow.
- **FR-003**: The identity block MUST be a plain raised panel (avatar, name, settings link) without a decorative dotted background.
- **FR-004**: The brand mark MUST render the globe in the on-primary color on the primary disc in both themes.
- **FR-005**: Primary shell actions (New Trip, Sign in, sidebar toggle) MUST use the primary and on-primary tokens, which supersedes the fixed white foreground.
- **FR-006**: The notification badge MUST use the danger and on-danger tokens and keep its accessible count.
- **FR-007**: The disabled search field MUST be removed from the topbar.
- **FR-008**: A skip link MUST be the first focusable element and MUST move focus to the main region's heading.
- **FR-009**: The page MUST expose landmarks: banner, primary navigation, quick-actions navigation, and main, each with an accessible name.
- **FR-010**: Every shell control MUST show the focus indicator defined in 035 and have at least a 44px target.
- **FR-011**: The page background MUST be the flat page token; the decorative radial gradient MUST be removed.
- **FR-012**: The page title strip MUST present the page title at a readable size in sentence case, with breadcrumbs on the right as today; the strip height may grow to fit.
- **FR-013**: Existing destinations, authentication-dependent visibility, active-route families, collapse and drawer behavior, breadcrumb ordering, and keyboard behavior MUST be unchanged.
- **FR-014**: Motion in the shell (collapse, drawer, hover) MUST use the motion tokens and honor reduced motion.
- **FR-015**: The shell MUST not introduce horizontal scrolling at 320px.

### Key Entities

- **Shell regions**: sidebar, topbar, page header strip, main content. No new persisted data.
- **Navigation destinations**: unchanged inventory from 032.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 raw color literals in shell stylesheets (already enforced by 035) and 0 colors outside the palette in computed styles of shell elements.
- **SC-002**: All shell text meets 4.5:1 and shell UI/focus meets 3:1 in both themes (verified by 039 axe checks).
- **SC-003**: A keyboard user reaches the main content in one Tab plus one Enter on every page.
- **SC-004**: No horizontal overflow from chrome at 320, 360, 768, and 1280px in both themes.
- **SC-005**: No disabled or placeholder control remains in the topbar.

## Assumptions

- Global search is a future feature; the removed box will be re-added by that feature.
- The sidebar keeps its existing widths (16rem expanded, 4.5rem compact) and 992px breakpoint.
- Route and API behavior is unchanged; this is a presentation and accessibility feature.
- Existing E2E tests pinned to old colors, the 40px strip height, or the search placeholder will be updated as part of this feature.
