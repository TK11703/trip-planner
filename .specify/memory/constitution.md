<!--
Sync Impact Report
Version change: 1.2.0 -> 1.3.0
Modified principles: IX (Trailhead identity replaces Coastline; Bricolage Grotesque and
Atkinson Hyperlegible replace the system-UI font stack)
Added sections: none
Removed sections: none
Templates requiring updates: none; plan-template Constitution Check is derived from this
file, so UI features MUST evaluate Principles VI-X.
Follow-up TODOs: none. The canonical palette contract is now
specs/046-trailhead-identity/contracts/color-palettes.md.

Previous: 1.1.0 -> 1.2.0 added Principle X, Coastline identity, no emoji as UI icons (specs 041-045).
Previous: 1.0.0 -> 1.1.0 added Principles VI-IX and Design System Constraints (specs 035-039).
-->

# Trip Planner Constitution

## Core Principles

### I. Trip Planning Domain

The product MUST help people plan trips by managing itineraries, dated trip legs,
and events, reservations, or activities that occur during the trip.

### II. .NET Application Stack

Backend and API code MUST use C# on the latest .NET 10. The web application MUST
use Blazor, and the solution MUST use Aspire for local orchestration and
container-ready composition.

### III. Minimal API Vertical Slices

The API MUST use Minimal APIs, not MVC. Features MUST be organized as vertical
slices with requests, DTOs, and handlers colocated by feature. Program.cs files
MUST keep middleware and endpoint setup concise through extension methods.

### IV. PostgreSQL with Dapper

PostgreSQL is the database. Data access MUST use Dapper instead of Entity
Framework. Database abstractions and SQL files MUST live in a dedicated database
project.

### V. Container App Readiness

Application components MUST remain deployable as containers suitable for Azure
Container Apps. Configuration MUST be environment-driven and avoid local-only
assumptions.

### VI. Design Tokens and Theming

Every color, radius, spacing step, shadow, type size, and motion duration used by
the web UI MUST come from a design token (CSS custom property) defined in
`src/TripPlanner.Web/wwwroot/css/tokens.css`. Raw hex, `rgb()`/`rgba()`, `hsl()`,
and named colors MUST NOT appear in any other stylesheet, Razor `style` attribute,
or script, except for user-chosen item swatches, which MUST be exposed as tokens
too. Light and dark themes MUST define the identical token set so the theme can be
switched and re-tuned from that one file. The user's mode is Light, Dark, or
System; System is the default and follows `prefers-color-scheme`. A manual choice
MUST persist (cookie for first paint, account preference when signed in) and MUST
not cause a flash of the wrong theme.

Brand image assets (logo, favicon, illustrations) are covered by the same rule. An
SVG rendered inline MUST take its colors from tokens (`currentColor` or `var(--tp-*)`).
A standalone SVG that cannot read page tokens (the favicon) MAY carry raw hex, but
every value MUST equal a token value in the palette contract, and an automated check
MUST fail when it does not. Raster images are exempt.

### VII. Accessibility

The UI MUST meet WCAG 2.2 Level AA in both themes: text contrast of at least
4.5:1 (3:1 for large text), non-text UI and focus indicators of at least 3:1, a
visible keyboard focus indicator on every interactive element, targets of at least
24px (44px for primary touch actions), meaning never conveyed by color alone, and
no layout dependence on hover. Motion MUST respect `prefers-reduced-motion`.
Forced-colors mode MUST remain usable. Palette changes MUST be accompanied by
computed contrast evidence, and an automated check MUST fail when a documented
token pair drops below its threshold.

### VIII. Bootstrap Usage

Bootstrap 5.3 remains the component and utility base. Prefer Bootstrap utilities
and components over custom CSS. Customize Bootstrap only by setting its documented
`--bs-*` variables from tokens in one bridge layer, never by overriding computed
properties, editing the vendored `lib/bootstrap` files, or using `!important`
(except to counter a vendor `!important`, with a one-line reason). No jQuery or
second UI framework. Scoped component CSS holds layout only, not color or theme
logic.

### IX. Visual Language

The interface is calm, border-first, and content-forward: one subtle elevation
level, a three-step radius scale, a 4/8-point spacing scale, and self-hosted type:
Bricolage Grotesque for display headings and Atkinson Hyperlegible for text, both
with a system-font fallback, and tabular numerals for dates, times, and money. The
Trip Planner identity is Trailhead: a pine-green brand with a lake-blue support
color on warm stone neutrals (Day) and deep forest (Night), with a marigold accent
that is decorative only and never signals state. Icons come from
the application icon set; emoji MUST NOT be used as interface icons. Both themes MUST
reach visual parity: no component may exist only in one theme. Printed output stays
light and ink-friendly regardless of mode.

### X. Task Flow and Feedback

A traveler MUST be able to complete the common edit of a trip, leg, or item without
leaving the page that shows it, on viewports wide enough for a side panel; the
full-page entry routes remain as deep links and the narrow-viewport experience.
Every save, discard, confirm, and delete MUST give visible, announced feedback.
Confirmations MUST use the shared application dialog, never a browser `alert`,
`confirm`, or `prompt`, and MUST name what will be lost. A removal the system can
reverse cheaply SHOULD offer undo instead of a prior confirmation. Controls whose
only label is an icon MUST have an accessible name and a visible label wherever
space allows.

## Technology Constraints

The system consists of a Blazor front end, a C# Minimal API middle tier, and a
PostgreSQL database backend. Shared contracts and database access patterns MUST
support the trip planning domain without introducing unused infrastructure.

## Design System Constraints

The design system lives in the Web project only. Palettes are documented in the
active feature's `contracts/color-palettes.md` and mirrored by `tokens.css`; the
two MUST agree. New UI dependencies (fonts, icon sets, CSS frameworks) require an
explicit plan justification (the Trailhead fonts are justified in
`specs/046-trailhead-identity/research.md`, D1-D9); test-only accessibility tooling
is allowed when it is recorded in the plan.

## Development Workflow

Plans and tasks MUST preserve the chosen stack and architecture. Each feature
MUST be deliverable as a small vertical slice that can be tested independently
before broader integration.

## Governance

This constitution guides specs, plans, and implementation decisions. Changes
require updating this file, documenting the version change, and reviewing
affected templates or guidance. Versioning follows semantic versioning: MAJOR for
incompatible principle changes, MINOR for new or expanded principles, and PATCH
for clarifications.

**Version**: 1.3.0 | **Ratified**: 2026-06-30 | **Last Amended**: 2026-12-19
