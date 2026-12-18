# Feature Specification: Design Tokens and Theme Engine

**Feature Branch**: `035-design-tokens-theme-engine` (no branch created; selection uses `.specify/feature.json`)

**Created**: 2026-12-18

**Status**: Draft

**Input**: User description: "Reinvent the UI with a modern look and both light and dark modes. Define complete named color palettes as design tokens that replace hard-coded values and Bootstrap overrides so the whole theme can be switched and re-tuned from one place. The mode follows the system preference with a manual override that is remembered. Keep the teal brand and refine it. Use the system-UI font stack."

This is the foundation of a five-feature redesign (035 tokens and theme engine, 036 app shell, 037 core components, 038 trip surfaces, 039 accessibility quality gates). Later features depend on this one. It changes no screen layout; it changes where colors, type, spacing, radii, shadows, and motion come from, and how the theme mode is chosen and remembered.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The site follows my device's light or dark setting (Priority: P1)

A visitor or signed-in traveler who has never picked a theme opens Trip Planner. The site appears in the same light or dark appearance as their device, and changes live if the device setting changes while the site is open.

**Why this priority**: It is the headline expectation of a modern site and the new default. Every other theme behavior builds on it.

**Independent Test**: Emulate a light device, load a page, then switch the emulated device to dark without reloading; the page changes appearance both times and no manual choice is stored.

**Acceptance Scenarios**:

1. **Given** a first-time visitor on a dark-mode device, **When** any page loads, **Then** the page is dark from first paint with no light flash.
2. **Given** a visitor who has not chosen a mode and the site is open, **When** the device switches from light to dark, **Then** the site switches without a reload.
3. **Given** a visitor who has never chosen a mode, **When** they open the theme control, **Then** System is shown as the selected option.

---

### User Story 2 - I choose Light, Dark, or System and it is remembered (Priority: P1)

A traveler picks Light, Dark, or System from one control. The choice applies immediately, is remembered on this device, and, when signed in, follows them to their other devices.

**Why this priority**: A manual override is required for users whose preference differs from their device, and "remembered" is the stated requirement.

**Independent Test**: Sign in, choose Dark, reload, then sign in on a second browser profile; both show Dark. Choose System; both return to following the device.

**Acceptance Scenarios**:

1. **Given** a signed-in traveler on System, **When** they choose Dark, **Then** the site is dark immediately and the choice is saved to their account.
2. **Given** a traveler who chose Light on a dark-mode device, **When** they reload or navigate between pages, **Then** the site stays light with no flash of dark.
3. **Given** a signed-out visitor, **When** they choose a mode, **Then** it is remembered on this device without an account.
4. **Given** a traveler whose saved account choice was Light or Dark before this feature, **When** they next sign in, **Then** that choice is preserved.
5. **Given** the account preference cannot be saved, **When** the traveler chooses a mode, **Then** it still applies on this device and an accessible message says the account save failed.

---

### User Story 3 - The whole theme can be re-tuned from one place (Priority: P1)

A designer or maintainer changes a brand color, surface, or radius in a single file and every screen in both themes reflects it, with no hunting through stylesheets, Razor files, or scripts.

**Why this priority**: This is the stated purpose of the palettes and the prerequisite for the visual work in 036-038.

**Independent Test**: Change the primary token value in the token file only; every primary button, link, focus mark, and active state in both themes changes, and an automated scan finds no hard-coded color outside the token file.

**Acceptance Scenarios**:

1. **Given** the token file, **When** a maintainer edits the Day primary value, **Then** all primary-colored UI in light mode updates and dark mode is unaffected.
2. **Given** the full codebase, **When** it is scanned for raw color literals outside the token file, **Then** none are found.
3. **Given** the leftover starter stylesheet, **When** this feature ships, **Then** it no longer exists and no screen depends on its colors.

---

### User Story 4 - Colors are documented and verified accessible (Priority: P2)

A designer reads one document listing every named palette color, its role, its value, and its measured contrast against the surfaces it appears on, and trusts it matches what ships.

**Why this priority**: Palettes are tracked as design decisions, and accessible contrast is a non-negotiable target; documentation alone is insufficient without verification.

**Independent Test**: Run the contrast check; it passes. Lower the muted text value in the token file until it fails the 4.5:1 threshold; the check fails and names the pair.

**Acceptance Scenarios**:

1. **Given** the palette document and token file, **When** compared, **Then** every documented value matches the shipped token value.
2. **Given** every documented text pair, **When** measured, **Then** it is at least 4.5:1 and every documented UI/focus pair is at least 3:1, in both themes.

---

### Edge Cases

- A browser that reports no color-scheme preference behaves as light.
- A stored cookie or account value that is unrecognized falls back to System.
- A signed-in traveler whose account call fails at load keeps the device value and does not lose their cookie choice.
- Browsers with forced colors keep text, borders, and focus indicators visible.
- Enhanced Blazor navigation does not reset the theme.
- Printing is unaffected by the active theme (see 038).
- Two browser tabs: a mode change in one tab updates the other.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST offer three theme modes: Light, Dark, and System, with System as the default.
- **FR-002**: In System mode the site MUST follow the device color-scheme preference and update live when it changes.
- **FR-003**: A manual Light or Dark choice MUST apply immediately, persist across reloads and navigation on the device, and persist to the signed-in traveler's account.
- **FR-004**: Choosing System MUST remove any forced mode on the device and save System as the signed-in traveler's choice.
- **FR-005**: Existing saved Light and Dark account preferences MUST be preserved unchanged.
- **FR-006**: The first server-rendered response MUST carry the traveler's known mode so no wrong-theme flash occurs; for System, the correct appearance MUST be applied before first paint.
- **FR-007**: Two named palettes, Atlas Day and Atlas Night, MUST define the same set of role tokens (background, surfaces, text, borders, primary, secondary, accent, and success/warning/danger/info with soft variants, focus).
- **FR-008**: All colors, radii, spacing, shadows, type sizes, and motion durations in the web UI MUST come from tokens defined in one token file; no raw color literal may exist elsewhere.
- **FR-009**: Bootstrap theming MUST be driven only by mapping tokens onto Bootstrap's documented variables in one place.
- **FR-010**: The site MUST use the system-UI font stack with tabular numerals available for dates, times, and money.
- **FR-011**: Every documented text pair MUST be at least 4.5:1 and every documented UI-component or focus pair at least 3:1 in both palettes; an automated check MUST enforce this.
- **FR-012**: The palette document MUST list each color's role, name, both values, and measured ratios, and MUST match the token file.
- **FR-013**: The 16 item colors MUST be available as tokens with tinted-chip surfaces per theme (consumed in 038).
- **FR-014**: The leftover starter stylesheet and duplicate/dead rules in the application stylesheet MUST be removed.
- **FR-015**: The theme control MUST be keyboard operable, expose the current mode and the options to assistive technology, and announce save success or failure.
- **FR-016**: The browser UI chrome color (`theme-color`) MUST follow the applied theme.
- **FR-017**: Visible appearance of existing screens MAY shift to the refined palette but no feature, route, or data behavior may change.

### Key Entities

- **Theme Mode**: The traveler's choice: light, dark, or system. Stored per account and per device.
- **Palette**: A named set of role colors (Atlas Day, Atlas Night) with identical roles.
- **Design Token**: A named, theme-aware value for a color, size, radius, shadow, type size, or duration.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 raw color literals remain outside the token file across stylesheets, Razor files, and scripts (down from 166 hex and 44 rgba today).
- **SC-002**: 100% of documented palette pairs meet their threshold (4.5:1 text, 3:1 UI) in both themes, enforced in the test suite.
- **SC-003**: No visible wrong-theme flash on first load or between pages in either theme across 20 consecutive reload trials per mode.
- **SC-004**: Changing one primary token value updates every primary-colored element in that theme and no others.
- **SC-005**: A returning traveler's chosen mode is restored on a second device after sign-in in under 2 seconds.
- **SC-006**: Zero `!important` declarations are added; those removed are not re-introduced.

## Assumptions

- The teal brand is retained and refined: Day primary becomes `#0E6E80` (from `#1F7A8C`) and Night primary `#3FCFAE` (from `#4FE0B5`) to meet 4.5:1 with their button labels.
- Adding `system` to the account preference needs a forward-only database change and an additive API contract change; clients that only know light/dark remain valid.
- Existing cookie `tp-theme` is reused; it gains the value `system`.
- No web font download is added.
- Layout, navigation, and component restyling are out of scope here and delivered by 036-038.
