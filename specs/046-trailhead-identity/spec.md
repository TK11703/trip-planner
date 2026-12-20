# Feature Specification: Trailhead Brand Identity

**Feature Branch**: `046-trailhead-identity` (cut from `main`; features are no longer stacked, and 040 is intentionally unused)

**Created**: 2026-12-19

**Status**: Draft

**Depends on**: `035-design-tokens-theme-engine` (token file, bridge, theme modes), `039-accessibility-quality-gates` (contrast and scan tests), `041-brand-identity-palette` (token structure, brand-asset rules, icon set; its Coastline palette values are superseded here)

**Input**: User description: "Replace the app's brand identity (color palette, typography, shape language, focus color, logo and favicon) with the Trailhead direction: adventurous and warm, for a user plus family, mobile-first. The trip details experience (overview, table, timeline, map) must keep all behavior; only appearance changes. This feature is the foundation and must leave main shippable on its own with the existing layout and components simply taking on the new look. It does NOT include the bottom nav, dashboard rework, table stacking, or form disclosure (features 047-050)."

This is the first of a series that reshapes the app for families on phones (046 identity, then 047-050 for the bottom navigation, dashboard, table stacking, and form disclosure). It changes values, fonts, and brand assets. It changes no layout, route, copy, or behavior, so main stays shippable after this feature alone. The Coastline palette from 041 is replaced; the other 041 work (route-and-pin mark, icon set, emoji removal, `StateMessage` icons) stays as built. The shipped palette and rationale are recorded in [`contracts/color-palettes.md`](contracts/color-palettes.md).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The whole app wears the Trailhead identity in Day and Night (Priority: P1)

A traveler, or a family member on a phone, opens Trip Planner in light or dark mode. Buttons, links, the active navigation item, chips, charts, and cards use a pine-green brand with lake-blue support on warm stone (Day) or deep forest (Night). Marigold shows up only as decoration. Nothing in the interface is pink or purple, and nothing is left over from the sea-blue Coastline look.

**Why this priority**: The palette is the visible core of the identity change, and because every color already flows from tokens, it ships by changing values in one file.

**Independent Test**: Load Home, Trips, a trip (overview, table, timeline, map), and the Inbox in both themes at 360px, 768px, and 1280px. Every primary-colored element resolves to the Trailhead primary; no element resolves to a Coastline value; no interface element other than an item swatch is pink or purple.

**Acceptance Scenarios**:

1. **Given** Day mode, **When** any page loads, **Then** the page background is warm stone, cards are white, text is deep forest, and primary buttons are pine green with white labels.
2. **Given** Night mode, **When** any page loads, **Then** the page background is deep forest, cards are a slightly lighter forest, and primary buttons are mint green with dark labels.
3. **Given** System mode and a device change from light to dark, **When** the app is open, **Then** it switches without a reload (unchanged from 035).
4. **Given** the marigold accent, **When** it appears, **Then** it is decorative only (route line, logo, illustration) and never marks an error, warning, selection, or unread state.
5. **Given** any rendered interface element that is not an item swatch or a user photo, **When** its color is sampled in either theme, **Then** its hue is not in the pink-to-purple band (255-345 degrees at 10% or more saturation).
6. **Given** a trip item with a purple, pink, indigo, or magenta swatch, **When** it shows in the timeline, table, or chip, **Then** it keeps its stored color, because swatches are user data.

---

### User Story 2 - A keyboard user always sees where they are (Priority: P1)

A keyboard or switch-access user tabs through the sidebar, a form, the trip table, and a dialog. Every focused control shows a blue ring that clearly stands out from the pine green brand, in both themes, on every surface.

**Why this priority**: The old focus ring is violet. Removing all pink and purple from the chrome means the ring must change, and focus visibility is a non-negotiable accessibility target.

**Independent Test**: Tab through the key screens in Day and Night; each focused element shows a 2px blue ring with a 2px offset. The measured ring contrast is at least 3:1 against page, raised, and sunken surfaces.

**Acceptance Scenarios**:

1. **Given** Day mode, **When** a control receives keyboard focus, **Then** the ring is the Day focus blue and measures at least 3:1 against the surrounding surface.
2. **Given** Night mode, **When** a control receives keyboard focus, **Then** the ring is the Night focus blue and measures at least 3:1 against the surrounding surface.
3. **Given** a focused primary button, **When** the ring is drawn, **Then** it sits outside the button with its 2px offset and remains distinguishable from the pine fill.
4. **Given** forced-colors mode, **When** a control is focused, **Then** the system focus color is used (unchanged).

---

### User Story 3 - Headings and text use the Trailhead typefaces and stay readable if fonts fail (Priority: P1)

Headings in the app and the display utility use a friendly, characterful display face; body text and controls use a highly legible text face. If the fonts are slow or blocked, the page still renders in system fonts without broken layout, and nothing is requested from a third-party font service.

**Why this priority**: Typography carries as much of the brand as color, and the app must still work on weak mobile connections and strict networks.

**Independent Test**: Load the trip page with the fonts available, then with font requests blocked and with a throttled connection. Headings and body text use the Trailhead faces in the first case and the system stack in the others; at 360px there is no horizontal scroll, clipped control, or overlapping text in any case.

**Acceptance Scenarios**:

1. **Given** the fonts load, **When** a page renders, **Then** `h1`-`h3` and the display utility use Bricolage Grotesque, and body text, form controls, buttons, tables, and navigation use Atkinson Hyperlegible.
2. **Given** font files fail to load or are blocked, **When** the page renders, **Then** text appears in the system font stack and layout stays intact at 360px, 768px, and 1280px.
3. **Given** a slow connection, **When** the page first paints, **Then** text is visible immediately in the fallback font and swaps to the Trailhead faces when they arrive (no invisible text period).
4. **Given** the network log of any page, **When** inspected, **Then** every font request is to the app's own origin, and only the display font is preloaded.
5. **Given** dates, times, and money in the table, timeline, and expenses, **When** they render, **Then** digits stay aligned in columns (tabular numerals).

---

### User Story 4 - The trip details experience works exactly as before (Priority: P1)

A traveler opens a trip and uses the overview, table, timeline, and map: adding, editing, and assigning items, adjusting legs, navigating dates, printing, and sharing. Every function behaves as before; only the look changes.

**Why this priority**: The feature must leave main shippable on its own, and an identity change that regresses core trip behavior defeats the purpose.

**Independent Test**: Run the existing unit, component, and browser test suites and a manual pass of the trip page in Day and Night at 360px, 768px, and 1280px; no test is changed except those that assert old palette values, and no behavior differs.

**Acceptance Scenarios**:

1. **Given** a trip with legs, items, and locations, **When** the overview, table, timeline, and map render, **Then** the same content, order, controls, and interactions are present as before the change.
2. **Given** the map in Day, **When** tiles render, **Then** they carry a faint warm sepia treatment; in Night the tile treatment is unchanged.
3. **Given** the print view of a trip, **When** printed, **Then** layout, colors, and page breaks are unchanged (light and ink-friendly).
4. **Given** a user with forced colors or reduced motion enabled, **When** they use the app, **Then** both preferences are respected as before.

---

### User Story 5 - The logo and favicon match the interface (Priority: P2)

The brand mark in the sidebar and the favicon in the browser tab use the same pine green and marigold as the interface and follow the theme.

**Why this priority**: The brand mark is the most repeated identity element; leaving it Coastline blue would make the brand and the UI disagree.

**Independent Test**: Compare the sidebar mark, the favicon, and a primary button in both themes; the primary and marigold values are identical, and a scan finds no hex in brand assets that is not a palette value.

**Acceptance Scenarios**:

1. **Given** the sidebar, **When** it renders in either theme, **Then** the mark is the existing route-and-pin symbol in the on-primary color on the primary disc, with a marigold destination dot outlined so it stays visible.
2. **Given** the browser tab, **When** the device is dark, **Then** the favicon uses the Night values; when light, the Day values.
3. **Given** the brand assets folder, **When** the feature ships, **Then** every remaining brand SVG color is a palette value and no Coastline blue remains.
4. **Given** the browser address bar theme color, **When** the theme changes, **Then** it follows the new page color (the existing behavior reads the page token).

---

### User Story 6 - A maintainer can retune the palette from one place and the tests keep it honest (Priority: P2)

A maintainer reads one contract listing every role, value, and measured contrast ratio, edits values in the token file, and the Theme tests name any pair that fails or any drift between the contract and the file. The brand brief gives hue families, not exact values, so a value that fails may be nudged without a redesign.

**Why this priority**: The constitution requires evidence and automated enforcement for palette changes, and the starting values are not guaranteed to pass on the first try.

**Independent Test**: Lower the Day muted text value until it fails 4.5:1; the contrast test fails and names the pair. Change a token without updating the contract; the document-sync test fails. Change a primary token without updating its RGB companion; the parity test fails.

**Acceptance Scenarios**:

1. **Given** the Trailhead contract and `tokens.css`, **When** compared, **Then** every documented value matches, including RGB companions.
2. **Given** every documented pair, **When** measured, **Then** text pairs are at least 4.5:1 and UI and focus pairs at least 3:1, in both palettes.
3. **Given** a starting value that fails a pair, **When** the maintainer adjusts it within its hue family and updates the contract, **Then** the suite passes without changing any test threshold.
4. **Given** the favicon, **When** scanned, **Then** each hex equals a token value in the contract.

---

### Edge Cases

- **System mode switching**: Changing the device theme while the app is open switches palettes live, and the browser chrome color follows. No flash of the wrong palette on first paint (unchanged from 035).
- **Existing theme preference**: A saved Light, Dark, or System choice (cookie or account) is preserved exactly; users see the new palette in the mode they already chose. No preference is reset or migrated.
- **Forced colors and high contrast**: Text, borders, focus indicators, icons, and the brand mark stay visible; the mark uses `currentColor`, so the marigold dot becomes the system text color.
- **Print**: Print output stays light and ink-friendly, with brand marks in black or dark gray. Print colors and layout are unchanged; the typeface follows the body font (or its fallback) with no print-specific rules added.
- **Slow font load and flash of fallback text**: Text shows in the fallback font first and swaps on arrival. The fallback is chosen so line breaks and control sizes shift minimally; no control moves out of tap range and no text is hidden while loading.
- **Fonts blocked or unsupported glyphs**: If a font file is blocked, or a character (an uncommon script in a place name) is not in the font subset, the system stack renders it and layout holds.
- **Body font weights**: Atkinson Hyperlegible ships regular and bold only, while existing styles also use medium (500) and semibold (600). Those requests resolve to the nearest shipped weight; no text becomes unreadable or changes size.
- **Marigold beside warning (Night)**: Night marigold and the Night warning amber are close in hue. The accent is never used beside a warning as the same kind of signal, and warnings always carry an icon and text.
- **Success next to pine primary**: Success green and the pine primary are close in hue. Success always carries an icon and text, and the contract's separation check decides whether success shifts toward teal.
- **Dark map tiles**: The Night tile treatment is unchanged; only the Day filter changes.
- **Item swatches on the new surfaces**: The 16 swatches and their tinted chips keep their stored values; chip text on the new Night raised surface stays at least 4.5:1.
- **Browsers without `light-dark()`**: Existing fallback behavior from 035 is unchanged; this feature does not change browser support.
- **Cached assets**: Users with stale cached CSS or fonts see the old look until the asset fingerprint changes; token and font files are fingerprinted already or served with a changed URL.
- **Apple touch icon**: It uses the Day favicon values because the operating system renders it without theme information.

## Requirements *(mandatory)*

### Functional Requirements

**Palette and tokens**

- **FR-001**: The system MUST replace the palette values in `tokens.css` with the Trailhead Day and Trailhead Night values in `contracts/color-palettes.md`, keeping every token name (adding none for color roles).
- **FR-002**: The primary brand color MUST be pine green and the secondary lake blue, in both themes; the Day and Night neutrals MUST be warm stone and deep forest respectively.
- **FR-003**: The accent MUST be marigold and decorative only: it MUST NOT signal state, accent text MUST use `--tp-accent-text`, and Bootstrap's warning variables MUST continue to map to `--tp-warning`, not the accent.
- **FR-004**: The interface MUST contain no pink or purple: every non-item color role in both themes MUST fall outside the 255-345 degree hue band at 10% or more saturation, and no stylesheet or component MAY introduce one. The 16 item swatches and their chips are unchanged and exempt.
- **FR-005**: The focus color MUST be blue (Day and Night values in the contract), drawn as a 2px ring with a 2px offset, and MUST measure at least 3:1 against the page, raised, and sunken surfaces in both themes.
- **FR-006**: The 16 item swatch values and their stored names MUST NOT change, and the item color picker MUST NOT change.
- **FR-007**: Status colors (success, warning, danger, info and their companions) MUST keep their existing values unless the success separation check in the contract fails, in which case only success and its companions MAY shift toward teal while all documented pairs still pass.
- **FR-008**: The light-mode map tile filter MUST be `sepia(.15) saturate(.9)`; the dark filter MUST be unchanged.
- **FR-009**: The documented hex values are starting points: values MAY be adjusted within their hue families to pass the contrast tests and the RGB-companion parity test, and the contract MUST be updated in the same change. Test thresholds MUST NOT be weakened.
- **FR-010**: The `--tp-*-rgb` companions MUST equal the hex roles in both themes.
- **FR-011**: The derived tokens (hover, scrim, shadows, hero overlays) MUST be retinted per the contract with alpha values unchanged, and text over the hero photo MUST keep at least 4.5:1.

**Typography**

- **FR-012**: Headings `h1`-`h3` and a display utility class MUST use Bricolage Grotesque; body text, form controls, buttons, tables, navigation, and `h4`-`h6` MUST use Atkinson Hyperlegible.
- **FR-013**: Both typefaces MUST be self-hosted as woff2 files in the web project, with their open-font licenses shipped alongside, and MUST NOT be requested from any third-party origin.
- **FR-014**: Font declarations MUST use `font-display: swap`; only the display font MUST be preloaded, and the preload MUST match the URL the stylesheet requests so it is not fetched twice.
- **FR-015**: Both font tokens MUST end in the system font stack as a fallback, so text renders readably and layout holds if either file fails or is blocked.
- **FR-016**: Tabular numerals MUST remain in effect for dates, times, and money, and digit alignment in the table, timeline, and expenses MUST NOT regress.
- **FR-017**: Fonts MUST cover Latin and Latin Extended characters; other characters fall back to the system stack.

**Shape**

- **FR-018**: The medium radius MUST become `.5rem` and the large radius `.75rem`; the small and pill radii and every other spacing, size, and layout value MUST be unchanged.

**Brand assets**

- **FR-019**: The favicon MUST be recolored to the Trailhead Day and Night values in the contract and keep its light and dark switching; each hex in it MUST equal a palette value.
- **FR-020**: The sidebar brand mark MUST keep its route-and-pin shape and inline-SVG, `currentColor`, token-only construction, with the destination dot using `--tp-accent` and remaining visible on the primary disc in both themes.
- **FR-021**: No brand asset MAY contain a Coastline value or any hex that is not a Trailhead palette value, and the hero photo overlay MUST be retinted per FR-011.

**Behavior preserved**

- **FR-022**: No layout, route, copy, spacing, or behavior MAY change except colors, typefaces, radii, the map tile filter, and brand assets; the overview, table, timeline, and map MUST keep all existing behavior.
- **FR-023**: Theme mode selection, persistence, first-paint behavior, forced-colors support, reduced-motion support, and print styles MUST be unchanged, and a user's saved theme preference MUST be preserved.
- **FR-024**: The feature MUST add no runtime dependency other than the font files and MUST NOT add a CSS preprocessor, a font service, or a new map tile provider.

**Tests and documentation**

- **FR-025**: The palette contract tests (`PaletteDocumentSyncTests`, `PaletteContrastTests`, `BrandAssetColorTests`) MUST read the 046 contract; the 041 contract MUST carry a one-line pointer marking it superseded; the Coastline names in tests and code comments MUST become Trailhead; and the UI quality workflow's path filter MUST include the 046 contract.
- **FR-026**: `PaletteContrastTests` MUST include the pairs the contract marks as added (border-strong and focus on the sunken surface), and a test MUST fail when a non-item color role falls in the pink-to-purple hue band.
- **FR-027**: A test MUST fail when a font is declared from a remote URL or any font file is referenced from outside the web project, and the existing raw-color, stylesheet-order, brand-asset, bridge, and accessibility tests MUST continue to pass unchanged in intent.
- **FR-028**: `docs/design/design-system.md` MUST be updated to name Trailhead, the accent rule, the typefaces and their fallback, the shape scale, the blue focus ring, and the 046 contract path; `docs/design/palette-options.md` MUST be updated to show Trailhead as the selected palette and mark Coastline superseded. (These doc edits are part of implementation, not of this specification step.)

### Out of Scope

- Bottom navigation, dashboard rework, table stacking on phones, and progressive form disclosure (features 047-050).
- A new map tile provider, changes to the item swatch picker or its 16 colors, a Sass build, any API change, any database change, and any new copy.
- Changes to the sidebar layout, component structure, or spacing scale.

### Key Entities

- **Palette**: Named set of role colors; now Trailhead Day and Trailhead Night, recorded in the 046 contract.
- **Design token**: Unchanged concept; color, font, and radius values replaced, with the same names (plus a display-font token).
- **Typeface**: A self-hosted font family with a role (display or body), a fallback stack, and a license record.
- **Brand asset**: Logo mark, favicon, hero photo overlay, and icon set; not persisted data.
- **Theme preference**: Existing saved Light, Dark, or System choice; read and preserved, never changed by this feature.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of documented palette pairs meet their threshold (4.5:1 text, 3:1 UI and focus) in both themes, enforced in the Web test suite, with no threshold lowered.
- **SC-002**: 0 raw color literals outside `tokens.css`, 0 brand-asset hex values that are not palette values, and 0 non-item color roles in the pink-to-purple hue band.
- **SC-003**: 0 occurrences of any Coastline hex value in tokens, styles, brand assets, tests, or docs, apart from the superseded 041 contract, its pointer, and the historical Option C section of `palette-options.md`.
- **SC-004**: The sidebar mark, favicon, and primary button resolve to the same primary value per theme in a rendered check.
- **SC-005**: Keyboard focus is visible on every interactive control on Home, Trips, a trip, and the Inbox in both themes, with the ring measuring at least 3:1 against its surface.
- **SC-006**: With fonts blocked, the trip page, Trips list, and Inbox show no horizontal scroll and no clipped or overlapping controls at 360px, 768px, and 1280px; with fonts loaded, the same holds.
- **SC-007**: Text is visible in the first render with fonts still loading (no invisible-text period), and the cumulative layout shift caused by the font swap on the trip page is 0.1 or less.
- **SC-008**: Every font request in a full page load is same-origin, exactly one font file (the display font) is preloaded, and the preloaded file is not downloaded a second time.
- **SC-009**: The initial font payload (the preloaded display font) is at most 80 KB and all font files together are at most 250 KB.
- **SC-010**: Existing axe scans from 039 pass in both themes at 1280px and 360px with no new exclusions, and all existing automated tests pass; the only tests changed are those that assert old palette names or values.
- **SC-011**: A manual check of Day and Night at 360px, 768px, and 1280px finds no regression in the trip page, timeline, table, or map; forced-colors, reduced-motion, and print output are unchanged.
- **SC-012**: Changing one primary token value (with its RGB companion) updates every primary-colored element in that theme and no others.
- **SC-013**: A returning user with a saved theme choice sees that same mode, in the new palette, on the first load after release.

## Assumptions

- **Direction approved**: Trailhead (adventurous, warm; a user plus family; mobile-first) is the chosen identity and supersedes Coastline. Pine green is primary, lake blue secondary, marigold decorative accent; neutrals are warm stone (Day) and deep forest (Night).
- **Values are starting points**: The hex values in the contract come from the brand brief and were measured to pass every documented pair. If a later change makes one fail, adjusting it within its hue family is expected and permitted.
- **Success unchanged**: Success keeps its 041 value because it passes the separation check (color difference at least 8; 13.2 Day, 9.4 Night) and always carries an icon and text. The threshold of 8 is chosen as clearly distinguishable side by side; it is a contract rule, not a WCAG requirement.
- **Derived values chosen here**: `--tp-on-secondary` (Day white, Night on-primary forest), the forest bases for scrims, hero overlay, and Day shadows, and the added contrast pairs on the sunken surface were not in the brief and are recorded in the contract.
- **Fonts**: Bricolage Grotesque and Atkinson Hyperlegible are both open-font-licensed. Subsetting to Latin and Latin Extended, the font-size budget (SC-009), and the fallback-metric tuning to limit layout shift are plan-stage decisions within these limits. If the chosen Atkinson build lacks tabular numerals, digit alignment is preserved by another means.
- **Brand mark shape**: The route-and-pin mark from 041 stays; the recolor needs no new drawing. The favicon is recolored by editing its hex values.
- **No data change**: Item swatch names, stored theme preferences, and all persisted data are untouched, so there is no migration.
- **Vendored Bootstrap**: Its unused `--bs-purple` and `--bs-pink` variables remain in the vendored file and are never referenced by the interface; the vendored file is not edited.
- **Branching**: This feature is cut from `main` and merges to `main`, independent of any other open feature branch.
- **Manual checks**: The Day and Night checks at 360px, 768px, and 1280px are manual (with the existing browser scans where they cover the same ground), recorded in the feature's quickstart during planning.
