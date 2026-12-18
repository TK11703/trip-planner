ALTER TABLE theme_preferences DROP CONSTRAINT IF EXISTS theme_preferences_theme_mode_check;

ALTER TABLE theme_preferences
    ADD CONSTRAINT theme_preferences_theme_mode_check
    CHECK (theme_mode IN ('light', 'dark', 'system'));
