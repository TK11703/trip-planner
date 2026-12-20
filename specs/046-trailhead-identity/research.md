# Research: Trailhead Brand Identity

**Feature**: `046-trailhead-identity` | Source: audit of `src/TripPlanner.Web`, `tests/`, `docs/design`, and `.github` on 2026-12-19, an independent recomputation of the palette contract, and a check of the font package listings on jsDelivr and the Fontsource API.

## Baseline (before)

| Measure | Value |
|---|---|
| Palette | Coastline (041): sea-blue `#0B5CAD` / `#6AB0FF`, sea-green secondary, coral accent, sand and navy neutrals, violet focus ring |
| Typefaces | None shipped. `--tp-font-sans` is the system stack; `--tp-font-mono` is unused by the UI. `BrandingPaletteCssTests.FontStack_IsSystemUi_WithNoWebFontDownload` pins "no `@font-face`" |
| Heading font rule | None. Bootstrap's reboot sets only `font-weight: 500`; headings inherit the body family |
| Radius scale | `--tp-radius-sm` `.375rem`, `-md` `.625rem`, `-lg` `1rem`, `-pill` `999px` (Bootstrap maps `--bs-border-radius*` from them in `bootstrap-bridge.css`) |
| Map tiles | Day `--tp-map-tile-filter: none`; Night `invert(1) hue-rotate(180deg) brightness(.9) contrast(.9)`; applied only to `.leaflet-tile-pane` in `trip-surfaces.css` |
| Static file serving | `app.UseStaticFiles()` only (no `MapStaticAssets`); `@Assets[...]` in `App.razor` is the identity mapping for these files, and no stylesheet `url()` is fingerprinted |
| Security headers | HSTS only. No Content-Security-Policy in `src`, `infra`, or `scripts` |
| Brand assets | `trip-planner-favicon.svg` (Coastline hex), `BrandMark.razor` (tokens only), `home-hero.jpg`, `ATTRIBUTION.md` |
| Tests pinning Coastline | `BrandingPaletteCssTests` (values, `LegacyPalettes_AreRemoved`, font-stack test), `PaletteContrastTests` (label text), `PaletteDocumentSyncTests` and `BrandAssetColorTests` (contract path), `TripSurfaceStylesTests` (map filter `none`), `SidebarChromeRegressionTests` (E2E: Night label `rgb(6, 25, 43)`) |
| Docs naming Coastline | `docs/design/design-system.md`, `docs/design/palette-options.md`, `tokens.css` header, `BrandMark.razor.css` comment, `.specify/memory/constitution.md` Principle IX |

## Decisions

### D1 - Get the fonts from Fontsource files on jsDelivr, pinned by version

- **Decision**: Download the individual `woff2` files and the package `LICENSE` text from `https://cdn.jsdelivr.net/npm/<package>@<version>/...` once, commit them under `wwwroot/fonts/`, and record package, version, source URL, byte size, and SHA-256 in `wwwroot/fonts/ATTRIBUTION.md` (the same pattern as `wwwroot/img/brand/ATTRIBUTION.md`). The packages are `@fontsource-variable/bricolage-grotesque@5.3.2` and `@fontsource/atkinson-hyperlegible@5.3.1`.
- **Why**: Fontsource ships the Google Fonts builds already subset by Unicode range, so there is no subsetting tool to run. The files are plain static assets; nothing is added to the build, no npm dependency, and nothing is fetched at runtime (FR-013, FR-024).
- **Reachability (checked 2026-12-19 from this machine)**: `cdn.jsdelivr.net` answers `200` with the expected sizes for all eight URLs below. `registry.npmjs.org` fails with an SSL error here, and Node and npm are not installed, so `npm pack` and `@fontsource` installs are not usable. The implementer needs only `Invoke-WebRequest` against jsDelivr. If that is blocked on the implementer's network, download the same files from the Google Fonts distribution of each family or from the upstream repositories by hand.
- **User step flagged**: Confirm the OFL 1.1 licenses are acceptable and keep the two license files in the repository (see D9). No account, key, or payment is involved.
- **Alternatives**: `npm install @fontsource/...` plus a copy step (adds Node to a .NET-only build for no gain); Google Fonts CDN (third-party request, breaks FR-013 and the privacy posture); `libman` (extra tool, same files).

| File | Package and version | Bytes (verified) |
|---|---|---|
| `bricolage-grotesque-latin-wght-normal.woff2` | `@fontsource-variable/bricolage-grotesque@5.3.2` | 41,248 |
| `bricolage-grotesque-latin-ext-wght-normal.woff2` | same | 18,716 |
| `atkinson-hyperlegible-latin-400-normal.woff2` | `@fontsource/atkinson-hyperlegible@5.3.1` | 17,208 |
| `atkinson-hyperlegible-latin-700-normal.woff2` | same | 17,524 |
| `atkinson-hyperlegible-latin-ext-400-normal.woff2` | same | 9,384 |
| `atkinson-hyperlegible-latin-ext-700-normal.woff2` | same | 9,372 |
| `LICENSE` (OFL 1.1 text, Bricolage) | variable package | 4,401 (listing) |
| `LICENSE` (OFL 1.1 text, Atkinson) | static package | 4,603 (listing) |

Font payload: 113,452 bytes (110.8 KiB) against the 250 KB budget; the preloaded file is 41,248 bytes (40.3 KiB) against the 80 KB budget (SC-009).

### D2 - Bricolage Grotesque as one variable `wght` file

- **Decision**: Use the variable `wght` build (latin 41,248 B; latin-ext 18,716 B), declared with `font-weight: 200 800`.
- **Why**: One file covers every weight a heading or the display utility asks for (500 from Bootstrap's heading rule, 700 from `fw-bold`, 300 from `.display-*`). The static single-weight alternative (700, latin 22,384 B) is 19 KB smaller but fixes the weight and would force a second file the first time a design asks for another.
- **Both options fit the budget**, so the choice is about flexibility, not size. If the preload budget ever tightens, switching to the static 600 or 700 file is a two-line change in `base.css` and `App.razor`.
- **Not used**: the `opsz`, `wdth`, and `standard` builds (77,836 to 131,548 B for latin), which break the 80 KB preload budget.

### D3 - Atkinson Hyperlegible (original, 400 and 700), as the spec names it

- **Decision**: Ship the static regular and bold files for latin and latin-ext (four files). Request weights resolve by the CSS font-matching rule: 500 uses the 400 file, 600 uses the 700 file; nothing renders in a synthesized weight. Italic is not shipped; the three italic uses (`.ttl-leg-count-empty` in `app.css`, and `fst-italic` in `TripTimeline.razor` and `TripCard.razor`) render with browser-synthesized slant on short empty-state text.
- **Why**: FR-012 and the edge case "Body font weights" name this family and accept the nearest-weight mapping. The weights the app uses today are 400, 500, 600, and 700 (`fw-semibold` and `font-weight: 600` are common); medium text will look regular and semibold will look bold, which is the expected, spec-accepted change.
- **Alternative recorded as an open question**: `@fontsource/atkinson-hyperlegible-next` (Atkinson Hyperlegible Next, v5.3.1, OFL 1.1) is variable (200 to 800) with true 500 and 600. It is a newer drawing of the same family and would remove the weight snapping at the cost of a different file set whose sizes were not measured. The plan keeps the original family because the spec names it and has approved the behavior; switching later changes only the files and the `@font-face` block.
- **Weights not shipped**: 200, 300, 800 and italics, because no style in `src` uses them.

### D4 - `@font-face` lives at the top of `base.css`, with relative URLs

- **Decision**: Declare the six faces (two families, with `unicode-range` per subset) at the top of `wwwroot/css/base.css`. URLs are `url("../fonts/<file>.woff2") format("woff2")`, the same relative style as the hero image in `app.css`. Every face sets `font-display: swap`.
- **Why**: `base.css` already owns element typography; `tokens.css` stays values only; no new stylesheet changes the order test `StylesheetsLoadInTheDocumentedOrder`. No inline `<style>` is added, so a later `style-src 'self'` policy would not break it.
- **Unicode ranges** come from the Fontsource metadata (recorded in the contract) so the latin-ext file is requested only when a page contains a character outside latin, which keeps typical pages at one display file plus the one or two body files they use.
- **Alternatives**: `@font-face` inside `tokens.css` (breaks "tokens.css holds tokens"); a new `fonts.css` (needs an `App.razor` link and an order-test change); inline `<style>` with `@Assets[...]` URLs (adds inline CSS and splits font declarations from the other stylesheets).

### D5 - Preload only the display font, with a literal URL that matches the stylesheet

- **Decision**: In `App.razor` `<head>`, add exactly one `<link rel="preload" as="font" type="font/woff2" crossorigin href="fonts/bricolage-grotesque-latin-wght-normal.woff2" />`, and do not use `@Assets[...]` for it.
- **Why**: A preloaded font is reused only if the request matches the later `@font-face` request (same URL and CORS mode). The stylesheet requests `/fonts/bricolage-grotesque-latin-wght-normal.woff2` (the CSS `url()` is not rewritten). `@Assets[...]` can return a fingerprinted URL if the app ever adopts `MapStaticAssets`, which would make the preload a second, wasted download. A literal href equals the CSS URL in both cases. `<base href="/">` already makes the relative form resolve to the same URL, and the favicon link uses the same style. `crossorigin` is required because font fetches are anonymous CORS requests even on the same origin.
- **Only the display font** is preloaded (FR-014): headings are above the fold on most pages, and the body face has a system fallback close in size. Preloading all six files would add about 70 KB to the critical path.
- **Verification**: a Web test asserts that the preload href equals the resolved CSS URL and that there is exactly one preload; the E2E check and the quickstart confirm in the network log that the file is requested once (SC-008). Chromium also warns in the console when a preload is unused.
- **Alternatives**: `<ResourcePreloader />` (Blazor's component emits preload hints for fingerprinted framework assets, not arbitrary fonts); an HTTP `Link` header (new middleware for one file).

### D6 - No CSP exists, so nothing to loosen; keep fonts same-origin

- **Decision**: No policy change. The fonts are served from the app origin (`font-src 'self'` would allow them), and no third-party origin is added. A Web test fails if any stylesheet declares a font from `http`, `https`, or a protocol-relative URL, or references a file outside the Web project.
- **Why**: `grep` of `src`, `infra`, `scripts`, and `docs` finds no Content-Security-Policy; only `UseHsts` exists. If a CSP is added later, its `font-src` needs `'self'` and nothing else for this feature.
- **Content type**: `UseStaticFiles` serves `.woff2` as `font/woff2` through the default content-type provider, so no `StaticFileOptions` change is needed.
- **Caching**: With `UseStaticFiles` and no fingerprint, fonts are served with `ETag` and `Last-Modified` and revalidate as `304` on repeat visits. A long `Cache-Control` would need fingerprinting or renaming files on every change. The plan leaves caching unchanged (no C# change, FR-024) and records a possible follow-up: a `max-age` for `/fonts` through `StaticFileOptions`, once the font files are treated as immutable.

### D7 - Heading rule, display utility, and weights

- **Decision**: In `base.css`, after the body rule: `h1, h2, h3, .h1, .h2, .h3, .tp-display, .display-1 ... .display-6 { font-family: var(--tp-font-display); }`. Weights, sizes, and line heights stay as Bootstrap and the app set them today. `h4`-`h6`, `.h4`-`.h6`, form controls, buttons, tables, and navigation keep the body family (Bootstrap's reboot already sets `font-family: inherit` on controls, so no extra rule is needed).
- **Why**: FR-012 names `h1`-`h3` and "a display utility class". Bootstrap's `.display-*` classes are the display utilities the app already uses (the Home hero and the 404 and 500 numerals), so they join `.tp-display`, which is the explicit, documented opt-in for new work. Element and class selectors both appear because the app uses `h2` elements with `.h3` and `.h4` classes for visual size.
- **Known consequence**: `<h2 class="h4">` on the error pages matches the element selector and gets the display font; `<h2 class="h3">` on Home and Recent trips matches both. This follows FR-012 literally ("headings `h1`-`h3`") and is acceptable; if a reviewer wants h4-styled h2s in the body face, change the selector to classes only.
- **Weight is not overridden**: Bootstrap's heading weight is 500 and `.display-*` is 300, and neither has a CSS variable, so setting a weight would override a computed Bootstrap property (Principle VIII) and go beyond FR-022 (only the typeface changes). The font-family rule itself is allowed the same way the existing element defaults in `base.css` are: Bootstrap sets no heading `font-family` and exposes no variable for it. If the visual pass finds Bricolage at 500 too light, add a weight to this one rule then (one line, no test pins it).
- **Alternatives**: Set `--bs-heading-font-family` (Bootstrap 5.3.3 does not define it); put the rule in `bootstrap-bridge.css` (that file maps variables only).

### D8 - Tabular numerals depend on the Atkinson build; measure first, then decide

- **Decision**: Keep `.tp-num` and the global `.table th, .table td { font-variant-numeric: tabular-nums }` as they are. In implementation, measure in a browser whether the shipped Atkinson Hyperlegible `woff2` honors `tabular-nums` (render `"1111"` and `"0000"` at the same size and compare widths in Playwright or the console). If the widths differ, add a `--tp-font-numeric` token holding the system stack and apply it to `.tp-num` and `.table td` so digits stay aligned; otherwise add nothing.
- **Why**: I could not inspect the font tables offline (no Node, `woff2` is compressed), and neither the Fontsource metadata nor the spec says whether the original Atkinson Hyperlegible carries `tnum`. The spec already allows "another means" (Assumptions: Fonts). Measuring costs a few minutes and avoids adding a token that may be unnecessary.
- **Risk**: A system-stack fallback for digits in tables looks slightly different from the surrounding text; this is the only visible compromise and applies only if the check fails.

### D9 - License records

- **Decision**: Commit `OFL-Bricolage-Grotesque.txt` and `OFL-Atkinson-Hyperlegible.txt` (the package `LICENSE` files, OFL 1.1 text with the copyright lines) next to the fonts, and list package, version, source URL, size, and SHA-256 in `wwwroot/fonts/ATTRIBUTION.md`. A test fails if a font file has no license file or no attribution row.
- **Why**: OFL 1.1 requires the copyright notice and license to travel with the font files; the existing brand folder already records attribution this way. The files are unmodified Fontsource builds, so no renamed or modified-font conditions apply.

### D10 - Fallback metrics: only if the swap shifts layout

- **Decision**: Ship the faces without metric-override fallback faces first. Measure the layout shift of a font swap on the trip page (SC-007, 0.1 or less). Add a fallback `@font-face` with `size-adjust`, `ascent-override`, and `descent-override` per family only if the measured shift exceeds the budget or a manual 360px check shows a control moving out of tap range.
- **Why**: The offset values cannot be computed without the font tables (no Node, so no `fontaine` or `capsize`), and an unmeasured override can be worse than none. `font-display: swap` with a good system fallback is usually within budget, and the app has few above-the-fold text blocks that reflow.
- **If needed**: derive the values once from the font files with any metrics calculator and record them in the contract and `base.css`; no test pins them.

### D11 - Palette values are verified, no change to the contract

- **Decision**: Use the contract values as written. The recomputation below reproduces every number the spec claims, so nothing is nudged at plan time.
- **Recomputation (2026-12-19, WCAG 2.2 relative luminance, independent PowerShell implementation)**: all 42 pairs (the 40 pairs in `PaletteContrastTests` plus the two added pairs, border-strong and focus on the sunken surface) pass in both themes with no failures; 32 documented role rows parse from the contract; 0 roles fall in the 255-345 degree hue band at 10% saturation or more (checked for both themes; the derived bases `#0B1812`, `#0F1A15`, `#1B2A22` are hue 148-153); success vs primary CIE76 is 13.2 Day and 9.4 Night (threshold 8); the weakest chip text ratio across the 16 swatches is 10.93 Day and 8.46 Night.
- **Margins to watch** are the contract's list: Day border-strong on the sunken surface (3.20), Night border-strong on raised (3.24), Day subtle on surface (4.60), Day success on success-soft (4.61), Day secondary on secondary-soft (4.65).

### D12 - Hue-band test over every non-item hex in `tokens.css`

- **Decision**: Add `PaletteHueTests` (Theme): read `tokens.css`, collect every `#RRGGBB` or `#RRGGBBAA` literal on lines other than the `--tp-item-<name>` swatches (alpha ignored), compute HSL, and fail on any value with saturation at or above 10% and hue from 255 to 345 degrees, naming token and value. Add an HSL helper to the test-only `Wcag` class. A second test proves the scanner flags a known violet sample.
- **Why**: FR-004 and FR-026 want the rule enforced for all non-item color roles. Scanning all literals (not only `light-dark()` roles) also covers scrims, shadows, and hero overlays, and one rule needs no list to maintain. `--tp-item-*` lines are the only exemption, matching the spec.
- **Alternatives**: Scan the contract (does not catch a token that drifts from it); a browser-computed check (needs the app running; the E2E axe scans already cover rendered output).

### D13 - Retained Coastline-era hex values are not "Coastline"

- **Decision**: The legacy-palette test lists only values the contract removed: `#0B5CAD`, `#084A8C`, `#0A4F96`, `#6AB0FF`, `#94C8FF`, `#DDEAF8`, `#14304F`, `#E4572E`, `#FF8A66`, `#A3361A`, `#F8F6F1`, `#EFEBE3`, `#0B1520`, `#0F1C2A`, `#152638`, `#1C3148`, `#10202E`, `#EAF1F8`, `#17726C`, `#5CD1C7`, `#5B2FC2`, `#C9A8FF`, `#08141E`. It must not list the status values the contract keeps.
- **Why**: Status colors keep their 041 values (FR-007). One of them, Night `--tp-on-warning` `#06192B`, is a navy that was introduced with Coastline, and SC-003's "no Coastline hex" check would wrongly fail on it. The contract keeps it (it passes 9.90:1 on the Night warning amber), so the test lists removed values rather than "anything Coastline". Recoloring it to the new forest `#08231A` would be a one-token change if the owner prefers one dark ink for every Night label; it is not required by the spec.

### D14 - The constitution must be amended in this feature

- **Decision**: Amend `.specify/memory/constitution.md` to 1.3.0: Principle IX names the Trailhead identity (pine green, lake blue, marigold decorative accent, warm stone and deep forest neutrals), replaces "the system-UI font stack" with the two self-hosted families and their system fallback, and the radius text matches the new values; the Design System Constraints sentence about fonts is satisfied by this plan's D1-D9. Update the Sync Impact Report.
- **Why**: Principle IX currently says Coastline and "the system-UI font stack", and the constitution requires "explicit plan justification" for new fonts. Shipping Trailhead without the amendment would leave the governing document contradicting the product.
- **User step flagged**: the owner approves the amendment (it is governance, not code).

### D15 - Map tile filter, radius, and focus are value edits

- **Decision**: `--tp-map-tile-filter` Day `sepia(.15) saturate(.9)`; Night unchanged. `--tp-radius-md` `.5rem`, `--tp-radius-lg` `.75rem`. `--tp-focus` per the contract (blue). All through `tokens.css`; `bootstrap-bridge.css` and `base.css`'s focus rules already read the tokens, so no other edit is needed.
- **Why**: Components use `--tp-radius-*` (enforced by `ImportantUsageTests.BorderRadius_UsesTheRadiusScale`), so the radius change flows everywhere; nothing in `src` or `tests` pins `.625rem` or `1rem` radii.
- **Check**: `TripSurfaceStylesTests.MapTileFilter_IsDefinedPerResolvedTheme...` changes its Day regex from `none` to the sepia filter and keeps the "applied only to the tile pane" assertion.

### D16 - Branding: values only, plus one comment

- **Decision**: Redraw nothing. `BrandMark.razor` is unchanged (it already uses `currentColor` and `var(--tp-accent)`); `BrandMark.razor.css` gets a comment fix (coral and blue disc become marigold and green disc). The favicon changes six hex values to the contract's brand-asset table and its `<desc>` changes "blue disc" to "green disc".
- **Why**: FR-019 to FR-021. `BrandAssetColorTests.Favicon_SwitchesBetweenDayAndNightTokenValues` already compares the favicon hex set to `tp-primary`, `tp-on-primary`, and `tp-accent` from `tokens.css`, so the favicon is checked against the live tokens as soon as both change. Day on-primary stays white, so the favicon strokes and the sidebar label stay `#FFFFFF`.

## Open items

1. **Owner approval of the constitution amendment** (D14).
2. **Font acquisition and license confirmation** (D1, D9): the implementer downloads eight files from jsDelivr; if that network path is blocked, a manual download is needed.
3. **Atkinson original versus Next** (D3): default is the original per the spec; the owner can switch.
4. **Heading weight and element-selector scope** (D7): confirm after the first visual pass whether Bricolage at Bootstrap's 500 needs a heavier weight, and whether `<h2 class="h4">` should use the body face.
