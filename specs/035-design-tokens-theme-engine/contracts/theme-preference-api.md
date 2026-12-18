# Contract: Theme Preference API (additive change)

**Feature**: `035-design-tokens-theme-engine` | Existing endpoints under the theme preference route group; authentication and owner scoping unchanged (identity from validated claims, never from the request body).

## Wire values

`ThemeMode` gains one value:

| JSON | .NET (`TripPlanner.Contracts.Theme.ThemeMode`) |
|---|---|
| `"light"` | `Light` |
| `"dark"` | `Dark` |
| `"system"` | `System` (new) |

## Endpoints

| Method | Behavior change |
|---|---|
| `GET` | Unchanged shape. Returns `200 ThemePreferenceResponse` including `themeMode: "system"` when saved, `204` when nothing is saved. |
| `PUT` | `UpdateThemePreferenceRequest.ThemeMode` accepts `light`, `dark`, or `system`. `null` or an undefined value still returns `400 ProblemDetails`. |

`ThemePreferenceResponse(ThemeMode, ThemePreferenceSource, UpdatedAtUtc)` is unchanged.

## Compatibility

- Additive: existing `light`/`dark` rows and callers are valid.
- Rolling deploy: an older API binary that reads a `system` row maps any non-`dark` value to Light; it never returns `system`. Deploy the database migration and API before the Web change so Web never sends `system` to an API that rejects it.
- The Web client treats an unknown returned value as `system`.

## Persistence

Forward-only migration `029_theme_preference_system.sql` replaces the `theme_mode` CHECK constraint to allow `light`, `dark`, `system`. Existing rows are untouched. See [data-model.md](../data-model.md).
