# Data Model: Design Tokens and Theme Engine

**Feature**: `035-design-tokens-theme-engine`

## Persisted data

### `theme_preferences` (existing table, one changed constraint)

| Column | Type | Notes |
|---|---|---|
| `traveler_id` | `text` PK | From validated claims |
| `theme_mode` | `text NOT NULL` | **Constraint widened** from `IN ('light','dark')` to `IN ('light','dark','system')` |
| `created_at_utc` | `timestamptz` | unchanged |
| `updated_at_utc` | `timestamptz` | unchanged |

Migration `029_theme_preference_system.sql` (forward-only, deterministic, safe for existing rows):

```sql
ALTER TABLE theme_preferences DROP CONSTRAINT IF EXISTS theme_preferences_theme_mode_check;
ALTER TABLE theme_preferences ADD CONSTRAINT theme_preferences_theme_mode_check
    CHECK (theme_mode IN ('light', 'dark', 'system'));
```

No data backfill: absence of a row already means "no account choice" and behaves as System.

## Non-persisted state

| Item | Shape | Lifetime |
|---|---|---|
| Cookie `tp-theme` | `light` \| `dark` \| `system` | 1 year, per device |
| Chosen mode | `ThemeMode` {Light, Dark, System} | Per page load; mirrors cookie/account |
| Resolved mode | `light` \| `dark` | Computed from chosen mode and device |
| Token file | CSS custom properties | Build artifact; versioned in source |

## State rules

- Resolved mode = chosen mode unless chosen is System, then the device preference.
- Saving to the account never blocks applying the mode locally.
- Identity for the account preference always comes from validated claims; the request carries only the mode.
