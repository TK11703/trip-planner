# Implementation Plan: Feedback and Confirmation Patterns

**Feature**: `042-feedback-confirmation-patterns` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `035`, `041`

**Working branch**: to be created from the 041 branch when implementation starts.

## Summary

Add a scoped `IFeedbackService` with a layout-level `FeedbackHost`, a native-`<dialog>` based `AppDialog` and `ConfirmDialog`, and apply them at the call sites listed in the contract: raise a notice after each mutation, replace the browser `confirm()` in `EntryNavigationGuard`, replace six hand-built delete dialogs and the favorite map modal shell, confirm inbox Discard, and show saving state on the sharing page. No API, route, or storage change.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS; one small JavaScript module (`appDialog.js`).

**Primary Dependencies**: Existing Blazor Interactive Server, Bootstrap 5.3.3, tokens from 035 and 041. No new packages.

**Storage**: None. **Testing**: bUnit for components, Playwright and axe (opt-in per 039) for keyboard and scans.

**Target Platform**: Evergreen browsers; 320px and up.

**Performance Goals**: Notice appears within one render of the action; no extra network calls.

**Constraints**: Constitution VI-X; tokens only; JavaScript is a module with dispose; native dialog, not Bootstrap modal JS; no `!important`.

**Scale/Scope**: 4 new components or services, 1 JS module, about 16 call sites, 6 dialog replacements, tests for each.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Stack, domain, API, DB, containers | PASS | PASS | Web project only |
| VI Design tokens | PASS | PASS | Components use tokens; no raw colors |
| VII Accessibility | PASS | PASS | Roles, focus trap, Escape, reduced motion, forced colors, axe checks |
| VIII Bootstrap usage | PASS | PASS | Bootstrap classes for layout and buttons; scoped CSS holds layout only |
| IX Visual language | PASS | PASS | One elevation level; icons from the set |
| X Task flow and feedback | FAIL today | PASS | This feature is the implementation |
| Project instructions | PASS | PASS | Module-based interop, disposed; behavior tested |

## Design decisions

1. **Scoped service plus layout host.** The layout is static; interactive hosts like `NavMenu` and `TripDataChat` already render with `@rendermode InteractiveServer`, and scoped services are shared by all interactive roots in a circuit, so `FeedbackHost` follows the same pattern (research D1; spike in T002).
2. **Native `<dialog>`.** `showModal()` supplies focus trap, Escape, and an inert background, which the hand-built `modal d-block` markup lacks (research D2).
3. **One confirm API for two uses.** The same `ConfirmDialog` serves delete confirmations and the leave guard through `Tone`, `ConfirmText`, and `CancelText`.
4. **Guard keeps the browser prompt for tab close.** `NavigationLock` internal navigation uses the dialog; `ConfirmExternalNavigation` stays for `beforeunload` because pages cannot style it.
5. **Notice before navigate.** Entry pages call `Feedback.Show` immediately before `NavigateTo(returnUrl)`; the host persists across the enhanced navigation (verified in T002, with a queued-on-arrival fallback described in research D1).
6. **Per-row sharing status.** `TripSharingForm` keeps its autosave but tracks a small state per row (`Saving`, `Saved`, `Failed`) and announces it through a polite live region.
7. **No undo yet.** `FeedbackAction` exists so 044 can offer Undo without changing the contract.

## Project Structure

### Documentation

```text
specs/042-feedback-confirmation-patterns/
├── spec.md
├── plan.md
├── research.md
├── quickstart.md
├── tasks.md
└── contracts/
    └── feedback-components.md
```

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Features/Feedback/{IFeedbackService,FeedbackService,FeedbackNotice}.cs   # new; registered scoped in Program.cs
  Components/Layout/FeedbackHost.razor(.css)                               # new; rendered in MainLayout
  Components/Shared/{AppDialog,ConfirmDialog}.razor(.css)                  # new
  wwwroot/js/appDialog.js                                                  # new module
  Components/Shared/EntryNavigationGuard.razor                             # dialog instead of confirm()
  Components/Pages/Trips/{NewTrip,EditTrip,TripLegEntry,TrackedItemEntry,TripDetails}.razor
  Components/TripItems/{TripLegForm,TrackedItemForm}.razor
  Components/EmailIngestion/DraftEditForm.razor
  Components/Pages/EmailIngestion/{InboxDrafts,EditDraft}.razor
  Components/Pages/{Favorites,Profile}.razor
  Components/Pages/FavoriteDestinations/FavoriteEntry.razor
  Components/Favorites/FavoritePlaceMapModal.razor                         # AppDialog shell
  Components/Trips/{TripSharingForm,TripNoteComposer}.razor
  Components/Layout/MainLayout.razor                                       # host
  Program.cs                                                               # service registration
tests/
  TripPlanner.Web.Tests/Feedback/                                          # new: service, host, dialog, guard
  TripPlanner.Web.Tests/{TripItems,EmailIngestion,FavoriteDestinations,Trips,TripSharing}/   # updated selectors
  TripPlanner.E2E.Tests/FeedbackFlowTests.cs                               # new: keyboard and notice flow
docs/design/design-system.md                                               # feedback and dialog rules
```

**Structure Decision**: Web project and its tests only.

## Risks

- A notice might not survive enhanced navigation. Mitigation: the T002 spike decides between the live host and a queue replayed on `LocationChanged` (research D1).
- Native `<dialog>` and Blazor rendering can disagree on open state. Mitigation: the module owns `showModal()`/`close()`; the component syncs through `IsOpen` and the `close` event.
- Existing tests target hand-built dialog markup. Mitigation: `TestId` preserves hooks; selectors updated in T021.
- Notices could cover content on small screens. Mitigation: placement rules in the contract and a 320px E2E check.
- Wording churn. Mitigation: copy lives in the contract and is reviewed with the spec.
