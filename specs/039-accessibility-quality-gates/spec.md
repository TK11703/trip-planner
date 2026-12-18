# Feature Specification: Accessibility and Quality Gates

**Feature Branch**: `039-accessibility-quality-gates`

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `035` through `038` (this closes the redesign)

**Input**: User description: "The redesign must hold up over time: WCAG 2.2 AA in both themes, token-based theming enforced, reduced motion and forced colors respected, and design decisions documented so the palettes can be re-tuned later without regressions."

This feature turns the redesign's principles into automated, repeatable checks that run on every pull request, removes the migration scaffolding left by 035-038, and documents the design system for future contributors. It adds no visible redesign work of its own.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Accessibility violations fail the build (Priority: P1)

A contributor changes a style or component. If the change introduces an automated accessibility violation (contrast, missing name, bad ARIA, focus) in either theme on a key screen, the pull request check fails and names the rule and element.

**Why this priority**: Constitution Principle VII requires an automated check; without it the redesign erodes.

**Independent Test**: Reduce a muted text token below 4.5:1 or remove an icon button's accessible name; the check fails and names the violation. Revert; it passes.

**Acceptance Scenarios**:

1. **Given** the key screens (Home, Trips, Trip details in Overview/Details/Map, New Trip, Item entry, Profile, Notifications, Favorites, FAQ, About), **When** scanned in light and dark at 1280px and 360px, **Then** no serious or critical violations are reported.
2. **Given** a documented exception, **When** a rule is excluded, **Then** the exclusion lists the rule, selector, and reason in one reviewed file.
3. **Given** a failing scan, **When** it reports, **Then** the output names the page, theme, viewport, rule, and element.

---

### User Story 2 - Motion, forced colors, zoom, and keyboard hold up (Priority: P1)

Users who prefer reduced motion, use Windows high contrast, zoom to 200%, or navigate only by keyboard can use every key flow.

**Why this priority**: These are WCAG 2.2 AA requirements the redesign must preserve and that axe alone cannot prove.

**Independent Test**: Emulate each condition and run the key-flow scripts; all complete and checks pass.

**Acceptance Scenarios**:

1. **Given** reduced motion, **When** any page loads and interactive cards, the drawer, and the timeline are used, **Then** no transform or transition longer than 1ms runs.
2. **Given** forced colors, **When** key pages render, **Then** text, control boundaries, focus rings, the active navigation item, and the timeline chip edges remain visible.
3. **Given** 320px width or 400% zoom equivalent, **When** key pages load, **Then** content reflows without two-dimensional scrolling (except the timeline grid, which is exempt as data tables with sticky headers are).
4. **Given** keyboard only, **When** creating a trip, adding an item, and changing the theme, **Then** every step is reachable with a visible focus indicator and no keyboard trap.
5. **Given** primary touch controls, **When** measured, **Then** each is at least 44px, and every other pointer target is at least 24px.

---

### User Story 3 - Theming rules stay enforced (Priority: P2)

Design-system rules from the constitution are checked automatically: no raw colors, no stray `!important`, no off-scale radii or shadows, no leftover legacy aliases.

**Why this priority**: These checks prevent regression after the migration is done and make the one-place re-tuning promise durable.

**Independent Test**: Add a raw hex color, a 7px border radius, or an `!important` to a stylesheet; the relevant check fails with file and line.

**Acceptance Scenarios**:

1. **Given** the repository, **When** the literal scan runs (from 035), **Then** it also covers new stylesheets and scripts added by 036-038.
2. **Given** `!important` in non-vendor CSS, **When** counted, **Then** each occurrence has a one-line vendor-override comment or the check fails.
3. **Given** computed styles on the key screens, **When** audited, **Then** border radii are limited to the radius scale and box shadows to the two elevation tokens.
4. **Given** the legacy aliases from 035 (`--tp-brand` and similar), **When** no usage remains, **Then** the aliases are deleted and the check prevents their return.

---

### User Story 4 - The design system is documented and runs in CI (Priority: P2)

A new contributor finds one design-system guide (tokens, palettes, theming, component rules, how to re-tune, how to verify), and the checks run automatically on pull requests.

**Why this priority**: Documentation and CI make the system maintainable; they complete the redesign but do not alter the product.

**Independent Test**: Open a pull request that changes `tokens.css`; the workflow runs the token, contrast, and scan tests and reports the result; the guide explains each.

**Acceptance Scenarios**:

1. **Given** a pull request, **When** it touches CSS, Razor, or token files, **Then** a workflow runs the Web theme tests and reports pass/fail.
2. **Given** the browser accessibility scan needs a running app, **When** the app is not available, **Then** the workflow reports it as skipped with a clear reason rather than silently passing, and a documented path runs it against a local Aspire app.
3. **Given** the guide, **When** a contributor wants to change the primary color, **Then** it lists the exact steps and checks.

---

### Edge Cases

- A dynamic third-party widget (Leaflet) produces violations outside our control; exclusions are scoped to Leaflet-owned selectors with a reason.
- Pages requiring authentication use the existing E2E authentication helpers.
- Flaky scans: a scan failing in CI is retried once; a second failure blocks.
- Tests must not weaken or skip existing accessibility assertions.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: An automated accessibility scan MUST run on the key screens in light and dark at 1280px and 360px and fail on serious or critical violations.
- **FR-002**: Exclusions MUST live in one reviewed file with rule, selector scope, and reason.
- **FR-003**: Automated checks MUST cover reduced motion, forced colors, 320px reflow, keyboard-only key flows, and target sizes.
- **FR-004**: The literal, `!important`, radius, and shadow audits MUST fail the build on violations.
- **FR-005**: Legacy token aliases from 035 MUST be removed and their return prevented.
- **FR-006**: A pull-request workflow MUST run the Web theme tests (token literals, palette contrast, palette-document sync, bridge) and report results.
- **FR-007**: Browser-based checks MUST report skipped (not passed) when no app under test is configured, and MUST be runnable locally with documented commands.
- **FR-008**: A design-system guide MUST document tokens, both palettes, mode selection and persistence, Bootstrap usage rules, component rules, and the re-tuning procedure; it MUST reference the palette contract as the source of truth.
- **FR-009**: No product behavior, route, or data changes.

### Key Entities

None.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 serious or critical automated violations across the key screens, 2 themes, and 2 viewports.
- **SC-002**: A deliberate regression of each kind (contrast, missing name, raw color, stray `!important`, off-scale radius) is caught by a failing check in at least one automated test.
- **SC-003**: 0 legacy aliases remain; 0 unexplained `!important` remain.
- **SC-004**: Pull requests touching styles show a theme-test result in under 10 minutes for the non-browser checks.
- **SC-005**: A new contributor can change the primary color and verify it using the guide alone.

## Assumptions

- Browser checks need a running app; GitHub-hosted runners do not start it today (only `deploy.yml` exists), so the always-on gate is the non-browser Web test suite, and the browser suite runs locally or in an opt-in workflow.
- The Playwright accessibility scan requires a test-only package, `Deque.AxeCore.Playwright`, added through `Directory.Packages.props`; this is the only new dependency and is recorded in the plan. (Review this dependency when approving the plan.)
- Visual-regression screenshots are out of scope; before/after screenshots remain PR attachments.
- The timeline grid and map tiles are exempt from two-dimensional-scroll and tile-content contrast rules respectively.
