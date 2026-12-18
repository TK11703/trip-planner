# Implementation Plan: Inbox Review Efficiency

**Feature**: `044-inbox-review-efficiency` | **Date**: 2026-12-18 | **Spec**: [spec.md](spec.md) | **Depends on**: `041`, `042`

**Working branch**: to be created from the 042 branch when implementation starts (independent of 043).

## Summary

Restructure the Inbox page around readiness: a pure `DraftReadiness` classifier, a shared `DraftConfirmationService` extracted unchanged from `InboxDrafts.razor`, a `DraftReviewCard` component with a status sentence and labeled actions, and a bulk "Add n ready items" flow with a summary dialog. Apply the 042 notices and Danger dialog, and fix date format, emoji, and phone layout. No API, extraction, or placement rule changes.

## Technical Context

**Language/Version**: C# 14 / .NET 10; CSS.

**Primary Dependencies**: Existing Blazor, Bootstrap 5.3.3, `IEmailIngestionApiClient`, 041 icons, 042 notices and dialogs. No new packages.

**Storage**: None. **Testing**: xUnit (classifier, service), bUnit (page), Playwright (phone layout, axe).

**Target Platform**: Evergreen browsers; 320px and up.

**Performance Goals**: Page renders from one existing list call; bulk runs sequentially, one request at a time.

**Constraints**: Constitution VI-X; no endpoint added; per-draft confirm sequence unchanged; cancellation tied to disposal; tokens only.

**Scale/Scope**: 1 page rewritten, 1 card component, 1 classifier, 1 service, about 5 test classes.

## Constitution Check

| Principle | Pre | Post | Evidence |
|---|---|---|---|
| I-V Stack, domain, API, DB, containers | PASS | PASS | Web project only; same API calls |
| VI Design tokens | PASS | PASS | Tokens only |
| VII Accessibility | PASS | PASS | Labeled buttons, live progress, text with icons, 44px targets, axe in both themes |
| VIII Bootstrap usage | PASS | PASS | Bootstrap cards, buttons, and utilities |
| IX Visual language | PASS | PASS | Line icons; shared date format |
| X Task flow and feedback | FAIL today | PASS | Results announced; Discard confirmed; one-step bulk add |
| Project instructions | PASS | PASS | Ownership enforced server-side by the existing API; async with cancellation |

## Design decisions

1. **Derive groups on the client.** The needed fields are already on the draft, so no endpoint changes and the classifier is unit-testable (research below).
2. **Extract, do not rewrite, the confirm sequence.** Single and bulk share `DraftConfirmationService`, whose body is the existing code, so behavior is identical and tests can pin it.
3. **Sequential bulk.** One request at a time keeps server load predictable, makes progress honest, and isolates failures per draft; there is no transaction across drafts because each already stands alone.
4. **Exclude "no leg covers" from bulk.** Those items land in Unassigned and need a follow-up decision, so they stay a deliberate single add.
5. **No undo.** Items can be edited or deleted from the trip; the notice offers "View trip".
6. **Split the page.** `InboxDrafts.razor` keeps data loading; `DraftReviewCard` owns the card; this keeps each file small and testable.

## Project Structure

### Documentation

```text
specs/044-inbox-review-efficiency/
├── spec.md
├── plan.md
├── quickstart.md
├── tasks.md
└── contracts/
    └── inbox-review.md
```

### Source Code (implementation targets)

```text
src/TripPlanner.Web/
  Features/EmailIngestion/DraftReadiness.cs               # new classifier
  Features/EmailIngestion/DraftConfirmationService.cs     # extracted confirm sequence (scoped)
  Components/EmailIngestion/DraftReviewCard.razor(.css)   # new card
  Components/Pages/EmailIngestion/InboxDrafts.razor       # groups, bulk, notices
  Components/Pages/EmailIngestion/InboxHistory.razor      # link target only (no change expected)
  Program.cs                                              # register service
tests/
  TripPlanner.Web.Tests/EmailIngestion/{DraftReadinessTests,DraftConfirmationServiceTests,InboxDraftsTests,InboxBulkConfirmTests}.cs
  TripPlanner.E2E.Tests/InboxReviewFlowTests.cs
docs/design/design-system.md                              # card and bulk rules if patterns are reusable
```

**Structure Decision**: Web project and its tests only.

## Risks

- The classifier could disagree with the API's own refusal rules. Mitigation: it reuses the existing `CanConfirm` logic, and any API refusal still shows on the card; tests cover every placement status.
- Bulk partway failure leaves a mix. Mitigation: per-draft isolation, a precise summary, and failed cards keep their reasons.
- Long lists make the page tall. Mitigation: groups and counts; collapsing Needs details is deferred.
- Existing bUnit tests target the old card markup. Mitigation: `data-testid` and `data-placement` hooks are kept; selectors updated in T008.
- Disposal during bulk. Mitigation: a linked `CancellationTokenSource` checked before each request.
