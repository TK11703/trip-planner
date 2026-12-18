# Implementation Plan: In-Place Editing of Legs and Items

**Feature**: `043-in-place-editing` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `041`, `042`

**Working branch**: to be created from the 042 branch when implementation starts.

## Summary

Host the existing `TripLegForm` and `TrackedItemForm` in a right-anchored panel on `TripDetails`, opened by a delegated click handler on controls that keep their full-page `href`. Panel state lives in a single `edit` query parameter. After save or delete, refresh trip data and the timeline, show a 042 notice, close the panel, and restore focus. Narrow viewports, modified clicks, and deep links keep the full-page entry routes. No API, validation, or stored-data change.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS; one JavaScript module (`tripEditor.js`).

**Primary Dependencies**: Existing Blazor Interactive Server, Bootstrap 5.3.3, 042 components. No new packages.

**Storage**: None. **Testing**: bUnit and Playwright (existing), opt-in E2E per 039.

**Target Platform**: Panel at 992px and wider; existing pages below.

**Performance Goals**: Panel opens without a network call for an existing record (data already on the page); item color preferences loaded once per visit.

**Constraints**: Constitution VI-X; reuse forms unchanged; tokens only; module-based interop with dispose; `NormalizeReturnUrl` remains the only return-URL gate; no `!important`.

**Scale/Scope**: 1 panel component, 1 JS module, 1 `AppDialog` presentation, edits to `TripDetails`, `TripTimeline`, `TripItineraryTable`, and `EntryPageUrls`; about 5 test classes.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Stack, domain, API, DB, containers | PASS | PASS | Web project only; same API calls |
| VI Design tokens | PASS | PASS | Panel uses tokens |
| VII Accessibility | PASS | PASS | Dialog semantics, focus trap, Escape, reduced motion, axe with panel open |
| VIII Bootstrap usage | PASS | PASS | Bootstrap forms and buttons inside; layout-only scoped CSS |
| IX Visual language | PASS | PASS | One elevation level for the sheet |
| X Task flow and feedback | FAIL today | PASS | Edits complete without leaving the page; notices and dialogs from 042 |
| Project instructions | PASS | PASS | Authorization unchanged; server-side checks remain in the API |

## Design decisions

1. **Panel, not inline row editing.** Forms have many fields, validation, favorites and place pickers; a side sheet fits them without redesigning the form or the table (research D1).
2. **Links stay links.** Controls keep their `href`; a delegated handler upgrades plain clicks on wide screens. This preserves open-in-new-tab, no-JavaScript fallback, and every existing route (research D2).
3. **URL is the state.** One `edit` parameter gives Back-to-close and shareable links without extra storage (research D3).
4. **Reuse forms.** Both forms already accept `OnSaved`, `OnCancel`, and a cascading guard, so no form behavior changes.
5. **Refresh after save.** `TripDetails.ReloadAsync` plus a new `TripTimeline.ReloadAsync` keep both views consistent; the timeline keeps its date and scroll.
6. **Dirty close uses the 042 dialog.** Escape, Close, and opening another record all ask the same question.
7. **Narrow screens keep full pages.** Mobile entry pages (031) are designed for phones, so they stay the phone experience.

## Project Structure

### Documentation

```text
specs/043-in-place-editing/
├── spec.md
├── plan.md
├── research.md
├── quickstart.md
├── tasks.md
└── contracts/
    └── editor-panel.md
```

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Components/Trips/TripEditorPanel.razor(.css)        # new
  Components/Shared/AppDialog.razor(.css)             # Presentation parameter (Dialog, Panel)
  Components/Pages/Trips/TripDetails.razor            # parse edit, host panel, refresh, focus restore
  Components/Timeline/TripTimeline.razor              # ReloadAsync, data-tp-edit attributes
  Components/Trips/TripItineraryTable.razor           # data-tp-edit attributes
  Features/EntryPages/EntryPageUrls.cs                # TripPanel helper and edit parser
  wwwroot/js/tripEditor.js                            # delegated click handler module
  wwwroot/js/tripFocus.js                             # focus restore helper (reuse)
tests/
  TripPlanner.Web.Tests/Trips/{EditorPanelUrlTests,TripEditorPanelTests}.cs   # new
  TripPlanner.Web.Tests/Timeline/                     # reload and attribute tests
  TripPlanner.E2E.Tests/InPlaceEditFlowTests.cs       # new
docs/design/design-system.md                          # panel rules
```

**Structure Decision**: Web project and its tests only.

## Risks

- Forms assume a full page (breadcrumbs, `EntryPageShell`) for layout. Mitigation: the forms render inside their own card markup; T003 verifies each in a panel at 36rem and fixes layout in scoped CSS only.
- The favorites picker and place suggestions use dropdowns that may clip inside a scrolling panel. Mitigation: render dropdowns inside the panel's stacking context and test at the panel width (T014).
- URL and state drift if the page reloads data mid-edit. Mitigation: the panel receives a snapshot of the record when it opens and only the saved result refreshes the page.
- Hidden coupling to entry-page return URLs. Mitigation: panel saves never navigate; the full-page routes are untouched and covered by their existing tests (SC-005).
- Duplicate listeners. Mitigation: the module registers one delegated handler and removes it on dispose.
