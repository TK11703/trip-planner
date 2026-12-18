# Feature Specification: Brand Identity and Coastline Palette

**Feature Branch**: `041-brand-identity-palette` (no branch created; selection uses `.specify/feature.json`)

**Created**: 2026-12-18

**Status**: Draft

**Depends on**: `035-design-tokens-theme-engine` (token file, bridge, theme modes), `039-accessibility-quality-gates` (contrast, literal, and scan tests)

**Input**: User description: "Improve the color scheme and identity. Palette option C (Ocean & Coral) is approved. Keep light and dark modes. Replace the logo and brand assets so the brand and UI agree. Booking is out of scope; the app accepts booked items for review and display."

This is the first of five follow-up features (041 identity and palette, 042 feedback and confirmation patterns, 043 in-place editing, 044 inbox review, 045 trip page and navigation). It changes values, brand assets, and icon use. It changes no layout and no behavior. Option C is documented and compared in `docs/design/palette-options.md`.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The whole site wears one new color identity (Priority: P1)

A traveler opens Trip Planner in light or dark mode. Buttons, links, the active sidebar destination, chips, charts, and focus rings use the new sea-blue brand on warm sand (light) or deep navy (dark), with no leftover teal.

**Why this priority**: The palette is the visible core of the redesign, and because every color already flows from tokens, it ships by changing one file.

**Independent Test**: Load Home, Trips, a trip, and the Inbox in both themes; every primary-colored element resolves to the Coastline primary and no element resolves to the old teal or indigo values.

**Acceptance Scenarios**:

1. **Given** light mode, **When** any page loads, **Then** the page background is the warm sand token and primary buttons are sea blue with white labels.
2. **Given** dark mode, **When** any page loads, **Then** the page background is deep navy and primary buttons are light blue with dark labels.
3. **Given** System mode and a device change from light to dark, **When** the site is open, **Then** it switches without a reload (unchanged from 035).
4. **Given** the coral accent, **When** it appears, **Then** it is decorative only (route line, logo, illustration) and never marks an error, warning, selection, or unread state.

---

### User Story 2 - The logo, favicon, and illustrations match the interface (Priority: P1)

The brand mark in the sidebar, the browser tab icon, and any illustration use the same blue, sea-green, and coral as the interface, and they follow the theme.

**Why this priority**: Today the logo, favicon, and illustrations use an older teal, indigo, and cyan that the interface no longer uses, so the brand and the product look unrelated.

**Independent Test**: Compare the sidebar mark, the favicon, and a primary button in both themes; their blues are token values, and a scan finds no hex in brand assets that is not a palette token value.

**Acceptance Scenarios**:

1. **Given** the sidebar, **When** it renders in either theme, **Then** the mark is a route-and-pin symbol drawn in the on-primary color on the primary disc, with a coral route dot.
2. **Given** the browser tab, **When** the device is dark, **Then** the favicon uses the Night palette values; when light, the Day values.
3. **Given** the brand assets folder, **When** the feature ships, **Then** no unused asset remains and every remaining SVG color is a palette value.
4. **Given** the home hero photo, **When** it shows in either theme, **Then** its overlay uses the retinted navy scrims and text over it keeps 4.5:1.

---

### User Story 3 - Emoji no longer stand in for icons (Priority: P2)

Icons across Home, FAQ, Inbox, state messages, the chat button, and dismiss controls come from the application icon set, so they scale, theme, and read consistently on every device.

**Why this priority**: Emoji render differently per operating system, cannot take theme colors, and clash with the line icons used everywhere else.

**Independent Test**: Search the Razor files for emoji code points; none remain in interface content. Visual review of Home, FAQ, Inbox, and state messages shows the same icon style as the sidebar.

**Acceptance Scenarios**:

1. **Given** Home, **When** the transport cues render, **Then** car, train, plane, and boat use the existing line icons in the on-image color (they sit on the photo overlay, so the secondary color would not meet contrast).
2. **Given** a state message, **When** it shows, **Then** its icon is an icon-set glyph chosen by tone, not a text character.
3. **Given** a screen reader, **When** it reads an icon-only control, **Then** the accessible name is unchanged or improved.

---

### User Story 4 - Colors are re-tunable and verified (Priority: P2)

A maintainer reads one contract listing every role, value, and measured contrast ratio, changes a value in the token file, and the Theme tests name any pair that now fails or any drift between the contract and the file.

**Why this priority**: The constitution requires evidence and automated enforcement for palette changes.

**Independent Test**: Lower the Day muted text value until it fails 4.5:1; the contrast test fails and names the pair. Change a token without updating the contract; the document-sync test fails.

**Acceptance Scenarios**:

1. **Given** the Coastline contract and `tokens.css`, **When** compared, **Then** every documented value matches.
2. **Given** every documented pair, **When** measured, **Then** text pairs are at least 4.5:1 and UI and focus pairs at least 3:1, in both palettes.
3. **Given** the favicon, **When** scanned, **Then** each hex equals a token value in the contract.

---

### Edge Cases

- Browsers without `light-dark()` support keep the existing fallback behavior from 035; this feature does not change browser support.
- Forced-colors mode keeps text, borders, focus indicators, and the brand mark visible (the mark uses `currentColor`).
- Item swatches (16 stored colors) keep their values; the blue, teal, and navy swatches stay visually distinct from the primary because swatches are small edge marks and chip tints.
- Print output stays light and ink-friendly; brand marks print in black or dark gray.
- The apple-touch-icon uses the Day favicon values because it is rendered by the operating system without theme information.
- Users on stale cached CSS see the old palette until the asset fingerprint changes; token files are fingerprinted already.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST replace the palette values in `tokens.css` with the Coastline Day and Coastline Night values in `contracts/color-palettes.md`, keeping every token name.
- **FR-002**: The Day secondary color MUST be the sea green documented in the contract, and indigo MUST no longer appear anywhere in tokens, styles, or brand assets.
- **FR-003**: The accent color MUST NOT be used to signal state; accent text MUST use `--tp-accent-text`, and Bootstrap's warning variables and `.btn-warning` MUST map to `--tp-warning` with the new `--tp-on-warning` label color, not to the accent.
- **FR-004**: The focus color MUST be the documented violet in both themes and stay at least 3:1 against the surrounding surface.
- **FR-005**: The sidebar brand mark MUST be the route-and-pin symbol defined in `contracts/brand-assets.md`, drawn with `currentColor` and tokens.
- **FR-006**: The favicon MUST switch between Day and Night values by device color scheme, and each hex in it MUST equal a palette value.
- **FR-007**: Unused brand SVGs (`trip-planner-mark.svg`, `trip-planner-globe.svg`, `home-welcome.svg`, `about-illustration.svg`) MUST be deleted unless a task proves they are referenced; remaining brand SVGs MUST obey FR-006.
- **FR-008**: The hero photo overlay tokens MUST be retinted to the Coastline navy with unchanged alpha, and text over the photo MUST keep at least 4.5:1.
- **FR-009**: Emoji and text-character glyphs used as interface icons MUST be replaced by icon-set icons; the icon set MUST gain the missing glyphs listed in the contract.
- **FR-010**: Contrast tests MUST cover every pair in the Coastline contract and every item-color chip in both themes.
- **FR-011**: The palette document-sync test MUST read the Coastline contract, and the 035 contract MUST carry a one-line pointer marking it superseded.
- **FR-012**: A test MUST fail when any brand SVG contains a hex that is not a palette value, or when Razor or stylesheet files contain a raw color (existing rule, retained).
- **FR-013**: `docs/design/design-system.md` MUST describe Coastline, the accent rule, the brand-asset rule, and the 041 contract path.
- **FR-014**: No layout, route, copy, or behavior MAY change except icon glyphs and brand assets.
- **FR-015**: Theme mode selection, persistence, and first-paint behavior from 035 and 040 MUST be unchanged.

### Key Entities

- **Palette**: Named set of role colors, now Coastline Day and Coastline Night.
- **Brand asset**: Logo mark, favicon, hero photo, and the icon set; not persisted data.
- **Design token**: Unchanged concept; values replaced.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of documented palette pairs meet their threshold in both themes, enforced in the Web test suite.
- **SC-002**: 0 raw color literals outside `tokens.css`, and 0 brand-asset hex values that are not palette values.
- **SC-003**: 0 emoji code points remain in `.razor` interface content (currently 15 uses in 7 files).
- **SC-004**: The sidebar mark, favicon, and primary button resolve to the same primary value per theme in a rendered check.
- **SC-005**: Existing axe scans from 039 pass in both themes at 1280px and 360px with no new exclusions.
- **SC-006**: Changing one primary token value updates every primary-colored element in that theme and no others.

## Assumptions

- Option C is approved: sea-blue primary, sea-green secondary, coral accent, warm sand and deep navy neutrals.
- The Day secondary is `#17726C`, darker than the `#1B7F79` shown in the options page, because the lighter value gave only 4.08:1 on the tinted secondary fill; the options page is updated to match.
- The focus ring becomes violet so it differs from the blue primary and the coral accent.
- Success, warning, danger, and info keep their 035 values.
- The product name and wordmark text stay "Trip Planner"; only the mark is redrawn.
- No new fonts, icon libraries, or CSS frameworks are added; new icons are inline SVG paths in the existing icon component.
- Palette names change from Atlas Day and Atlas Night to Coastline Day and Coastline Night in code comments, tests, and docs.
