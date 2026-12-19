# Research: Feedback and Confirmation Patterns

**Feature**: `042-feedback-confirmation-patterns` | Source: audit of `src/TripPlanner.Web` on 2026-12-18.

## Baseline (before)

| Measure | Value |
|---|---|
| Post-save feedback on entry pages | None; `SavedAsync` clears dirty state and navigates to `returnUrl` (`TripLegEntry`, `TrackedItemEntry`, `EditTrip`) |
| Leave guard | `EntryNavigationGuard.CanNavigateAwayAsync` calls the browser `confirm` through JS interop |
| Hand-built `modal d-block` dialogs | 7 files: `DraftEditForm`, `FavoriteEntry`, `Favorites`, `TripDetails`, `TrackedItemForm`, `TripLegForm` (confirmations) and `FavoritePlaceMapModal` (map content) |
| Inbox Discard | Calls `DiscardAsync` directly with no confirmation |
| Inbox Confirm result | The list reloads and the draft disappears with no message |
| Sharing autosave | Header and Return button say changes save automatically; no per-change state |
| Layout interactivity | `MainLayout` is static; `NavMenu` and `TripDataChat` declare their own `InteractiveServer` render mode |

## Decisions

### D1 - Scoped service with an interactive layout host

- **Decision**: `IFeedbackService` scoped per circuit; `FeedbackHost` is a layout-level interactive component like `NavMenu`.
- **Why**: Scoped services are shared by interactive roots within one circuit, so a page can raise a notice that the host renders. The host persists across enhanced navigation like the sidebar does.
- **Verification**: T002 builds a throwaway spike that raises a notice and calls `NavigateTo` from an entry page and checks the host shows it on the destination.
- **Fallback**: If the host is re-created during navigation, the service keeps unseen notices and the host replays them on `LocationChanged`; a flash-cookie approach is rejected because it adds server round trips.

### D2 - Native `<dialog>` for all dialogs

- **Decision**: `AppDialog` wraps `<dialog>` and a tiny module calls `showModal()` and `close()`.
- **Why**: Native dialogs give focus trap, Escape handling, top-layer stacking, and an inert page for free, which the current markup does not guarantee. Bootstrap's modal JavaScript is not loaded for these dialogs today.
- **Alternatives**: Bootstrap Modal via its JS (second interop surface and manual state sync); keep hand-built markup and add a focus-trap script (more code, more bugs).

### D3 - The leave guard shows the dialog for in-app navigation only

- **Decision**: `NavigationLock.OnBeforeInternalNavigation` awaits a `ConfirmDialog` result; `ConfirmExternalNavigation` continues to use the browser prompt.
- **Why**: Browsers do not let a page style the `beforeunload` prompt.

### D4 - Notice lifetime and caps

- **Decision**: 5 s for success and info with pause on hover or focus; errors and warnings persist; cap of three.
- **Why**: Meets WCAG 2.2.1 (timing adjustable through dismiss and pause) and avoids stacking noise.

### D5 - Undo is deferred

- **Decision**: No undo in 042; the `FeedbackAction` slot is added now.
- **Why**: Undoing a delete or confirm needs soft-delete or recreate semantics in the API, which is outside this feature. 044 uses the action slot for "View trip".

### D6 - Inbox Discard asks first

- **Decision**: Use the shared Danger dialog.
- **Why**: Discard is irreversible and was the only destructive action with no prompt.

## Open items

- **Spike result (D1)**: verified live. A notice raised immediately before `NavigateTo` is shown by the layout host on the destination page ("Trip deleted" on `/trips`), is a polite status, and clears after five seconds. The queued-on-arrival fallback is not needed.
- **Escape (D2)**: the embedded browser did not raise the native `cancel` event for Escape, so `appDialog.js` also handles `keydown` Escape and prevents the default, so one request reaches the component either way.
- **Leave guard reach (D3)**: pages are per-page interactive islands under a static router, so link clicks and Back/Forward are enhanced navigations that never consult `NavigationLock`; a dirty form navigated away without any prompt (only `beforeunload` was armed). `wwwroot/js/navigationGuard.js` is loaded in `<head>` before Blazor so its capture-phase `click` and `popstate` listeners run first. `EntryNavigationGuard` arms it only while the form is dirty or submitting and answers through `RequestLeave`, which shares the one dialog. A link click is re-issued after the user confirms. For Back/Forward the script steps history back to the form, asks, and replays the move on Discard (the delta comes from `navigation.currentEntry.index`, else assumes Back). `NavigationLock` stays for programmatic navigation. Verified live: link, sidebar, Back, and Forward each ask when dirty and not when clean, Keep editing preserves the typed value, and Save navigates without a prompt.
