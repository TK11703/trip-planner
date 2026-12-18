# Feature Specification: Trip Surfaces Refresh

**Feature Branch**: `038-trip-surfaces-refresh`

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `035-design-tokens-theme-engine`, `037-core-components-refresh`

**Input**: User description: "Reinvent the UI of the travel planning site in light and dark modes. Cover the key flows: viewing trips, building and editing an itinerary, reviewing trip details, maps. Timeline items become tinted chips. The map gets a dark treatment using a CSS filter on the OSM tiles. Keep functionality intact."

This feature applies the new system to the product's signature surfaces: Home and first impression, the Trips list and trip cards, Trip details (summary, tabs, updates), the itinerary table and timeline, the trip and favorite maps, the item color picker's presence in the timeline, empty states, and the chat panel. Print output is unchanged in look (light) and only re-sourced to print tokens.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - I can read my itinerary timeline in any theme (Priority: P1)

A traveler opens a trip's timeline in light or dark mode. Each item is a tinted chip with a colored edge, an icon, and a title that is easy to read whatever color the traveler chose. Leg bands and the grid stay visible without overpowering items.

**Why this priority**: The timeline is the core planning surface; 7 of the 16 item colors currently fail white-text contrast, and gold, lime, and amber are nearly unreadable.

**Independent Test**: Create items in all 16 colors; open the timeline in both themes; every title is legible (at least 4.5:1) and every chip's color is identifiable by its edge and type icon.

**Acceptance Scenarios**:

1. **Given** an item with any of the 16 colors, **When** shown on the timeline, **Then** it renders as a tinted chip with a 4px edge in that color and normal-text color for the title.
2. **Given** dark mode, **When** the timeline is shown, **Then** chips use the Night tint and remain at 8.7:1 or better for text.
3. **Given** an item that extends outside its leg, **When** shown, **Then** it keeps its warning outline and adds a non-color cue (icon or label) as today's tooltip does.
4. **Given** keyboard focus or hover on a chip, **When** active, **Then** it shows the focus ring or a border-color change, not a filter brightness change.
5. **Given** a leg band, **When** shown behind items, **Then** it uses the primary-soft tint and a visible edge in both themes (existing "dark mode leg bands remain visible" behavior preserved).

---

### User Story 2 - Trips and trip details look modern and scan quickly (Priority: P1)

The Trips list, trip cards, trip summary, tabs, and the updates feed use the new surfaces so a traveler can tell what trip is next, when it is, and what changed.

**Why this priority**: This is the "viewing trips" flow and the most-visited signed-in area.

**Independent Test**: Open Trips and a trip in both themes: cards show name, dates, and counts with tabular numerals; tabs show a clear selected state; updates categories are distinguishable without relying on color alone.

**Acceptance Scenarios**:

1. **Given** the Trips list, **When** displayed, **Then** cards use the interactive-card treatment, clamp names and descriptions as today, and show dates with tabular numerals.
2. **Given** Trip details, **When** displayed, **Then** the summary card, action buttons, Overview/Details/Map tabs, and the Table/Timeline toggle follow the component system and keep their behavior.
3. **Given** the updates feed, **When** categories (note, share, change) are shown, **Then** each uses an icon plus the semantic soft background; light and dark both meet contrast.
4. **Given** an unread notification, **When** listed, **Then** the unread edge uses the primary token and an unread label is available to assistive technology.

---

### User Story 3 - The itinerary table works on a phone (Priority: P2)

On narrow screens the table presents each item as a labeled block so it can be read without sideways scrolling, while wide screens keep the table.

**Why this priority**: The table has a 58-64rem minimum width today; phone users must scroll horizontally to read cost or confirmation.

**Independent Test**: At 360px, open a trip with several legs and items: no horizontal scrolling is required to read title, location, times, confirmation, and cost; screen-reader row and cell semantics are preserved.

**Acceptance Scenarios**:

1. **Given** a viewport below 768px, **When** the itinerary table is shown, **Then** each row displays label/value pairs stacked, with the leg header above its items.
2. **Given** a viewport at or above 768px, **When** shown, **Then** the table layout and fixed column tracks are unchanged.
3. **Given** a screen reader, **When** navigating the stacked layout, **Then** row and cell roles and column header associations are still exposed.
4. **Given** edit and add actions in a leg header, **When** the stacked layout is shown, **Then** they remain visible and at least 44px.

---

### User Story 4 - Maps look right in dark mode (Priority: P2)

In dark mode the map tiles are darkened with a CSS filter so the map does not appear as a bright rectangle; popups and controls match the theme.

**Why this priority**: It is the most visible dark-mode defect in the audit; the owner approved a filter rather than a second tile provider.

**Independent Test**: Open the trip map and a favorite place map in dark mode; the base map is dark-toned, markers remain visible, popups use the overlay surface, and attribution stays readable.

**Acceptance Scenarios**:

1. **Given** dark mode, **When** a map renders, **Then** the tile layer is filtered and markers, popups, and controls are not filtered.
2. **Given** light mode, **When** a map renders, **Then** tiles are unfiltered.
3. **Given** the mode changes while a map is open, **When** it switches, **Then** the filter updates without reloading the map.
4. **Given** the attribution control, **When** shown in either theme, **Then** text is at least 4.5:1.

---

### User Story 5 - A confident first impression (Priority: P2)

Home, empty states, and the chat panel use the new surfaces; the hero keeps its photo with a token-defined scrim and readable text.

**Why this priority**: First impressions sell the redesign but do not block the planning flows.

**Independent Test**: Visit Home signed in and signed out in both themes: hero text meets 4.5:1 against its scrim, buttons use the shared hierarchy, tips and empty states use shared surfaces.

**Acceptance Scenarios**:

1. **Given** the hero, **When** displayed in either theme, **Then** its text meets 4.5:1 over the worst-case background region defined by the scrim tokens.
2. **Given** an empty trip or empty list, **When** shown, **Then** it uses the dashed-border empty-state surface from tokens with an icon and a clear primary action.
3. **Given** the chat launcher and panel, **When** opened, **Then** they use overlay tokens and the focus ring.

---

### Edge Cases

- Items with extremely long titles truncate with a tooltip as today.
- Overlapping items in a lane keep their lanes; chips never overlap text of neighbors.
- A custom stored color name unknown to the system falls back to `slate`.
- Prints use the light print tokens regardless of mode.
- The map with no located points shows the existing empty message in tokens.
- Reduced motion: no lift or filter transitions.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Timeline items MUST render as chips: tinted fill per theme, 4px edge in the item color, `--tp-text` title, type icon; selection, hover, and focus use border and focus ring, not brightness filters.
- **FR-002**: Item color selection (stored names, picker, defaults, API values) MUST be unchanged; the 16 names map to item tokens only.
- **FR-003**: Leg bands, grid lines, day/hour headers, sticky labels, and the outside-leg marker MUST use tokens and remain visible in both themes.
- **FR-004**: Trip cards, trip summary, tabs, Table/Timeline toggle, and the updates feed MUST use the 037 component styles and keep their behavior and test ids.
- **FR-005**: Update categories MUST be distinguished by icon and label as well as color.
- **FR-006**: Below 768px the itinerary table MUST present stacked, labeled rows without horizontal scrolling, preserving row/cell/columnheader semantics; at 768px and above it MUST keep the table layout.
- **FR-007**: In dark mode, map tile layers MUST be darkened through a token-defined CSS filter applied to the tile pane only; markers, popups, controls, and attribution MUST not be filtered.
- **FR-008**: Map popups, zoom controls, and attribution MUST use overlay surface and text tokens in both themes.
- **FR-009**: The hero MUST keep its photo and use token-defined scrim and on-image text colors; text MUST meet 4.5:1 against the worst-case region.
- **FR-010**: Empty states, tips, and the chat panel MUST use the shared surface and overlay tokens.
- **FR-011**: Printed trip output MUST remain light and ink-friendly, sourced from `--tp-print-*` tokens.
- **FR-012**: No feature, route, data, or API behavior may change.

### Key Entities

- **Item chip**: Presentation of a tracked item: type icon, title, edge color, tint, outside-leg marker.
- **Item color**: One of 16 stored names mapped to a swatch token and a per-theme chip tint.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 16 of 16 item colors meet 4.5:1 title contrast in both themes (up from 9 of 16 in light mode today).
- **SC-002**: Timeline items use no `filter: brightness` hover and no white-on-swatch text.
- **SC-003**: At 360px, 0 horizontal scroll to read any itinerary item field on Trip details.
- **SC-004**: Dark-mode map base tiles have a mean luminance below 40% in a screenshot test, and light-mode tiles are unchanged.
- **SC-005**: Hero text contrast of at least 4.5:1 in both themes by test.
- **SC-006**: Existing timeline and table E2E flows pass with only presentational assertions updated.

## Assumptions

- Chip tint percentages are 18% (Day) and 22% (Night) per the 035 palette contract.
- The OSM tile provider is unchanged; the dark filter is inversion-based and approximate by design, accepted by the owner.
- Layout and interaction logic for the timeline (slot width, lanes, click targets) is unchanged.
- Stacked itinerary rows keep the same DOM table with CSS display changes and explicit roles; no parallel mobile markup.
