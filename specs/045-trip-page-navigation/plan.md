# Implementation Plan: Trip Page and Navigation Simplification

**Feature**: `045-trip-page-navigation` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `041`, `042`; cooperates with `043`

**Working branch**: to be created from the 044 branch when implementation starts.

## Summary

Reorganize controls and navigation without changing data or rules: a labeled trip header (Edit trip, Add menu, More menu), removal of duplicate trip-level Add buttons, a visible scope switch on Trips with a redirect from `/shared`, a regrouped sidebar, and in-place assignment of unassigned items through the existing update-item call. All existing URLs keep working.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS.

**Primary Dependencies**: Existing Blazor, Bootstrap 5.3.3 dropdowns (JavaScript already loaded), `ITripApiClient`, 041 icons, 042 notices and dialog. No new packages.

**Storage**: None. **Testing**: bUnit, xUnit, Playwright (opt-in per 039).

**Target Platform**: Evergreen browsers; 320px and up.

**Performance Goals**: No extra requests on load; assignment is one update call plus the existing trip reload.

**Constraints**: Constitution VI-X; routes preserved; role checks unchanged (owner-only Share, Print, Delete); tokens only; no `!important`.

**Scale/Scope**: Edits to `TripDetails`, `TripItineraryTable`, `TripsIndex`, `Shared`, `NavMenu`, `EntryPageUrls`; one mapper; about 7 test classes updated or added.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Stack, domain, API, DB, containers | PASS | PASS | Web project only; existing endpoints |
| VI Design tokens | PASS | PASS | Tokens only |
| VII Accessibility | PASS | PASS | Labeled controls, dropdown semantics, keyboard support, axe in both themes |
| VIII Bootstrap usage | PASS | PASS | Bootstrap dropdowns, button groups, selects |
| IX Visual language | PASS | PASS | Line icons with labels |
| X Task flow and feedback | FAIL today | PASS | Labeled actions; in-place assignment with notice and inline refusal |
| Project instructions | PASS | PASS | Authorization stays server-side; owner-only actions unchanged |

## Design decisions

1. **Menus over icon rows.** Three labeled controls teach the page faster than four icons, and separating Delete inside More reduces accidental clicks.
2. **One trip-level Add entry.** Per-leg and per-slot adds stay where context is known; the header is the only trip-level entry, so there is one place to look.
3. **Scope is a switch, not a page.** `TripListScope` already exists, so the Shared page becomes a redirect and the nav loses an item.
4. **Group by intent.** Plan, Review, Help, Account describe tasks; Inbox moves out of Account because it is a review flow.
5. **Assign through the existing endpoint.** A pure mapper copies every field and changes only the leg; the server's validation remains the authority and its refusal is shown inline.
6. **Keep `tab=details`.** Renaming the label rather than the value protects every existing link and test.

## Project Structure

### Documentation

```text
specs/045-trip-page-navigation/
├── spec.md
├── plan.md
├── quickstart.md
├── tasks.md
└── contracts/
    └── trip-page-and-nav.md
```

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Components/Pages/Trips/TripDetails.razor            # header, tab label, remove duplicates, assignment wiring
  Components/Trips/TripItineraryTable.razor(.css)     # assign control on unassigned rows
  Components/Pages/Trips/TripsIndex.razor(.css)       # scope switch
  Components/Pages/Shared.razor                       # redirect only
  Components/Layout/NavMenu.razor(.css)               # groups, items, route families
  Features/EntryPages/EntryPageUrls.cs                # SharedList returns the Trips URL
  Features/Trips/TrackedItemUpdateMapper.cs           # new pure mapper
tests/
  TripPlanner.Web.Tests/Trips/{TripHeaderTests,TripDetailsLayoutTests,TripsScopeTests,UnassignedAssignmentTests,TrackedItemUpdateMapperTests}.cs   # new
  TripPlanner.Web.Tests/Navigation/SidebarInventoryTests.cs                                                      # updated
  TripPlanner.E2E.Tests/TripPageNavigationFlowTests.cs                                                           # new
docs/design/design-system.md                          # header and nav rules if reusable
```

**Structure Decision**: Web project and its tests only.

## Risks

- The mapper may miss a field. Mitigation: the unit test compares every property of the DTO and request; the task stops if a field cannot be mapped one-to-one.
- Existing tests pin the old nav inventory, the `trip-scope` select, and the header icon buttons. Mitigation: updated in the same tasks that change them (T006, T010, T011).
- Redirect component inside an interactive page flow can flash. Mitigation: a lightweight component that calls `NavigateTo(..., replace: true)` on first render with a no-content fallback.
- Dropdown clipping inside cards on small screens. Mitigation: `dropdown-menu-end` plus a 320px E2E check.
- Merging route families changes active-state logic. Mitigation: tests per route family before and after.
