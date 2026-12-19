# Contract: Editor Panel

**Feature**: `043-in-place-editing`

## 1. URL state

The panel is driven by one query parameter on `/trips/{tripId}`, combined with the existing `tab`, `view`, and `date` parameters.

| Intent | Query | Example |
|---|---|---|
| Edit item | `edit=item:{itemId}` | `/trips/{id}?tab=details&view=timeline&date=2026-09-14&edit=item:{itemId}` |
| Edit leg | `edit=leg:{legId}` | `...&edit=leg:{legId}` |
| New item | `edit=item:new` with optional `legId={legId}` and `startLocal=yyyy-MM-dd'T'HH:mm:ss` | `...&edit=item:new&legId={legId}&startLocal=2026-09-14T09:00:00` |
| New leg | `edit=leg:new` | `...&edit=leg:new` |

Rules:

- Opening the panel pushes a history entry; closing after Cancel or Escape navigates back to the URL without `edit`; closing after Save replaces the entry so Back does not reopen a saved form.
- Unknown or malformed `edit` values are ignored and the page loads normally.
- The same parsing and `legId`/`startLocal` validation as the existing `TrackedItemEntry` is used, with the same error messages.
- `EntryPageUrls` gains `TripPanel(Guid tripId, PanelTarget target, ...)` and keeps `NormalizeReturnUrl` as the only way a return value is accepted.
- Read-only viewers: the `edit` parameter is ignored.

## 2. Opening controls

Existing links keep their `href` to the full-page routes. Controls that can open the panel add `data-tp-edit="leg:{id}|item:{id}|leg:new|item:new"` plus optional `data-tp-leg` and `data-tp-start`.

A delegated handler in `wwwroot/js/tripEditor.js` (loaded with `tripFocus.js`):

| Condition | Result |
|---|---|
| Plain primary click and viewport at least 992px | `preventDefault`, then call the page's `[JSInvokable] OpenEditorAsync(target, legId, start)` |
| Modified click (Ctrl, Command, Shift, Alt), middle button, or viewport under 992px | Do nothing; the link navigates to the full page |

The handler is a module with `init(dotNetRef)` and `dispose()`; no inline script.

## 3. Panel component

`Components/Trips/TripEditorPanel.razor`, built on the 042 `AppDialog` shell. This feature adds a `Presentation` parameter (`Dialog` default, `Panel`) to `AppDialog`; `Panel` anchors the native dialog to the inline-end edge as a full-height sheet.

| Aspect | Contract |
|---|---|
| Parameters | `Trip` (`TripDetail`), `Target` (kind, id, new), `Prefill`, `Personalization`, `OnSaved`, `OnClosed` |
| Content | `TripLegForm` or `TrackedItemForm` with `OnSaved` and `OnCancel` wired; both inside an `EntryNavigationGuard` for dirty tracking |
| Title | "Edit item", "New item", "Edit leg", "New leg" (heading, `aria-labelledby`) |
| Layout | Right-anchored sheet, 36rem wide from 992px, header with title and Close, scrollable body, form action bar always visible |
| Behavior | Focus trap and Escape from the native dialog; Escape or Close with a dirty form raises the 042 leave dialog; opener focus restored on close |
| Style | `--tp-surface-overlay`, `--tp-border`, `--tp-shadow-overlay`, scrim `--tp-scrim`; slide uses `--tp-duration-*` inside `prefers-reduced-motion: no-preference` |
| Forced colors | System colors for border and focus |

## 4. Trip page responsibilities

`TripDetails.razor`:

- Parse `edit` in `OnParametersSetAsync`, find the target in `_trip`, and render `TripEditorPanel`; unknown ids show the existing unavailable alert inside the page, not the panel.
- Load `PersonalizationPreferences` once with `ProfileApi.GetAsync()` when the first item panel opens, and cache it for the page visit.
- On `OnSaved`: `ReloadAsync()` for trip data, call `_timeline?.ReloadAsync()`, raise the 042 success notice, close the panel, and restore focus to `#item-{id}` or `#leg-{id}` via the existing `tripFocus.js` helper.
- Keep `CurrentTripReturn` pointing at the page without `edit` so full-page links from the panel (such as "Open full page") return correctly.

`TripTimeline.razor`: add `public Task ReloadAsync()` that re-calls `GetTimelineAsync` and re-renders; add `data-tp-edit` attributes to leg titles, item chips, "Add item", "Add leg", and slot controls.

`TripItineraryTable.razor`: add `data-tp-edit` attributes to leg and item links and the add controls.

## 5. Form compatibility

`TripLegForm` and `TrackedItemForm` already expose `OnSaved`, `OnCancel`, `OnSubmittingChanged`, and a cascading `EntryNavigationGuard`; no parameter change is required. Their delete confirmations use the 042 dialog. Their submit behavior and API calls are unchanged.

## 6. Verification

| Check | Test |
|---|---|
| `edit` parsing and validation | `EditorPanelUrlTests` (bUnit) |
| Open, save, refresh, close | `TripEditorPanelTests` (bUnit) and `InPlaceEditFlowTests` (Playwright) |
| Modified click and narrow viewport use the full page | `InPlaceEditFlowTests` |
| Place preserved | `InPlaceEditFlowTests` |
| Keyboard trap, Escape, focus return | `InPlaceEditFlowTests` |
| Read-only viewer cannot open | `EditorPanelUrlTests` |
| Axe with panel open, both themes | 039 scan set |
