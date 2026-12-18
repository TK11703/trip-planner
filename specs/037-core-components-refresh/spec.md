# Feature Specification: Core Components Refresh

**Feature Branch**: `037-core-components-refresh`

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `035-design-tokens-theme-engine`; sequenced after `036-app-shell-refresh` (no hard dependency)

**Input**: User description: "Reinvent the UI of the travel planning site with a modern look in light and dark modes. Audit the customized Bootstrap components and controls; make them consistent, token-driven, and accessible without changing functionality."

This feature gives every shared control one consistent, modern treatment in both themes: buttons, form controls and validation, cards and surfaces, badges, alerts and state messages, modals, dropdowns, tabs, tables, list groups, accordions, pagination, and progress. It removes the per-page copies (`.profile-page .form-control`, `.entry-form-card .form-control`, `.tp-table-card`, hand-rolled item-color and option-list controls) in favor of one rule set driven by tokens and the Bootstrap bridge.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Forms are clear, consistent, and accessible (Priority: P1)

A traveler fills in trip, leg, item, profile, sharing, and favorite forms. Every field has a visible boundary, a clear focus state, readable placeholder text, and errors that are explained in words and not only by color.

**Why this priority**: Forms are where itineraries are built; the audit found weak control borders (about 1.4:1), template-era validation outlines (red `#e50000`, 3.33:1 in dark), and per-page form styling.

**Independent Test**: Open the new-trip, item, and profile forms in light and dark; every control has a 3:1 boundary, a focus ring, and a submit that shows field errors with icon, text, and `aria-describedby` wiring.

**Acceptance Scenarios**:

1. **Given** any text input, select, textarea, or date control, **When** it is rendered, **Then** its border meets 3:1 against its surface and its placeholder meets 4.5:1.
2. **Given** a field that fails validation, **When** the form is submitted, **Then** the field shows a danger boundary, an error icon, and an error message programmatically associated with the field.
3. **Given** a valid modified field, **When** it is edited, **Then** a success state is shown by boundary plus a check icon, never by color alone.
4. **Given** keyboard focus on a control, **When** focus is visible, **Then** the two-ring focus indicator appears without shifting layout.
5. **Given** a disabled control, **When** displayed, **Then** it is visibly disabled by more than color (reduced emphasis and not-allowed cursor).

---

### User Story 2 - Buttons and actions have one clear hierarchy (Priority: P1)

Primary, secondary, outline, danger, and icon-only actions look and behave the same everywhere, with comfortable hit areas.

**Why this priority**: Actions drive every flow; inconsistent sizes and hover treatments read as unfinished.

**Independent Test**: Visit Home, Trips, Trip details, and an entry form; each page has at most one primary action per region, icon-only buttons have accessible names, and hit areas are at least 44px for primary touch actions.

**Acceptance Scenarios**:

1. **Given** a primary button, **When** hovered, pressed, focused, or disabled, **Then** each state uses the primary, hover, and disabled tokens with a 4.5:1 label.
2. **Given** a destructive action, **When** idle, **Then** it is neutral and becomes danger-colored only on hover, focus, or confirmation (existing behavior preserved).
3. **Given** an icon-only button, **When** rendered, **Then** it has an accessible name, a tooltip, and at least a 44px target.

---

### User Story 3 - Cards, tables, and surfaces feel modern and light (Priority: P1)

Cards, list groups, accordions, and table cards use one border-first surface style with a single subtle shadow, consistent radius, and a readable header.

**Why this priority**: Surfaces make up most of the page; heavy shadows and nine different radii are the main source of the dated look.

**Independent Test**: Compare Trips, Favorites, Notifications, FAQ, and Profile: all surfaces share radius, border, header, and shadow; none has a custom hover lift beyond the allowed interactive-card treatment.

**Acceptance Scenarios**:

1. **Given** any card, **When** rendered, **Then** it uses the raised surface, the border token, the large radius, and the one elevation level.
2. **Given** an interactive card, **When** hovered or focused, **Then** it shows a border-color change and, unless reduced motion is requested, a 2px lift.
3. **Given** a table card, **When** rendered, **Then** the header uses the sunken surface, rows divide with the border token, hover uses the hover token, and numbers use tabular numerals.

---

### User Story 4 - Feedback and overlays are consistent (Priority: P2)

Alerts, state messages, badges, modals, dropdowns, tabs, pagination, and progress use the semantic tokens and read the same in both themes.

**Why this priority**: These components appear throughout but have been customized one-off; consistency completes the system.

**Independent Test**: Trigger each alert type, open a modal and a dropdown, view badges, tabs, and pagination: all use the soft backgrounds with text at 4.5:1 or better and the overlay surface.

**Acceptance Scenarios**:

1. **Given** an info, success, warning, or danger alert or state message, **When** rendered, **Then** it uses the semantic soft background, matching text token, an icon, and keeps its role and live-region behavior.
2. **Given** a modal, **When** opened, **Then** it uses the overlay surface, the overlay shadow, and the scrim; focus is trapped and restored (existing behavior).
3. **Given** the Owner and access badges, **When** rendered, **Then** they use tokenized badge styles instead of `text-bg-dark`, and remain legible in both themes.

---

### Edge Cases

- Autofill backgrounds in dark mode must not produce unreadable text.
- Date inputs show native pickers themed by `color-scheme`; the "From date" placeholder overlay on the trip filter keeps working.
- Validation messages for long text wrap without clipping.
- Components inside a modal use the overlay surface for their wells.
- Windows high contrast: all component boundaries remain visible.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: One shared rule set MUST style `.form-control`, `.form-select`, `.form-check-input`, `.input-group`, and floating labels from tokens; per-page overrides (`.profile-page`, `.entry-form-card`, `.trips-filter-*`) MUST be removed.
- **FR-002**: Form control boundaries MUST use the strong border token (3:1) and placeholders the subtle text token (4.5:1).
- **FR-003**: Validation state MUST be shown by boundary, icon, and message, with the message linked via `aria-describedby`; the template `.valid.modified` and `.invalid` outlines MUST be removed.
- **FR-004**: Buttons MUST follow one hierarchy (primary, secondary/outline, danger, link, icon-only) driven by bridge variables; icon-only buttons MUST have accessible names and 44px targets.
- **FR-005**: Cards, table cards, list groups, and accordions MUST share the surface, border, radius, and elevation tokens; ad hoc box shadows MUST be removed.
- **FR-006**: Alerts, state messages, and badges MUST use the semantic role and soft tokens; `text-bg-dark` and `text-bg-light` MUST be replaced with tokenized variants.
- **FR-007**: Modals and dropdowns MUST use the overlay surface, overlay shadow, and scrim, and keep existing focus management.
- **FR-008**: Tabs, pagination, and progress MUST show selected state with more than color (weight or indicator) and meet contrast.
- **FR-009**: Interactive card hover/lift MUST use motion tokens and be disabled under reduced motion.
- **FR-010**: Dates, times, and money in tables and summaries MUST use tabular numerals.
- **FR-011**: The color-picker and option-list controls (`ItemColorSelect`, timezone/place suggestions, jump menu) MUST use the shared dropdown and list tokens and be keyboard operable with a visible focus indicator.
- **FR-012**: All component behavior, markup semantics, `data-testid` attributes, and accessible names MUST be preserved.

### Key Entities

None; presentation only.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Distinct border radii in computed component styles drop from about nine to three (plus pill).
- **SC-002**: Box-shadow declarations outside the two elevation tokens drop to zero.
- **SC-003**: 100% of form controls meet 3:1 boundary contrast and 4.5:1 placeholder contrast in both themes (axe plus token tests, see 039).
- **SC-004**: Per-page form or card overrides removed: `.profile-page` and `.entry-form-card` control rules, `.tp-table-card` duplicates, and the template validation outlines: 0 remain.
- **SC-005**: Existing component tests continue to pass with only style-related assertions updated.

## Assumptions

- Bootstrap markup and classes stay; styling is through the bridge and shared rules, not new component libraries.
- Icon set (`ActionIcon`) is unchanged.
- Behavioral component logic (focus trapping, keyboard handling) is unchanged.
- Trip-specific surfaces (itinerary, timeline, cards of trips) are restyled in 038, which builds on these components.
