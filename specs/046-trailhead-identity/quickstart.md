# Quickstart: Trailhead Brand Identity

Validation guide for the finished feature. Start the app with the Aspire AppHost (`dotnet run --project src/TripPlanner.AppHost` or the `watch (Aspire hot reload)` task) or the Web project. Contracts: [`color-palettes.md`](contracts/color-palettes.md) and [`typography-shape-assets.md`](contracts/typography-shape-assets.md).

## 0. Prerequisites

- .NET SDK from `global.json`; no Node, npm, or new tool is needed.
- To add the font files, network access to `cdn.jsdelivr.net` (the file URLs and pinned versions are in the typography contract section 2). `registry.npmjs.org` is not needed and was unreachable from the planning machine.
- For the opt-in browser tests: `pwsh tests/TripPlanner.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium` once, and the app running.

## 1. Add the font files (one time)

1. Create `src/TripPlanner.Web/wwwroot/fonts/`.
2. Download each `woff2` and each `LICENSE` from the contract's URLs with `Invoke-WebRequest -OutFile`; save the licenses as `OFL-Bricolage-Grotesque.txt` and `OFL-Atkinson-Hyperlegible.txt`.
3. Check each byte count against the contract table, record the SHA-256 (`Get-FileHash`) in `wwwroot/fonts/ATTRIBUTION.md`, and confirm the preloaded file is 80 KB or less and the folder total is 250 KB or less.

## 2. Automated checks

```powershell
dotnet build TripPlanner.slnx
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"
dotnet test tests/TripPlanner.Web.Tests
```

Expected: all green. The Theme run covers palette sync (reads the 046 contract), contrast (42 pairs, both themes), the pink-to-purple hue band, RGB-companion parity, brand-asset colors, raw colors, radius and shadow scales, the map filter, and the font checks. The full Web.Tests run confirms no component test depends on a Coastline value. The other test projects (`TripPlanner.Api.Tests`, `TripPlanner.Database.Tests`, `tests/deployment`) are not touched by this feature; run them only if the branch carries other changes.

Browser checks (opt-in; skipped without the base URL):

```powershell
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~AccessibilityScanTests|FullyQualifiedName~ConditionEmulationTests|FullyQualifiedName~ShellAccessibilityTests|FullyQualifiedName~SidebarChromeRegressionTests|FullyQualifiedName~FontLoadingTests"
```

Expected: axe scans pass in both themes at 1280px and 360px with no new exclusions; the shell focus-ring test measures at least 3:1 in both themes; the primary-button label is white in Day and `rgb(8, 35, 26)` in Night; fonts are same-origin and the display font is fetched once.

## 3. Contrast measurement

1. `PaletteContrastTests` is the recorded measurement: every pair in the contract's section 2 tables (text 4.5:1, UI and focus 3:1) in both themes.
2. At planning time the same pairs were recomputed independently from the contract hex values: 42 of 42 pass in both themes, 0 roles fall in the pink-to-purple band, success versus primary is 13.2 Day and 9.4 Night (CIE76, threshold 8), and the weakest item-chip text ratio is 10.93 Day and 8.46 Night.
3. If a value is nudged during implementation, re-run step 1, update the contract table and its ratio in the same change, and recompute the success-versus-primary difference with any CIE76 calculator.
4. Text over the hero photo: open Home at 360px and 1280px in both themes; the white headline and lead copy stay readable over the brightest part of the photo (4.5:1 or better), including after the overlay retint.

## 4. Visual pass: Day and Night at 360px, 768px, and 1280px

For each width, in Light and then Dark (Profile Settings > Appearance), open Home, Trips, one trip with legs and items (overview, table, timeline, and map views), and the Inbox. Signed-in pages need a signed-in session.

1. Day: warm stone page, white cards, deep-forest text, pine-green primary buttons with white labels, lake-blue secondary tags. Night: deep-forest page, lighter-forest cards, mint primary buttons with dark labels.
2. No interface element is pink, purple, sea blue, or coral. Item swatches and their chips keep their stored colors, including purple, pink, indigo, and magenta.
3. Marigold appears only in the route line, the sidebar mark's destination dot, the favicon, and illustration; never on an error, warning, selected row, or unread badge.
4. Headings (`h1`-`h3`, the Home hero headline, the 404 and 500 numerals) use Bricolage Grotesque; body, controls, tables, and navigation use Atkinson Hyperlegible; radii read slightly tighter on buttons, inputs, and cards.
5. Success banners and badges next to pine-green buttons still read as success by their icon and text at 360px. If one reads as a primary action, apply the contract's teal-shift rule for success (section 3 of the color contract).
6. The map: Day tiles carry a faint warm tint; Night tiles look the same as before.
7. Check the browser tab icon and the sidebar mark in both themes; both show the green disc with the marigold dot. The address-bar color follows the page color when the theme changes.
8. Timeline, table, adding and assigning items, adjusting legs, date navigation, printing, and sharing behave exactly as before. Print preview looks the same as before (light, ink-friendly).

## 5. Fonts: slow, blocked, and same-origin

In DevTools (Chromium), on a trip page and the Trips list:

1. **Same origin, one preload**: Network tab, filter `Font`. Every request is to the app origin; the display `woff2` appears once (no second request, no "preloaded but not used" console warning); no request goes to Google or any other host. Only the display file has the `Preload` initiator.
2. **Throttled**: set `Slow 4G`, hard reload. Text is visible immediately in the system font and swaps when the files arrive; there is no blank text period.
3. **Blocked**: block request URL pattern `*.woff2` and reload. Text renders in the system font; at 360px, 768px, and 1280px there is no horizontal scroll and no clipped or overlapping control on the trip page, Trips list, and Inbox.
4. **Layout shift**: Performance panel with the network throttled; the trip page's cumulative layout shift from the font swap is 0.1 or less. If not, add the metric-override fallback faces described in research D10.
5. **Tabular numerals**: in the console, compare the rendered width of `1111` and `0000` in a `.tp-num` element and a table cell. Equal widths mean the Atkinson build honors `tabular-nums`; unequal widths mean adding `--tp-font-numeric` as described in research D8. Dates, times, and money in the table, timeline, and expenses stay column-aligned either way.
6. **Rare characters**: a place name with a character outside Latin and Latin Extended (for example Greek or Cyrillic) renders in the system font without breaking the layout.

## 6. Accessibility conditions

1. **Keyboard**: tab through the sidebar, a form, the trip table, and a dialog in Day and Night. Each focused control shows a 2px blue ring with a 2px offset that stands out from the pine-green primary; the shell focus test measures at least 3:1.
2. **Forced colors** (DevTools rendering emulation or Windows contrast themes): text, borders, focus, icons, and the brand mark stay visible; the focus ring uses the system color.
3. **Reduced motion**: no transition or animation longer than 1 ms (the existing condition test).
4. **System mode**: set Theme to System and switch the operating system between light and dark; the app switches without a reload and without a flash of the wrong palette on first paint. A saved Light, Dark, or System choice from before the release is unchanged.

## 7. Re-tune check

Lower `--tp-muted` Day in `tokens.css` until it drops below 4.5:1 on the page: `PaletteContrastTests` names the failing pair. Change a primary hex without its `--tp-primary-rgb` companion: the parity test fails. Change a token without updating the contract: the document-sync test fails. Add a violet value to a non-item token: `PaletteHueTests` names it. Revert each change.

## 8. Cleanup and handoff

- Confirm `git status` shows no stray font downloads outside `wwwroot/fonts/` and no changes to `docs/design/direction-previews.html` beyond what the owner intends (it is an untracked scratch file and is not part of this feature).
- Confirm no Coastline value remains (`#0B5CAD`, `#6AB0FF`, `#E4572E`, `#FF8A66`, `#5B2FC2`, `#C9A8FF`, `#F8F6F1`, `#0B1520`) outside the superseded 041 contracts (color palettes and brand assets, each carrying a pointer to 046) and the historical Option C section of `palette-options.md`.
