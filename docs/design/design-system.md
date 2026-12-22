# Design system

How the Trip Planner UI is themed and how the rules are enforced. The identity is Trailhead. The palette values live in one place: [`specs/046-trailhead-identity/contracts/color-palettes.md`](../../specs/046-trailhead-identity/contracts/color-palettes.md) (it supersedes the 041 Coastline and 035 Atlas contracts). Fonts, shape, the map filter, and asset edits are in [`typography-shape-assets.md`](../../specs/046-trailhead-identity/contracts/typography-shape-assets.md), which also supersedes the 035 font and radius rows. The token contract is [`design-tokens.md`](../../specs/035-design-tokens-theme-engine/contracts/design-tokens.md) in the 035 folder; brand assets and icons are in [`brand-assets.md`](../../specs/041-brand-identity-palette/contracts/brand-assets.md) (the favicon and hero overlay sections are superseded by the 046 contracts).

## Tokens

`src/TripPlanner.Web/wwwroot/css/tokens.css` is the only file that may contain raw colors. Each color role is declared once as `light-dark(day, night)`:

- Roles: `--tp-page`, `--tp-surface*`, `--tp-text`, `--tp-muted`, `--tp-border*`, `--tp-primary*`, `--tp-secondary*`, `--tp-accent*`, and the semantic `--tp-success|warning|danger|info` with `-soft` and `on-*` companions.
- Item colors: `--tp-item-<name>` and the tinted `--tp-item-<name>-chip` for the 16 colors.
- Scales: `--tp-radius-sm|md|lg|pill`, `--tp-space-1..8`, `--tp-shadow-1`, `--tp-shadow-overlay`, `--tp-duration-*`, `--tp-target-min`, `--tp-z-*`, `--tp-text-*`, `--tp-weight-*`, `--tp-font-system|sans|display|mono`.
- `--tp-*-rgb` companions under `[data-bs-theme]` must equal the hex roles; a test enforces it.

## Palettes and modes

Two palettes, Deep Pacific Day and Deep Pacific Night: an open-sea-blue brand with a ridge-green secondary on cool mist (Day) or deep sea (Night), and a sunset-orange accent. The focus ring is blue, so the chrome contains no pink or purple (item swatches are user data colors and are exempt; `PaletteHueTests` enforces it). The saved mode is `light`, `dark`, or `system`:

- `data-theme-mode` on `<html>` holds the chosen mode and sets `color-scheme`; `data-bs-theme` holds the resolved mode for Bootstrap.
- The `tp-theme` cookie stores the choice on the device. Signed-in users choose System, Light or Dark under Profile Settings > Personalization > Appearance; the choice saves to the account immediately (`PUT /api/theme-preference`) and a layout-level `ThemeSync` carries it to every device. System is the default, and visitors follow their device.
- `wwwroot/js/themeMode.js` applies the theme, follows the device in `system` mode, and syncs open tabs.

## Typography

- Display headings (`h1`-`h3`, `.h1`-`.h3`, `.tp-display`, `.display-*`) use Bricolage Grotesque (`--tp-font-display`). Everything else, including `h4`-`h6`, controls, tables, and navigation, uses Atkinson Hyperlegible (`--tp-font-sans`). Both stacks end in the system stack (`--tp-font-system`), so the page works without the font files. Tabular numerals stay on `.tp-num` and table cells.
- Body text takes its zero from Bricolage (the `Trip Planner Zero` face, `U+0030` only, first in `--tp-font-sans`), because Atkinson's slashed zero made dates harder to read.
- Atkinson is shipped at 400 and 700 only: a request for 500 renders regular and 600 renders bold. Headings keep Bootstrap's weight; do not add a weight override.
- Files live in `wwwroot/fonts` (latin and latin-ext, `woff2`), are served from the app's own origin, and use `font-display: swap`. The OFL 1.1 licenses and `ATTRIBUTION.md` with source, size, and SHA-256 sit beside them. Budgets: the preloaded file at most 80 KB, all fonts at most 250 KB.
- Only the display file is preloaded, in `App.razor`, with a literal `href` equal to the URL the stylesheet requests. Do not use `@Assets[...]` for it; a different URL makes the browser download the file twice.
- To add a face: put the file and its license in `wwwroot/fonts`, add an `ATTRIBUTION.md` row and a `@font-face` rule in `base.css` (`font-display: swap`, a `../fonts/` URL), and keep the system stack as the fallback. `TypographyAssetTests` checks the structure.

## Stylesheet order

`bootstrap.min.css`, `leaflet.css`, `tokens.css`, `bootstrap-bridge.css`, `base.css`, `components.css`, `trip-surfaces.css`, `dashboard.css`, `list-pages.css`, `app.css`, then the scoped bundle. A test pins the order.

## Bootstrap rules

- Vendored Bootstrap is never edited. `bootstrap-bridge.css` maps tokens to `--bs-*` and component variables.
- Prefer Bootstrap utilities and components. Use `components.css` only where Bootstrap exposes no variable.
- Badges use `tp-badge-*` instead of `text-bg-*`.
- `!important` is allowed only to beat a vendor `!important`, with a reason comment on the same line.

## Component rules

- Radii come from `--tp-radius-*`; elevation from `--tp-shadow-1` and `--tp-shadow-overlay`. Rings and dividers without blur are fine.
- State is never color alone: validation messages carry an icon, outside-leg timeline items carry an icon and hidden text.
- Interactive targets are at least 44px for primary touch controls and 24px otherwise.
- Motion uses `--tp-duration-*` and only inside `prefers-reduced-motion: no-preference`.
- Legacy aliases (`--tp-brand*`, `--tp-error`, `--tp-selected`, `--tp-secondary-strong`, `--tp-supporting`, `--tp-sky`) are removed and must not return.
- The sunset-orange accent (`--tp-accent`) is decorative only: route lines, the logo, illustration. It never signals state, and accent text uses `--tp-accent-text`. Bootstrap's warning maps to `--tp-warning`, not the accent.
- The focus ring is blue (`--tp-focus`), 2px with a 2px offset, measured at 3:1 or better on the page, raised, and sunken surfaces in both themes.
- Success text and icons sit on raised or success-soft backgrounds; Day success on the sunken surface is 4.47:1. Info is close to the blue primary in hue, so it always carries an icon and text.
- Icons come from `ActionIcon`; emoji are never interface icons (`NoEmojiInUiTests`).
- Brand assets follow the token rule: the sidebar mark is inline SVG using `currentColor` and tokens; the standalone favicon may carry hex only when each value equals a palette value (`BrandAssetColorTests`).

## Feedback and dialogs

- A completed action is confirmed with `IFeedbackService.Show(...)`, rendered by `FeedbackHost` in `MainLayout`. Raise the notice immediately before the return navigation; the host lives in the layout, so it survives `NavigateTo`.
- Success and info notices are `role="status"` and clear after five seconds (paused on hover and focus). Warning and error notices are `role="alert"` and stay until dismissed. Copy names the object: "Leg saved", not "Success".
- Keep an inline message when it sits next to the control that caused it (a field error, the note composer, per-person sharing status). Use a notice for results that appear on another page or after a dialog closes.
- Confirmations use `ConfirmDialog` over `AppDialog` (a native `<dialog>` opened with `showModal`). Native `confirm`, `alert`, `prompt`, and hand-built `.modal d-block` markup are not allowed (`NoBrowserDialogsTests`).
- Confirm buttons name the verb and object ("Delete leg", "Discard draft"). Danger dialogs focus Cancel first and use `role="alertdialog"`; Escape and a backdrop click only cancel.
- Autosaving rows show `Saving…`, `Saved`, or `Couldn't save` with a Retry control in a polite live region; `Saved` clears after five seconds.

## Editing in place

- Legs and items open in `TripEditorPanel`, a right-anchored sheet built on `AppDialog` with `Presentation="Panel"` (36rem from 992px, full height, `--tp-surface-overlay` and `--tp-shadow-overlay`). It reuses `TripLegForm` and `TrackedItemForm` unchanged; the sheet is the card, so panel CSS scopes layout fixes to `.tp-editor-body` only.
- Controls keep their `href` to the full-page entry routes and add `data-tp-edit="item:{id}|leg:{id}|item:new|leg:new"`. `wwwroot/js/tripEditor.js` upgrades plain primary clicks at 992px and wider; modified clicks, narrower screens, and no-script use the full page. The full-page routes stay the deep links and the phone experience.
- State is the `edit` query value on the trip page (`edit=item:{id}`, `leg:new`, `item:new&legId=&startLocal=`). Opening pushes a history entry, so Back closes the panel; Save replaces it. Return URLs never carry `edit`.
- The sheet names itself with its heading (focused on open), traps focus, closes on Escape, and returns focus to the opener, or to the edited element after a save. Closing a dirty form asks through the same leave dialog as the full pages.
- A panel open below 992px (resize, or a shared link on a phone) redirects to the matching full-page form.

## Review cards and bulk actions

- A list of items to review is grouped by readiness (`Ready to add`, `Needs a choice`, `Needs details`) with a count badge in each heading, and every card carries one status sentence with an icon: `success` for ready, `info` when the traveler must choose, `warning` when details are missing. The sentence names the next step and sits on a soft tinted line (see [List pages](#list-pages)); color is never the only signal.
- Card actions are labeled buttons. The visible label is the verb ("Add to itinerary", "Edit", "Discard") and a visually hidden `(title)` suffix puts the item in the accessible name while keeping the visible label inside it. A disabled primary action points at the status sentence with `aria-describedby`.
- Under 576px the card stacks and the actions go full width at the 44px target minimum.
- A bulk action appears only at two or more eligible items, opens a Neutral `ConfirmDialog` that lists each item and its destination, and runs one request at a time with a polite progress line. Failures stay on their cards with the reason, the result is a success notice plus a warning notice when any failed, and nothing is sent once the page is disposed.
- Dates use `MMM d, yyyy, h:mm tt` followed by the short zone name.

## Page actions and navigation

- Page-level actions are labeled buttons, never a row of unlabeled icons. A page has one primary action (filled), at most one menu for creating things (`Add`), and a `More` menu for infrequent or destructive actions. Delete sits last in `More` after a divider and always opens the Danger `ConfirmDialog`. Role decides what renders: no control is shown that the server would refuse.
- Menus use Bootstrap dropdowns with a visible text label and a caret, so they open and close by keyboard without custom script. Items that open the editor panel keep their `href` and `data-tp-edit`; `tripEditor.js` closes the owning dropdown because it stops the click before Bootstrap sees it.
- Under 576px the action row wraps, controls share the width, and every control and menu item is at least 44px high.
- A list that has two views of the same data (My trips, Shared with me) uses a two-link segmented switch in a labeled `nav` with `aria-current="page"` on the current link, the choice in the URL, and filters kept on switch. Do not add a separate page or navigation item for one of the views; keep the old address as a redirect.
- The sidebar groups are named for the traveler's task: Plan, Review, Help, Account. A route family marks one item current for every address under it, including query-string variants. `NavigationCatalog` is the only list of destinations and `RouteFamilies` the only place that maps an address to a family; the sidebar and the bottom bar both read them, and `NoSecondRouteFamilyTests` fails on a second copy.
- Work that only needs one choice happens where it is shown: an unassigned item offers a leg selector and an `Assign` button in place, lists only the legs that can hold it, and names the reason and an `Add a leg` link when none can.

## Bottom navigation

A fixed bottom tab bar (`QuickNav`) serves signed-in users below 768px. Contracts: [`bottom-navigation.md`](../../specs/047-mobile-bottom-nav/contracts/bottom-navigation.md) and [`destinations-and-state.md`](../../specs/047-mobile-bottom-nav/contracts/destinations-and-state.md).

- **Breakpoints.** Below 768px the bar replaces the hamburger. From 768px the sidebar is unchanged: the hamburger and drawer from 768px to 991px, the rail and expanded sidebar from 992px. Visitors never get the bar. Visibility is CSS only (`d-md-none`, the `.sidebar-has-quick-nav` phone rules); no script reads the width to decide it.
- **Tabs.** Trips, Inbox, New Trip, Notifications (with the shared unread badge, capped at `99+`), More, in that order, every label visible. New Trip is the one filled tab and is never marked current (the new-trip page marks Trips). More opens the existing drawer, which lists every sidebar destination; focus returns to More when the drawer closes.
- **Current tab.** At most one tab is marked: `aria-current`, a heavier label, and a top edge, never color alone. Families without a tab (Favorites, Currency converter, FAQ, About, Profile) mark More. `NavigationParityTests` drives one address table through the sidebar and the bar and fails if they disagree.
- **Landmarks.** The bar is `nav` "Quick navigation", placed after `<main>`; the sidebar is "Primary navigation"; the open drawer is the dialog "Main navigation". At most one navigation is exposed in any state: `display: none` (bar from 768px), `visibility: hidden` (closed sidebar below 768px; bar under the chat panel or while a text field has focus), `inert` (bar while the drawer is open).
- **Keyboard and text entry.** Tabs are 44px targets. While a text field, text area, or editable region has focus below 768px the bar is hidden (CSS `:has()`), so the on-screen keyboard is not covered; its reserved space does not change, so nothing moves.
- **Layers.** `--tp-z-topbar` < `--tp-z-sidebar` < `--tp-z-bottom-nav` (1010) < `--tp-z-banner` (1020, the error banner) < chat button (1040) and panel (1045) < `--tp-z-drawer` < `--tp-z-toast`; native dialogs use the top layer.
- **Space.** `--tp-bottom-nav-height` defaults to 4rem plus the safe-area inset and is replaced by the measured height (`quickNavigation.js`, a `ResizeObserver`) when labels wrap at large text. Everything reads `--tp-bottom-nav-offset`, the same value gated to "bar present below 768px": content bottom padding, the lifted chat button, and the notice host. Use the offset for any new fixed element at the bottom of the screen.
- **Safe area.** The bar pads its bottom and sides with `env(safe-area-inset-*)`. The viewport meta is not `viewport-fit=cover`, so the inset is zero in an ordinary browser tab; adding `viewport-fit=cover` changes the whole shell and is a separate decision.
- **Conditions.** `d-print-none` removes the bar from print. Under forced colors the bar keeps a `CanvasText` edge, the marked tab a 3px `Highlight` edge, and the filled tab and badge a `ButtonText` border. Transitions run only under `prefers-reduced-motion: no-preference`. Day and Night use the same structure; the contrast pair `--tp-primary` on `--tp-surface` (3:1, the marked-tab edge) is in `PaletteContrastTests`.

## Dashboard (Home)

Home answers "what is my next trip and what needs me?" for a signed-in traveler and is a short hero for a visitor. Contracts: [`dashboard-ui.md`](../../specs/048-dashboard-now/contracts/dashboard-ui.md) (markup, hooks, behaviors) and [`dashboard-summary-api.md`](../../specs/048-dashboard-now/contracts/dashboard-summary-api.md) (the one endpoint behind it). All rules live in `wwwroot/css/dashboard.css`, prefixed `dash-`; there is no scoped CSS file.

- **Page.** Signed in: the "Home" page heading, then the Now card, the Needs attention strip, and the "Your trips" rail, in that order. Visitor: the hero (one `h1`, one sentence, "Sign in", "See how it works") and the three value cards. Visitors never render the dashboard, so no dashboard request is made. The visitor page has no header band, so the hero carries its own top margin (clearing the fixed hamburger below 992px). The photo hero, the planning tips, the transport cues, and `RecentTripsList` are gone, with the `--tp-hero-*`, `--tp-on-image*`, and `--tp-shadow-hero` tokens.
- **Now card.** One trip: the one in progress, else the next upcoming, else none (then a "Plan a trip" prompt). It shows the name as a link, a status line, up to three next-up items in the item's own local time and zone, and "Open trip". The status line is real text: `N days to go`, `Starts tomorrow`, `Day D of N`, or `Day N of N · Ends today`. Only an in-progress trip has a progress bar.
- **Time rule.** A trip's reference zone is the earliest stay leg's start zone, else the earliest travel leg's arrival zone, else the earliest item's start zone, else the traveler's profile zone, else UTC. "Today" is the server's UTC instant (the injected clock) in that zone; the device zone is never used. Trip dates are date-only values.
- **Strip.** Drafts to review and items needing a leg, each one link at least 44px high; counts of 100 or more read `99+`; with nothing to do and at least one trip it reads "All caught up". With two rows it starts collapsed below 768px and expanded from 768px (a disclosure button with `aria-expanded`); one row is always visible.
- **Rail.** Below 768px "Your trips" is one sideways-scrolling row with scroll snapping and the next card peeking in; it is a labelled, focusable region and the page never scrolls sideways. From 768px it is a grid, two columns, then three from 992px. "All trips" sits outside the rail and is always shown when there is a trip.
- **Ridge line.** The hero cards (the Now card, the visitor hero, and `BrandSurface` on About and FAQ) share one decorative treatment, defined in `components.css`: a mountain silhouette (`img/brand/ridge-line.svg`, used as a mask on `::before`) filled with 12% `--tp-primary` over `--tp-surface-raised`, behind the content. Forced colors drop it and keep a `CanvasText` border. Other surfaces (strip, error, rail cards) are plain raised surfaces.
- **Accent.** `--tp-accent` appears once in the sheet, as the progress fill. It is never used for a state, a link, or a button.
- **Space and layers.** Nothing on the page is `fixed` or `sticky` and it adds no z-index. Bottom space for the 047 bar is inherited from `.app-content` (`--tp-bottom-nav-offset`); any new fixed element at the bottom of the screen must use that offset.
- **Loading and error.** One request is made after the first interactive render (never from `OnInitialized`, because the page prerenders). Until it returns the page shows a skeleton in the shape of the three areas (shapes hidden from assistive technology, one polite status "Loading your dashboard"). A failure shows one fixed message, never the exception text, with a Retry button that is disabled while in flight; a successful retry moves focus to the Now heading. An expired session is handed to `IApiChallengeHandler` and shows no error. Leaving the page cancels the request.
- **Conditions.** Targets are 44px. Transitions run only under `prefers-reduced-motion: no-preference`; there is no animation. Under reduced motion the rail does not smooth-scroll. `DashboardStylesTests` pins the tokens-only rule, the accent rule, the contrast pairs, the breakpoints, and the forced-colors and reduced-motion conditions.

## Trip surfaces

The trip page sections, the Trips list, and the map share one look. Contracts: [`trip-surfaces.md`](../../specs/049-trip-surfaces-trailhead/contracts/trip-surfaces.md) and [`contrast-evidence.md`](../../specs/049-trip-surfaces-trailhead/contracts/contrast-evidence.md). The rules live in `trip-surfaces.css` (plus `app.css` for the timeline geometry variables); no token was added.

- **Itinerary table.** A real table from 768px: sentence-case semibold header, soft dividers, airy cells, tabular numerals on Start, End, and Cost, no zebra stripes, and a hover and focus-within fill from `--tp-hover`. The column shares sum to 100% (22, 18, 15, 15, 17, 13) and the table is at least 43rem wide, so a tablet scrolls inside its named region rather than squeezing the columns. Rules are scoped to `.tp-itinerary-grouped`, so the print layout is unchanged.
- **Stacked cards below 768px.** Each row becomes a card (`@media screen`, so print is unaffected). The column headers stay in the accessibility tree and each cell shows its own caption from `data-label`. The caption is declared twice, `content: attr(data-label)` and then `content: attr(data-label) / ""`: browsers that understand the second form give it empty alternative text, so the header is the only announcement; older browsers read the caption twice (the known cost). An empty cell stays in the tree with `display: block` and no padding (`display: none` would drop it and shift the cells after it). Targets are 44px.
- **Timeline.** Chips have a 1px `--tp-muted` border (3:1 against the lane and the leg band in both themes; the fill alone is not enough). Hover and focus switch the border to `--tp-text` and draw the focus ring inside the chip (a negative offset), so the scroll frame cannot clip it. The label column is 168px on phones and 220px on wider screens, set by `--ttl-label-w` in CSS only; the track geometry (chip `left`, `width`, `top`, the day width) is untouched. Day lines are stronger than hour lines. A `Today` pill (shape and text, `aria-current="date"` on the day) appears only on today's header and shares the date check with the Today shortcut; it is `d-print-none`.
- **Map.** The frame is `1px solid var(--tp-border)`, `--tp-radius-md`, `overflow: hidden`, and `.leaflet-container` has `isolation: isolate`, so Leaflet's panes stay below the header, menus, and the bottom bar. Heights fit the screen (phone and desktop values read `--tp-bottom-nav-offset`). Zoom controls, the popup close button, and the popup link are 44px on phones. The marker is a token-drawn pin in a 44px `L.divIcon` anchored at its tip, with the accessible name set when Leaflet adds it. The Night tile filter stays on the tile pane only. Space on a marker is not handled (Enter and click open the popup, as before).
- **Overview.** `EntryPageHeading` takes `WrapTitle`, which lets a long title wrap to two lines at the same size as every other page heading (the default heading is one clipped line), so the header band matches the other pages. Dates and two count chips ("12 legs", "240 items", secondary roles) sit under the title and are `d-print-none`; the current tab has an inset primary edge as well as its color; card headings use the display font and card padding is airy. The accent is not used on this page.
- **Trips list.** The scope switch wraps and shrinks to 44px targets at 320px, and badges wrap inside the card. The grid, filter fields, and pager are described under [List pages](#list-pages).
- **Conditions.** Every new surface has a `forced-colors: active` rule with system colors only (`CanvasText`, `Highlight`, `HighlightText`); the new styles add no transition, so reduced motion has nothing to turn off; print drops the Today pill, the count chips, and the stacked-card rules.

## Page header

`EntryPageHeading` is inline page content, not a bar: the breadcrumb (from 768px) or a single back link to the parent page (below 768px), then the icon and a 24px display-face title that clamps at two lines, then an optional greeting or subtitle. It has no fill or border and scrolls away with the page.

- **Strip.** Once the heading has left the screen a 44px strip (`--app-strip-height`, set on `.app-shell`) slides in at the top: the small title, the back link on a phone, and the ancestor trail (or the greeting) on desktop. It is the first block of the content and `position: sticky` on `--tp-z-topbar`, and a negative bottom margin takes its height back so it adds no space. It is a decorative cue: `aria-hidden`, and its links are `tabindex="-1"` because the heading holds the same ones. `wwwroot/js/headerStrip.js` sets `data-header-strip="on"` on `<html>` from one scroll listener; the CSS does the rest, so it survives enhanced navigation. Reduced motion removes the slide; print hides the strip; forced colors use `Canvas` and `CanvasText`.
- **Color.** The strip fill is a tint of the primary over the raised surface (7% in Day, 18% in Night) so it never matches the sidebar (`--tp-surface`).
- **Offsets.** Anything else that sticks to the top of the page from 768px sits under the strip with `top: var(--app-strip-height)`, as the Favorites toolbar does. `html` carries `scroll-padding-top` so a focused element is not hidden behind it.
- **Phone.** The hamburger is hidden below 768px, so the heading starts at the content gutter; from 768px to 991px it keeps 3.75rem of room for the fixed hamburger.

## List pages

The Trips list, Favorites, Inbox drafts, and Inbox history share one look. Contract: [`list-pages.md`](../../specs/050-list-pages-trailhead/contracts/list-pages.md). The rules live in `wwwroot/css/list-pages.css` (every top-level rule inside `@media screen`, so print is unchanged), plus layout-only rules in `TripsIndex.razor.css`, `Favorites.razor.css`, and `DraftReviewCard.razor.css`. No token, route, query value, request, or focus stop was added. The page header is the shared inline heading described under [Page header](#page-header).

- **Page frame.** The page header and toolbars sit on the page background. The old outer card frame of Favorites, Drafts, and History is flattened, so no card sits inside a card: the raised surfaces are the Trips cards, the draft cards, the table region (from 768px), and the stacked row cards (below it). Spacing uses `--tp-space-*` only; gaps inside card grids are `--tp-space-3`.
- **Trips grid.** One, two, and three columns at the dashboard's breakpoints (`col-md-6 col-lg-4`, unchanged), a `--tp-space-3` gap both ways, equal card heights per row, a two-line name clamp with the full name in `title`, and tabular dates. The search, date fields, and pager links are 44px; from 992px the date columns are at least 8.5rem so a date value is never clipped. The disabled pager link is dashed as well as dimmer.
- **Airy table (from 768px).** Favorites and History are real tables with auto layout and wrapping, so they never scroll inside their region at 100% or 200% text. Header 14px semibold on `--tp-surface`, `--tp-space-3` cell padding, soft dividers, no zebra stripes (the Bootstrap striped class stays but its fill is transparent), a `--tp-hover` fill on hover and `:focus-within`, and `--tp-primary-soft` for a selected row. Rows are about 50px because the name link, address, and checkbox label are small inline links at the 24px target (owner decision); the stacked state uses 44px checkboxes and 32px name and address targets.
- **Stacked cards (below 768px).** Each Favorites or History row becomes a card (`@media screen and (max-width: 767.98px)`, the same query as the trip itinerary). The table elements keep explicit `role` attributes, so the table semantics survive `display: block`. The column headers are visually clipped (never `display: none`), cells show their own caption from `data-label` declared twice (`content: attr(data-label)` then `content: attr(data-label) / ""`, whose empty alternative text keeps a caption from being read on top of the column header; Firefox before 128 and Safari before 17.4 read it twice, the known cost), and an empty cell stays in the tree with no padding and no caption so later cells do not shift. The first cell of a History card is the subject, in the display face, with no caption. Favorites shows a visible "Select all" span (`aria-hidden`, because the input's `aria-label` already names it) beside a 44px label; from 768px that span is `display: none`. A Favorites card has the checkbox alone in the top-left corner (a 44px label), the name below it (tucked 8px under the checkbox box, whose empty padding is the only overlap), the address directly under the name, and City and Country on one muted line with no visible captions (the column headers still name the cells). The name and address are 32px targets (owner decision, still above the 24px WCAG 2.5.8 minimum) with the name text at the bottom of its box and the address text at the top, so they read as one block; Re-process and the checkboxes stay 44px.
- **State pattern.** `tp-list-state` is the one loading, empty, no-match, load-failure, and filter-error surface: a raised, bordered, `--tp-radius-lg` block with a decorative `ActionIcon` (`info`, `warning`, `refresh`, or `favorite`; `d-print-none`), `--tp-info` or `--tp-warning` for the icon, existing copy and roles unchanged. A button in it is 44px, a plain link is 24px.
- **Draft cards.** The draft cards are the only raised surfaces on the Drafts page. Group headings are 18px semibold in the display face with a pill count. Each card's status sentence is a soft tinted line (`--tp-success-soft`, `--tp-info-soft`, `--tp-warning-soft` with the matching ink, icon and text, `role="status"`), the leg chooser is 44px, a disabled Add keeps a visible border and muted text, and the actions sit beside the details from 576px and full width beneath them below it (`flex-wrap`, details basis 14rem).
- **Favorites toolbar.** The search, New, Delete, and tabs are 44px; the current tab has a 3px inset primary edge as well as its weight. From 768px the toolbar is sticky at `top: 0` on `--tp-z-sticky` (900, below the top bar, sidebar, bottom bar, banner, drawer, and toast layers) with the page background; from 768px to 991.98px it starts 3.75rem in to clear the fixed hamburger. Below 768px it scrolls with the page.
- **`!important`.** One, in `list-pages.css`, for the Drafts card body (`padding: 0 !important; /* beats Bootstrap's !important .p-3 utility */`). `ListPagesStylesTests` requires the same-line reason.
- **Conditions.** Every new surface has a `forced-colors: active` rule with system colors only (a `CanvasText` boundary, a 3px `Highlight` edge on the current tab); nothing is animated; no page scrolls sideways at 320px or 200% text; print drops the new icons and the "Select all" span and keeps the table layout. `ListPagesStylesTests`, `ListPagesContrastTests`, and the markup tests pin these; the browser cases are in `ListPagesHarnessTests` and `ListPagesFlowTests`, with the 20 axe scans (the four pages and the Shared Trips scope at 360px and 1280px in both themes).

## Re-tuning a palette

1. Change the value in `tokens.css` (and the matching `--tp-*-rgb` companion if it has one).
2. Update the 046 `color-palettes.md` with the new hex and contrast ratio.
3. Run `dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"`. The contrast, document-sync, and bridge tests name any pair that now fails.

## Verification

Static checks (also run on every pull request by `.github/workflows/ui-quality.yml`):

```powershell
dotnet test tests/TripPlanner.Web.Tests --filter "FullyQualifiedName~Theme"
```

These cover raw colors, contrast, palette document sync, the pink and purple hue band (`PaletteHueTests`), the font files, `@font-face` rules, and preload (`TypographyAssetTests`), the Bootstrap bridge, `!important`, retired aliases, and the radius and shadow scales.

Browser checks (axe scans in both themes at 1280px and 360px, reduced motion, forced colors, 320px reflow, target size, keyboard navigation toggle):

```powershell
# one-time
pwsh tests/TripPlanner.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
# with the app running (Aspire AppHost or the Web project)
$env:TRIPPLANNER_E2E_BASEURL = "https://localhost:7203"
dotnet test tests/TripPlanner.E2E.Tests --filter "FullyQualifiedName~AccessibilityScanTests|FullyQualifiedName~ConditionEmulationTests"
```

Without `TRIPPLANNER_E2E_BASEURL` these tests report as skipped. They are not run in CI yet, so a green pull request does not prove the browser checks pass.

Signed-in screens (Trips, New trip, Profile, Notifications, Favorites, Inbox) are listed in `KeyScreens` and scanned at 360px and 1280px in both themes when `TRIPPLANNER_E2E_STORAGESTATE` and `TRIPPLANNER_E2E_TRIP_ID` are set (`SignedInKeyScreen_HasNoSeriousOrCriticalViolations`); without them those cases are skipped. The bottom bar's own browser checks are in `BottomNavigationTests`.

Accessibility exceptions live in `tests/TripPlanner.E2E.Tests/Infrastructure/AccessibilityExclusions.cs`, each with a reason; today only Leaflet-owned DOM is excluded.
