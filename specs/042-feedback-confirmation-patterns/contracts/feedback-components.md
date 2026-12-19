# Contract: Feedback and Confirmation Components

**Feature**: `042-feedback-confirmation-patterns`

## 1. Feedback service

`TripPlanner.Web.Features.Feedback.IFeedbackService` (scoped per circuit):

```csharp
public enum FeedbackKind { Success, Info, Warning, Error }

public sealed record FeedbackAction(string Label, Func<Task> Invoke);

public sealed record FeedbackNotice(
    Guid Id, FeedbackKind Kind, string Message, FeedbackAction? Action, DateTimeOffset RaisedAt);

public interface IFeedbackService
{
    event Action? Changed;
    IReadOnlyList<FeedbackNotice> Notices { get; }
    Guid Show(FeedbackKind kind, string message, FeedbackAction? action = null);
    void Dismiss(Guid id);
}
```

Rules: messages are plain text (never markup); `Show` is safe to call from any component and from before a `NavigationManager.NavigateTo`; the service holds no persistent state; at most three notices render, oldest Success or Info removed first, Warning and Error never dropped.

## 2. Host component

`Components/Layout/FeedbackHost.razor` (`@rendermode InteractiveServer`, rendered once in `MainLayout`).

| Aspect | Contract |
|---|---|
| Region | One container, `aria-label="Notifications"`; success and info items `role="status"`, warning and error items `role="alert"` |
| Lifetime | Success and info: 5 s, paused while hovered or focus is within; warning and error: until dismissed |
| Content | Icon (by kind), message, optional action button, dismiss button named "Dismiss notice" |
| Placement | Bottom, inline-start on wide screens; full width above the safe area on narrow screens; never over the primary action area at 320px |
| Style | Tokens only: raised surface, `--tp-border-strong`, kind color on the icon and a 3px edge, shadow `--tp-shadow-overlay`, motion `--tp-duration-*` inside `prefers-reduced-motion: no-preference` |
| Forced colors | Border uses `CanvasText`; icon uses `LinkText`/`CanvasText`; text never relies on fill |

## 3. Shared dialog

`Components/Shared/AppDialog.razor` (shell) and `Components/Shared/ConfirmDialog.razor` (built on it). Uses a native `<dialog>` opened with `showModal()` through a small module, `wwwroot/js/appDialog.js`, loaded on demand and disposed with the component.

`AppDialog` parameters: `IsOpen`, `Title`, `ChildContent`, `FooterContent`, `Size` (`sm`, `md`, `lg`), `OnClosed`, `TestId`.

`ConfirmDialog` parameters:

| Parameter | Type | Meaning |
|---|---|---|
| `IsOpen` | `bool` | Shows or hides the dialog |
| `Title` | `string` | For example "Delete leg" |
| `Message` | `RenderFragment` | Names the object and the consequence |
| `ConfirmText` | `string` | Verb and object: "Delete leg" |
| `CancelText` | `string` | Default "Cancel"; "Keep editing" in the leave guard |
| `Tone` | `Danger` or `Neutral` | Danger styles the confirm button as destructive |
| `IsBusy` | `bool` | Disables both buttons and announces "Working" |
| `ErrorMessage` | `string?` | Shown in `role="alert"` inside the dialog |
| `OnConfirm`, `OnCancel` | `EventCallback` | Result callbacks |
| `TestId` | `string?` | Preserves existing `data-testid` hooks |

Behavior: focus trap and inert background from the native dialog; Escape raises `OnCancel`; backdrop click raises `OnCancel`, never `OnConfirm`; initial focus on Cancel for Danger and on Confirm for Neutral; focus returns to the invoking element; `aria-labelledby` and `aria-describedby` set; `role="alertdialog"` for Danger. Backdrop uses `--tp-scrim`; panel uses `--tp-surface-overlay`, `--tp-radius-lg`, `--tp-shadow-overlay`.

## 4. Call-site inventory and copy

| Site | File | Success notice | Confirmation (title / confirm label) |
|---|---|---|---|
| Create trip | `NewTrip.razor` | "Trip created" | n/a |
| Update trip | `EditTrip.razor` | "Trip saved" | n/a |
| Delete trip | `TripDetails.razor` | "Trip deleted" | "Delete trip" / "Delete trip" |
| Create or update leg | `TripLegEntry.razor` | "Leg saved" | n/a |
| Delete leg | `TripLegForm.razor` | "Leg deleted" | "Delete leg" / "Delete leg" (states item count) |
| Create or update item | `TrackedItemEntry.razor` | "Item saved" | n/a |
| Delete item | `TrackedItemForm.razor` | "Item deleted" | "Delete item" / "Delete item" |
| Confirm draft | `InboxDrafts.razor`, `EditDraft.razor` | "Added to {trip name}" with action "View trip" | n/a |
| Discard or delete draft | `InboxDrafts.razor`, `DraftEditForm.razor` | "Draft discarded" | "Discard draft" / "Discard draft" |
| Save favorite | `FavoriteEntry.razor` | "Favorite saved" | n/a |
| Delete favorite | `FavoriteEntry.razor` | "Favorite deleted" | "Delete favorite" / "Delete favorite" |
| Bulk delete favorites | `Favorites.razor` | "{n} favorites deleted" | "Delete favorites" / "Delete {n} favorites" |
| Sharing change | `TripSharingForm.razor` | Per-row status (US4) plus notice on failure | Remove member: "Remove access" / "Remove access" |
| Trip note | `TripNoteComposer.razor` | Existing inline status kept; error notice on failure | n/a |
| Profile and appearance | `Profile.razor` | "Settings saved" | n/a |
| Leave a dirty form | `EntryNavigationGuard.razor` | n/a | "Leave without saving?" / "Discard changes", cancel "Keep editing" |

## 5. Accessibility checklist

- Notices and dialog meet 4.5:1 text and 3:1 UI in both themes using the 041 tokens.
- Every control has a visible focus indicator and a target of at least 44px for dismiss and confirm on touch.
- A dialog opened from a control returns focus to that control; a dialog opened by navigation interception returns focus to the previously focused element.
- Screen reader order: title, message, error, then buttons.
- No timed content is the only way to learn a result: errors persist, and success is also visible on the updated page.

## 6. Test hooks preserved

`draft-delete-confirm`, `leg-delete-confirm`, `item-delete-confirm`, `favorite-place-map`, and the delete-trip dialog's existing hooks remain as `TestId` values so existing bUnit and E2E tests keep working with minimal edits.
