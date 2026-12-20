# Contract: Dashboard UI (components, markup, CSS hooks, tokens, landmarks, breakpoints)

**Feature**: `048-dashboard-now` | Companion to [`dashboard-summary-api.md`](dashboard-summary-api.md). This file records what Home looks like in the DOM and CSS. `Home.razor`, the `Components/Dashboard` components, `wwwroot/css/dashboard.css`, and `wwwroot/js/dashboard.js` MUST mirror it; the tests in `plan.md` fail when they disagree. Decisions and alternatives are in [`research.md`](../research.md) D13 to D20.

## 1. Page composition

`Components/Pages/Home.razor` (`@page "/"`, `@rendermode InteractiveServer`, `<PageTitle>Trip Planner</PageTitle>`), thin:

```text
<AuthorizeView>
  <Authorized>
    <EntryPageHeading Title="Home" Icon="home" />        h1 "Home" (the page's only level-one heading)
    <DashboardView />                                     owns the one request and every state
  </Authorized>
  <NotAuthorized>
    <VisitorHero />                                       the h1 is the hero headline; no EntryPageHeading
    value cards (existing markup and copy, unchanged)
  </NotAuthorized>
</AuthorizeView>
```

- Signed in: no hero, no planning tips, no value cards, no transport cues. Visitors: no dashboard component is rendered, `IDashboardApiClient` is never resolved, and no signed-in destination is offered.
- The planning-tip cards are gone for everyone.

## 2. Components

| Component | Parameters | Renders | Test file |
|---|---|---|---|
| `DashboardView` | none; injects `IDashboardApiClient` and `IJSRuntime` | Loading, Failed, Loaded (below); owns the call, retry, focus, and the width probe | `DashboardViewStateTests` |
| `DashboardSkeleton` | none | The loading placeholder | `DashboardViewStateTests` |
| `DashboardError` | `Retrying`, `OnRetry` | The failure message and Retry | `DashboardViewStateTests` |
| `NextTripCard` | `Trip` (`DashboardNowTrip`) | The Now card: status, progress, next-up list, actions | `NextTripCardTests` |
| `NowEmptyCard` | `Kind` (`NoTrips` or `NoUpcoming`) | The prompt when there is no Now trip | `NextTripCardTests` |
| `NeedsAttentionStrip` | `Attention`, `HasTrips`, `InitiallyExpanded` | The rows, the collapse, or "All caught up" | `NeedsAttentionStripTests` |
| `TripsRail` | `Trips` (`TripSummary[]`) | The "Your trips" section | `TripsRailTests` |
| `VisitorHero` | none | The visitor hero | `VisitorHomeTests` |
| `TripCard` (existing) | adds optional `HeadingId`; `ShowAccess` is set by the rail | The card link | existing `TripCard` tests stay green |
| `DashboardFormatting` (static, `Features/Dashboard`) | n/a | Status text, count text, `FormatWhen`, link builders | `DashboardFormattingTests` |

## 3. States and order

Signed-in content order (FR-001): `h1 Home`, first area, Needs attention, Your trips.

| State | First area | Attention | Trips |
|---|---|---|---|
| Loading | `DashboardSkeleton` | (in skeleton) | (in skeleton) |
| Failed | `DashboardError` only | none | none |
| Loaded, Now trip in progress | `NextTripCard` (phase `in-progress`) | rows or caught up | rail if `otherTrips` |
| Loaded, Now trip upcoming | `NextTripCard` (phase `upcoming`) | same | same |
| Loaded, no trips at all | `NowEmptyCard NoTrips` | draft row if drafts, else nothing | none |
| Loaded, trips but none in progress or upcoming | `NowEmptyCard NoUpcoming` | rows or caught up | rail of the most recently ended trips |

## 4. Markup

### 4.1 Skeleton (FR-029)

```html
<div class="dash dash-skeleton" data-testid="dash-skeleton">
  <p class="visually-hidden" role="status">Loading your dashboard</p>
  <div class="dash-skel dash-skel-now" aria-hidden="true"> <span class="dash-skel-bar">... </div>
  <div class="dash-skel dash-skel-strip" aria-hidden="true">...</div>
  <div class="dash-skel dash-skel-trips" aria-hidden="true">...</div>
</div>
```

The shape blocks are `aria-hidden`, static (no animation), and sized with `min-block-size` tokens equal to the real cards' minimums so content arriving does not move the layout. The only live region in the loading state is the polite status.

### 4.2 Error (FR-030)

```html
<div class="dash dash-failed" data-testid="dash-error">
  <div class="dash-error" role="alert">
    <span class="dash-error-icon" aria-hidden="true"><ActionIcon Name="warning" /></span>
    <p class="dash-error-text">We couldn't load your dashboard. Please try again.</p>
  </div>
  <button type="button" class="btn btn-primary dash-retry" disabled?>Retry</button>
  <p class="visually-hidden" role="status">Loading your dashboard</p>     <!-- present only while retrying -->
</div>
```

The message is fixed text. It never contains an exception message, SQL, host, path, or status code. Retry is at least 44px, `disabled` while a request is in flight. After a successful retry focus moves to `#dash-now-heading`.

### 4.3 Now card (FR-011 to FR-018, FR-042 to FR-045)

```html
<section class="dash-now" data-phase="in-progress|upcoming" aria-labelledby="dash-now-heading">
  <h2 id="dash-now-heading" class="dash-now-eyebrow" tabindex="-1">Happening now | Coming up</h2>
  <h3 class="dash-now-name"><a href="/trips/{id}">Trip name</a></h3>                    <!-- plain text, two-line clamp -->
  <p class="dash-status">Day 3 of 8</p>                                                 <!-- real text; FR-012 table -->
  <div class="dash-progress" role="progressbar" aria-label="Trip progress"
       aria-valuemin="0" aria-valuemax="8" aria-valuenow="3" aria-valuetext="Day 3 of 8"
       style="--dash-progress: 37.5%"><span class="dash-progress-fill"></span></div>    <!-- in progress only -->
  <ol class="dash-nextup" aria-label="Next up">
    <li class="dash-nextup-item">
      <span class="dash-nextup-icon" aria-hidden="true"> TrackedItemIcon or ActionIcon </span>
      <div class="dash-nextup-body">
        <p class="dash-nextup-title">Title</p>                                          <!-- two-line clamp -->
        <p class="dash-nextup-meta"><span class="dash-nextup-type">Flight</span>
           <time datetime="2027-03-14T13:25">Mar 14, 2027, 1:25 PM EDT</time></p>
      </div>
    </li>
  </ol>
  <p class="dash-empty">Nothing planned yet | Nothing else planned</p>                  <!-- instead of the list -->
  <div class="dash-now-actions">
    <a class="btn btn-primary dash-open" href="/trips/{id}">Open trip<span class="visually-hidden"> Trip name</span></a>
    <a class="btn btn-outline-primary dash-add" href="{ItemCreate}">Add the first item | Add an item</a>   <!-- owner or collaborator, empty states only -->
  </div>
</section>
```

- The `h2` text is "Happening now" in progress and "Coming up" upcoming; no brand-term words (research D19). The trip name is the `h3` (level three) and a link; "Open trip" is the primary action; both open `EntryPageUrls.TripDetails(tripId)`.
- **Status line** is real text from `DashboardFormatting.StatusText` (the table in `data-model.md` 4.2). An upcoming card has **no** `dash-progress` element at all. `aria-valuetext` equals the status text; `aria-valuenow` is today's day number; `aria-valuemax` is the day count.
- **Next-up** is an ordered list of at most three; each `time` shows `MMM d, yyyy, h:mm tt` (invariant culture) in the item's own zone followed by the short zone name from `TripPrintFormatting.GetShortZoneName`, and **omits the zone name** when `TimezoneOptions.FindTimeZone(zoneId)` is null (FR-015); a local time in a skipped or repeated DST hour renders as stored and never throws. The type label is "Event", "Reservation", "Activity", "Reminder" or the mode ("Flight", "Train", "Bus", "Boat", "Car"); the glyph is `TrackedItemIcon` for items and the mode's `ActionIcon` for travel legs, decorative.
- **Empty states**: `plannedItemCount == 0` shows "Nothing planned yet" and the add link ("Add the first item"); `plannedItemCount > 0` with an empty list shows "Nothing else planned" and "Add an item". The add link is `EntryPageUrls.ItemCreate(tripId, returnUrl: "/")` and is rendered only when `canAddItems`. "Open trip" is always present.
- The card's width is the content column; it never uses a fixed pixel height.

### 4.4 No Now trip (FR-017)

```html
<section class="dash-now dash-now-empty" data-kind="no-trips|no-upcoming" aria-labelledby="dash-now-heading">
  <h2 id="dash-now-heading" class="dash-now-eyebrow" tabindex="-1">Plan a trip | Nothing coming up</h2>
  <p class="dash-empty-lead">Start with dates and a name ... | You don't have a trip coming up. ...</p>
  <a class="btn btn-primary dash-plan" href="{TripCreate("/")}">Plan a trip</a>
</section>
```

"Plan a trip" is the one primary action in both prompts and opens new-trip entry.

### 4.5 Needs attention (FR-019 to FR-022, FR-044)

```html
<section class="dash-attention" data-rows="2" aria-labelledby="dash-attention-heading">
  <h2 id="dash-attention-heading">Needs attention</h2>
  <button type="button" class="dash-attention-toggle" aria-expanded="false" aria-controls="dash-attention-rows">
    <span>3 drafts to review · 2 items need a leg</span><ActionIcon Name="chevron-down" />
  </button>                                                         <!-- only with two rows -->
  <ul id="dash-attention-rows" class="dash-attention-rows" hidden>  <!-- hidden attribute while collapsed -->
    <li><a class="dash-attention-row" href="/inbox/drafts"><span class="dash-attention-icon" aria-hidden="true"><ActionIcon Name="draft" /></span>
          <span class="dash-attention-text">3 drafts to review</span></a></li>
    <li><a class="dash-attention-row" href="/trips/{id}#unassigned-items"><span class="dash-attention-icon" aria-hidden="true"><ActionIcon Name="leg" /></span>
          <span class="dash-attention-text">2 items need a leg in 2 trips</span></a></li>
  </ul>
</section>
```

- Rows appear only for non-zero counts, drafts first. A single row has no toggle and is always visible. With two rows the default is collapsed below 768px and expanded from 768px (the one-time `isWideViewport()` probe, research D15), and the user's toggle persists for the page's life. Each row is one link of at least 44px; the count is text beside an icon.
- Row link names are the visible text (counts included). The toggle's name is its visible summary; its state is `aria-expanded`.
- Texts: "1 draft to review" / "N drafts to review"; "1 item needs a leg" / "N items need a leg" plus " in M trips" when M > 1; a displayed count of 100 or more is "99+" (M too).
- **All caught up** (both zero, at least one trip): `<section aria-labelledby="dash-attention-heading"><h2 id="dash-attention-heading" class="visually-hidden">Needs attention</h2><p class="dash-caughtup"><ActionIcon Name="success" aria-hidden /> All caught up</p></section>`. Both zero with no trips: no section.
- Notifications are never shown here.

### 4.6 Your trips (FR-023 to FR-027, FR-045)

```html
<section class="dash-trips" aria-labelledby="dash-trips-heading">
  <div class="dash-trips-head">
    <h2 id="dash-trips-heading">Your trips</h2>
    <a class="dash-all-trips" href="/trips">All trips</a>                      <!-- outside the scrolling region -->
  </div>
  <div class="dash-rail" role="region" aria-label="Your trips, scrolling list" tabindex="0">
    <ul class="dash-rail-list">
      <li class="dash-rail-item"><TripCard Trip=".." ShowAccess="true" HeadingId="dash-trip-{id}" /></li>
    </ul>
  </div>
</section>
```

- Omitted when `otherTrips` is empty (including when the only trip is the Now trip; "All trips" goes with the section, research D16 and the spec's User Story 6 scenario 7).
- Each `TripCard` renders the existing card content (name as `h3`, dates, description preview, item count, owned or shared badges) as one link; with `HeadingId` set, the link carries `aria-labelledby` pointing at the heading so its accessible name is the trip name.
- Trip names are plain text (Razor encoding), two-line clamp through `.dash-rail-item .trip-card-name` in `dashboard.css`. The existing `.trip-card-name` rule (Trips list) is a single-line ellipsis and is left unchanged; the scoped rule overrides it in the rail only (FR-018).

### 4.7 Visitor hero (FR-028)

```html
<section class="dash-hero" aria-labelledby="dash-hero-heading">
  <h1 id="dash-hero-heading" class="dash-hero-title" tabindex="-1">Plan your next great trip before you pack.</h1>
  <p class="dash-hero-lead">Bring stays, activities, reservations, and day-by-day plans into one clear trip plan built for calm, confident travel by car, train, plane, or boat.</p>
  <div class="dash-hero-actions">
    <a class="btn btn-primary btn-lg" href="MicrosoftIdentity/Account/SignIn">Sign in</a>
    <a class="btn btn-outline-primary btn-lg" href="/about">See how it works</a>
  </div>
</section>
```

No image, eyebrow, or transport cues. The three value cards follow unchanged. The visitor page has no page-header band (the band that reserves room for the fixed hamburger below 992px), so the hero carries its own top margin: the header height plus a card gap below 992px, a card gap from 992px (`.dash-hero` `margin-block`, pinned by `DashboardStylesTests` and the E2E hamburger-clearance case), and a card gap below it before the value cards.

## 5. Headings and landmarks (FR-042)

| Level | Content |
|---|---|
| `h1` | Signed in: "Home" (from `EntryPageHeading`). Visitor: the hero headline. Exactly one in either case |
| `h2` | "Happening now" / "Coming up" / "Plan a trip" / "Nothing coming up" (the Now area), "Needs attention" (visually hidden in the caught-up state), "Your trips"; each names its `section` through `aria-labelledby` |
| `h3` | Trip names in the Now card and in rail cards |

No skipped level. Landmarks: the page adds three `section`s (named regions) and the rail's `role="region"`; `main`, `nav`, and the 047 "Quick navigation" are unchanged. Live regions exist only for the loading status (`role="status"`) and the error (`role="alert"`); counts, countdown, and day numbers are never live.

## 6. Layout and breakpoints

| Width | Behavior |
|---|---|
| below 768px | Single column; Needs attention collapses with two rows; "Your trips" is a sideways scrolling rail |
| 768px and up | Same column; Needs attention expanded by default; "Your trips" is a grid, two columns |
| 992px and up | "Your trips" grid has three columns (the existing card breakpoint) |
| 320px and up | No horizontal page scroll at any width, including 200% text; targets stay at least 44px |

The dashboard sits inside `.app-content`. Its bottom space comes from the shell's `padding-bottom: calc(1.25rem + var(--tp-bottom-nav-offset))` (047); the dashboard adds no fixed or sticky element, no `bottom:` rule, and no margin that cancels that padding, so the last element clears the bar at 360px. The sidebar and the bottom bar are unchanged.

**Rail** (`.dash-rail`, below 768px): `overflow-x: auto`, `scroll-snap-type: x mandatory`, `scroll-padding-inline: var(--tp-space-4)`, `overscroll-behavior-x: contain`, `scrollbar-width: thin` with token colors; `.dash-rail-list` is a flex row with `gap: var(--tp-space-3)`; `.dash-rail-item` is `flex: 0 0 80%`, `scroll-snap-align: start`. **Grid** (768px and up): `.dash-rail { overflow: visible }`, `.dash-rail-list` is `display: grid` with `repeat(2, minmax(0, 1fr))`, three from 992px, `.dash-rail-item { flex: none }`.

## 7. CSS hooks and tokens

All rules live in `wwwroot/css/dashboard.css` (linked in `App.razor` after `trip-surfaces.css`, before `app.css`); selectors are prefixed `dash-` (one scoped override, `.dash-rail-item .trip-card-name`, reaches the shared card). No scoped CSS file, no `!important`, no raw color, radius, spacing, shadow, or duration. Five `dash-` classes are unstyled markers that the tests and states select on: `dash-loaded`, `dash-skeleton`, `dash-now-empty`, `dash-open`, `dash-add` (`DashboardStylesTests.MarkerClasses` lists them and fails if one is styled or unused).

| Concern | Hook | Tokens |
|---|---|---|
| Surface and border | `.dash-now`, `.dash-hero`, `.dash-attention`, `.dash-error` | `--tp-surface-raised`, `--tp-border`, `--tp-radius-lg`, `--tp-shadow-1`, `--tp-space-4`/`-5` |
| Contour (Now card and hero only) | `.dash-now`, `.dash-hero` `background-image` | `repeating-radial-gradient(circle at 100% 0, transparent 0 var(--tp-space-4), color-mix(in srgb, var(--tp-primary) 12%, var(--tp-surface-raised)) var(--tp-space-4) calc(var(--tp-space-4) + var(--tp-border-width)))` over `background-color: var(--tp-surface-raised)`; behind content, decorative |
| Display font | `.dash-now-eyebrow`, `.dash-now-name`, `.dash-hero-title` | `--tp-font-display`, `--tp-weight-semibold`, `--tp-leading-tight`, `--tp-text-2xl` to `--tp-text-4xl` |
| Text | status, next-up meta, empty lines | `--tp-text`, `--tp-muted`, `--tp-text-sm`, `--tp-text-base` |
| Links and actions | `.dash-now-name a`, `.dash-attention-row`, `.dash-all-trips` | `--tp-link`, `--tp-primary`, `--tp-on-primary` (through `btn btn-primary`) |
| Targets | `.dash-attention-row`, `.dash-attention-toggle`, `.dash-now-actions .btn`, `.dash-retry`, `.dash-hero .btn`, `.dash-all-trips` | `min-block-size: var(--tp-target-min)` |
| Progress | `.dash-progress` (track), `.dash-progress-fill` | Track: `background: var(--tp-surface)`, `border: var(--tp-border-width) solid var(--tp-border-strong)`, `border-radius: var(--tp-radius-pill)`. Fill: `background: var(--tp-accent)`, `inline-size: var(--dash-progress)`. The **only** `--tp-accent` in the sheet |
| Attention row icon | `.dash-attention-icon` | `--tp-primary` (not state color); count text carries meaning |
| Status | `.dash-error` | `--tp-danger`, `--tp-danger-soft`, `--tp-on-danger` as for the shell's alerts; icon plus text |
| Skeleton | `.dash-skel`, `.dash-skel-bar` | `--tp-surface`, `--tp-radius-md`, `min-block-size` from `--tp-space-*`; no animation |
| Layers | none | The page adds no z-index; no `position: fixed` or `sticky` |
| Focus | global 046 ring | `.dash-rail:focus-visible`, row, toggle, card, button all use `outline: var(--tp-focus-width) solid var(--tp-focus)` with `--tp-focus-offset`; the rail's ring is not clipped by its overflow (offset inward or padding) |

### Conditions

- **Forced colors** (`@media (forced-colors: active)`): `.dash-now`, `.dash-hero`, `.dash-attention`, and cards keep `border: 1px solid CanvasText`; the contour `background-image` is set to `none`; `.dash-progress` track uses `border-color: CanvasText` and the fill `background: Highlight`; links use `LinkText`; rows and cards keep a visible focus ring (`outline-color: Highlight`); no information depends on the removed background.
- **Reduced motion** (`@media (prefers-reduced-motion: reduce)`): `scroll-behavior: auto` on the rail and `transition: none` on dashboard rules. Any `transition` otherwise sits inside `@media (prefers-reduced-motion: no-preference)` and uses `--tp-duration-fast`/`--tp-duration-base` and `--tp-ease`. There is no animation or shimmer.
- **Print**: not required (the page is not printed; no change to the print shell).
- **Right to left**: logical properties (`inline-size`, `margin-inline`, `padding-inline`, `inset-inline`) so the rail scrolls in the reading direction.

## 8. Behaviors

| Behavior | Rule |
|---|---|
| Load | One call after the first interactive render; skeleton before it (research D13) |
| Retry | Disabled while in flight; success replaces the message and moves focus to `#dash-now-heading` (`tripFocus.focusById`) |
| Expired session | `IApiChallengeHandler` takes the exception; the skeleton stays; no error text |
| Leave the page | The pending request is cancelled; no error is shown |
| Width probe | `dashboard.js` `isWideViewport()` once per successful load; the module is imported on demand and disposed with the component |
| Keyboard | Every link, button, row, toggle, and card is reachable in reading order with a visible ring; the rail is focusable and arrow keys scroll it; focusing a card scrolls it fully into view |
| Time | No timer, no refresh; the summary is current as of load |

## 9. Script contract (`wwwroot/js/dashboard.js`)

```js
export function isWideViewport() { return window.matchMedia("(min-width: 768px)").matches; }
```

No other export, no listener, no raw color, no DOM writes. The `768px` literal equals the breakpoint in `dashboard.css`; `DashboardStylesTests` fails when they differ.

## 10. Things removed (for the tests that pin them)

`RecentTripsList.razor`; the planning-tip cards; the transport cues; `home-hero.jpg` and `ATTRIBUTION.md`; `.hero-welcome`, `.hero-media`, `.transport-cue*`, `.planning-tip*` in `app.css` (and the `.hero-welcome` blocks in `bootstrap-bridge.css` and `components.css`); the tokens `--tp-hero-bg`, `--tp-hero-scrim-*`, `--tp-on-image`, `--tp-on-image-muted`, `--tp-on-image-border`, `--tp-on-image-chip-bg`, `--tp-on-image-chip-border`, `--tp-shadow-hero`. `GET /api/trips/recent` and its client method stay.
