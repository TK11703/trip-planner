# Specification Quality Checklist: Signed-in Dashboard ("Home") Rework

**Purpose**: Validate specification completeness and quality before proceeding to planning
**Created**: 2026-12-20
**Feature**: [spec.md](../spec.md)

## Content Quality

- [x] No implementation details (languages, frameworks, APIs). Note: this feature includes a required server slice and a visual treatment, so the spec names the contracted surface (parameterized SQL scoped by claims, the contracts project, ProblemDetails, tokens, ARIA roles, the 047 offset value, the repository test styles) because the brief made them decisions, as in specs 035, 036, 046, and 047. No file names, class names, routes, or SQL text are prescribed.
- [x] Focused on user value and business needs (the two questions "what is next?" and "what needs me?")
- [x] Written for non-technical stakeholders (stories and success criteria are in traveler terms; the isolation, time-zone, and accessibility stories carry the technical audience, as in 010, 006, and 039)
- [x] All mandatory sections completed

## Requirement Completeness

- [x] No [NEEDS CLARIFICATION] markers remain
- [x] Requirements are testable and unambiguous (the status line is a table, the zone and phase rules are numbered, the choice of the Now trip and the next-up items are fully ordered)
- [x] Success criteria are measurable
- [x] Success criteria are technology-agnostic (no implementation details); SC-004 and SC-005 name request and round-trip counts because the brief set the single-call and no-N+1 targets
- [x] All acceptance scenarios are defined
- [x] Edge cases are identified (shared, past-only, overlapping, legs without items, long names, DST day, missing or unresolved zone, stale page, revoked access)
- [x] Scope is clearly bounded (Out of Scope names 049, 050, the shell, notifications, sharing, inbox, migrations, and live refresh)
- [x] Dependencies and assumptions identified

## Feature Readiness

- [x] All functional requirements have clear acceptance criteria
- [x] User scenarios cover primary flows
- [x] Feature meets measurable outcomes defined in Success Criteria
- [x] No implementation details leak into specification

## Notes

- Verified against the code on `main`: the existing recent-trips query is owner-only, while the trips page and the access lookup match shares by user id or case-insensitive email; the dashboard follows the second rule (FR-004) and this is recorded as a deliberate widening.
- Verified: trips have no time-zone column. Legs carry start and end local times with zone ids, items carry local time, zone id, and a UTC instant, and the profile carries a time zone. The reference-zone rule (FR-006) is derived from these; this is the most reviewable decision in the spec.
- Verified: unassigned items are tracked items with no leg (the trip page already says "N items need a leg" and has an `unassigned-items` area); pending drafts are the Inbox's pending-review drafts for the user. Unread notifications are on the navigation badge already and are left out of the strip.
- Verified: the trip page counts travel legs and items together, so next-up lists travel legs and tracked items and excludes stay legs.
- Decisions made without clarification: planning tips removed for everyone; the visitor hero drops the photograph for the token-built contour surface; "All trips" is always visible outside the row; the trips area is omitted when there are no other trips; no relative day words in dates.
- Existing tests that pin the old Home must be updated and are listed by area in FR-048 (hero copy and structure, recent-trips list, planning tips, the API challenge test that renders the recent-trips component, the sidebar hero check, and the bridge hero check); the plan should enumerate them.
- Plan-stage items deliberately left open: the endpoint's name and path, how the query set is arranged to keep round trips constant, whether an additive index is warranted, how the collapsible region and the rail are built (no script for visibility), what happens to the old recent-trips component and the unused hero image, and the real-phone checklist.
- Doc edits to `design-system.md` and test changes are implementation work (FR-048 and FR-049); they were not made while specifying.
- Items are complete; the spec is ready for `/speckit.clarify` (optional) or `/speckit.plan`.
