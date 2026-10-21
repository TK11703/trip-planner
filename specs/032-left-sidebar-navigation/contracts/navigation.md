# Navigation and Layout Contract

Status: implemented navigation contract, including the 2026-10-19 SaaS-style shell, toolbar/profile and page-header refinements.

Visual/functionality reference: [INSPINIA analytics dashboard, SaaS skin](https://webapplayers.com/inspinia/bootstrap/dashboard-analytics.html). Existing Trip Planner branding, routes and authorization remain authoritative.

## Inventory and access

| Category | Item | Href / behavior | Visibility |
|---|---|---|---|
| Brand / top item | Existing BrandMark and Home | `/` | Everyone |
| Explore | **New Trip** (primary styled anchor, light foreground) | Existing `EntryPageUrls.TripCreate("/trips")`, `/trips/new?returnUrl=%2Ftrips` | Signed in |
| Explore | Trips | `/trips` (owned list) | Signed in |
| Explore | Shared | `/shared` (received, non-owned trips) | Signed in |
| Explore | Favorites | `/favorites` | Signed in |
| Sidebar profile (below brand) | Account identity | Person glyph with the existing display-name fallback below it, muted dotted background | Signed in |
| Sidebar profile | Profile settings cog | `/profile`, vertically centered to the right of the identity | Signed in |
| Upper toolbar | Inbox icon shortcut | `/inbox/drafts`; no active indicator | Signed in |
| Upper toolbar | New Trip icon shortcut | Existing New Trip route, named icon with Create a new trip title | Signed in |
| Account | Profile Settings (first item) | `/profile`; owns the active profile indicator, not the identity-area cog | Signed in |
| Account | Inbox | `/inbox/drafts`; active for the Inbox route family | Signed in |
| Account | Notifications | `/notifications`, existing count badge when positive | Signed in |
| Account | Sign out | `MicrosoftIdentity/Account/SignOut` | Signed in |
| Account | Sign in | `MicrosoftIdentity/Account/SignIn` | Visitor |
| Help | FAQ / About | `/faq`, `/about` | Everyone |
| Upper toolbar | Theme icon | One toggle showing the current Light/Dark icon; title and accessible name identify the current theme and opposite-theme action; existing persistence API | Signed in |
| Upper toolbar | Search placeholder | Disabled, non-functional search input immediately after the collapse button; explicitly labelled unavailable | Everyone |

Use category headings and semantic lists inside a named navigation landmark, not application-menu ARIA keyboard semantics. Help precedes Account for both signed-in users and visitors. Omit empty groups. Do not add trips, counts, weather or sidebar widgets beyond this inventory. Keep one ThemeSelector mounted. Preserve the home-page “Sign in to begin” anchor outside navigation for visitors, including when navigation is closed.

Active items use both visible styling and `aria-current="page"`. Home matches exactly; Shared matches `/shared` ignoring pagination; Trips matches the `/trips` route family (including detail/entry canonical hierarchy), Favorites its route family, Inbox the `/inbox` family including history, others their own routes. Inbox and Profile Settings highlight only their Account-group navigation items; the toolbar Inbox shortcut and identity-area settings cog never receive active styling or aria-current. Do not mark every parent and New Trip active simultaneously: New Trip is an action, not a second current section. Shared stays active on its list; existing trip detail/entry pages use the canonical Trips hierarchy even when arrived at from Shared. Query/fragment changes must not lose section highlighting.

Active styling and `aria-current` must update after enhanced navigation and browser Back/Forward without requiring a full document reload. The interactive sidebar synchronizes its current path with the browser's enhanced-load event as well as ordinary navigation notifications.

## Layout and interaction

- Standard layout has an independently styled dark navy left sidebar, a theme-aware fixed upper toolbar and a visually distinct right `main`. Primary buttons use the logo's existing theme-aware brand color, strong hover color and contrasting foreground rather than a separate purple button color. Shell actions (toolbar collapse, New Trip, Sign in, and the sidebar New Trip link) use the logo teal (`#1f7a8c`, hover `#175f6d`) with a fixed white foreground in both themes for readability. These are original Bootstrap/Blazor styles inspired by the reference's SaaS layout, not imported template code or assets. No application footer/copyright region is added.
- Desktop (>=992px): full-viewport-height 16rem sidebar with vertical scrolling, sticky top; collapse to a 4.5rem icon rail. All destination links remain usable with accessible names and title tooltips; the profile section reduces to its named settings cog. Main expands by the released 11.5rem.
- The 4rem-high top bar starts at the sidebar's current edge and remains pinned while the document scrolls. Its toggle operates the same interactive sidebar state, followed immediately by the disabled search placeholder. Signed-in shortcuts are icon-only New Trip with a descriptive title and accessible name, Inbox, Notifications with the current unread badge, a single mounted icon-only ThemeSelector and Sign out. Profile access is available both from the identity-area cog and the Account group's Profile Settings link; only the latter is a current-page navigation item. Visitors receive Sign in. No Mega Menu, Apps, language or dashboard functions are introduced.
- Narrow (<992px): the top bar spans the viewport and main uses the full width, without a permanent navigation gutter. Its toggle opens a full-height overlay drawer no wider than `min(16rem, calc(100vw - 2rem))`. Underlying main does not shrink when the drawer opens. Closed controls are not focusable. At 360px, reduce inner padding and wrap content; long header breadcrumbs scroll within their own half, without page-level horizontal scrolling.
- The top-bar opener is visible, named, keyboard-operable and at least 44px in its touch dimension; state uses aria-expanded/aria-controls. Below 576px the duplicate toolbar New Trip action is hidden to leave room for search and icon actions; the prominent sidebar New Trip link remains available.
- The visitor Sign in button centers a shared inline icon/text group. The SVG uses baseline alignment (`vertical-align: -.125em`) so its visible center matches the text's cap-height center, rather than centering separate SVG and text line boxes. Preserve the existing link, accessible name, colors and 44px touch height.
- Mobile drawer has a named dialog container with aria-modal when open, a named Close button, nested navigation and a backdrop. Move focus into it on open, trap Tab/Shift+Tab, make main and the upper toolbar inert, and release all state on close/disposal/viewport transition.
- Escape/backdrop/Close returns focus to opener. Following a destination closes the drawer and gives focus to the new page h1 through existing router behavior, with a main fallback on pages without h1. Do not steal focus back from destination.
- Respect prefers-reduced-motion and visible focus in both themes. Do not rely on hover-only labels.
- Keep static-SSR destinations usable before interactive attachment (progressive semantic disclosure), without making the layout itself interactive. Do not claim a control works until hydration/browser checks prove it.
- No cross-session/cross-tab collapse persistence is required.

## Page header and breadcrumb/right-content boundary

Trip detail pages display the trip description as plain page-description text beneath the title strip on Overview, Details and Map. A full-width card below it contains a responsive two-column body: "Traveling from [START] to [END]" on the left, with the existing permission-filtered Edit, Delete, Print and Share actions in their original order, right-aligned on the right. These icon buttons match the Trips index filter actions: 1.9375rem square on desktop and 2.75rem square below 768px for touch access. Narrow layouts stack the columns while retaining right-aligned actions. The overview no longer duplicates the description in an About card or displays creation metadata.

The overview's Travel Legs card has a left-aligned heading and a right-aligned Add leg link for owners/collaborators. It is the first overview-row column, aligned with the Sharing card at the top of the second column; the dashboard follows Sharing in that same column. Its body uses an avatar-style timeline inspired by the reference's "Timeline with Users": circular travel-mode icons joined by a subtle dashed vertical line, with the leg name, timezone-aware date range and available origin/destination on successive lines. Stay legs instead show "Itinerary Items: [count]" and "Estimated Cost: [amount]" together on the third line, using only that leg's assigned items and treating missing costs as zero. Empty stays show 0 and $0.00. Existing chronological order, edit links, viewer restrictions and empty-state guidance remain unchanged.

Every standard-layout page starts with the shared EntryPageHeading: a 40px-high strip spanning the full content-area width, flush beneath the fixed toolbar, without rounded corners or an outer top gap. It is in normal document flow, not fixed or sticky; scrolling moves its title out of view while the toolbar remains pinned. MainLayout exposes a shared content gutter so page headers bleed to the content edges while page bodies retain their inset.

The Home welcome hero also spans the full content-area width using the same responsive gutter compensation as the title strip. It has square corners and a sharp travel photo background (`img/brand/home-hero.jpg`, credited in `img/brand/ATTRIBUTION.md`) under a dark left-weighted scrim so the existing text stays readable; the decorative illustration column was removed. Its internal padding remains, while the recent trips, planning tips and other content below it retain the normal page inset.

About has no hero image. Its four feature cards use two columns from the medium breakpoint and stack on smaller screens. The second row pairs trip sharing with importing draft trip items from forwarded booking confirmation emails, explaining that users review and edit extracted details before confirming or discarding items. A full-width Terms and Conditions statement follows the four cards, with a document icon and guidance on booking responsibilities, possible email-extraction errors, sensitive forwarded content, shared-trip access, and third-party provider terms.

The strip has equal left and right halves. A decorative page icon precedes the single focusable h1 on the left; both are vertically centered on the same axis within the 40px strip, with no inline-SVG baseline gap. The page-owned breadcrumb sits right-aligned on the right. Long titles ellipsize visually with their full text retained in the h1 and title attribute. Long breadcrumbs retain every label and real ancestor anchor and can scroll horizontally within a keyboard-focusable breadcrumb landmark; neither wrapping nor long entity names increase the strip's 40px height or overflow the page. Context/subtitle text and existing page actions render below the strip, outside its fixed height. Loading, unavailable and error states retain the same page header; state-specific explanatory headings use h2.

Page titles are rendered visually uppercase at 14px without changing their underlying labels or document metadata. Breadcrumb links, the current item and separators share one theme-aware text color at rest; links highlight on hover and keyboard focus. Separators use `>` with .5rem spacing on each side. Ancestor links retain their existing destinations and current-page semantics.

Shared, Favorites, Profile, Inbox, and Notifications each retain Home > current destination. Inbox history retains Home > Inbox > History, with Inbox linking to `/inbox/drafts`. Home has a current Home crumb; Error, Not Found and the authorization fallback have Home > current page. Public marketing content remains below the strip, with the home hero using h2 instead of a duplicate h1. PageTitle remains document metadata.

Do not move trails into a global menu or infer entity names from URLs. Full existing trip/leg/item/favorite/draft/import entry trails remain unchanged and load independently. Ancestors, navigation, pagination, New Trip and trip cards remain real hrefs; allow browser middle/modifier click and Open in new tab without forcing a new tab. Dedicated PrintLayout and TripPrintDocument keep their print-specific title and omit the application header strip; standard-page printing allows titles and breadcrumb labels to wrap rather than truncate.

Inbox history uses a card below the page header, with Refresh and Drafts right-aligned in the card header. The responsive history table sits flush inside the card body without outer padding or bottom margin, following the Favorites card pattern. Loading, error and empty messages retain padding inside the card, and the header actions remain available with their existing loading/busy behavior.

Inbox history and Favorites share the `tp-table-card` and `tp-card-table` styles: theme-aware raised card/header surfaces and borders, with a transparent table background so Bootstrap's header, striping and hover colors render over the same surface in both light and dark themes. Favorites alone retains its sticky card header.

Inbox drafts also uses `tp-table-card`, with the draft queue and loading/error/empty states in a padded card body. Refresh and History are right-aligned in the card header using the same Bootstrap small-button sizing as Inbox history, outside the page-heading action styles. Refresh retains its loading/busy disabled behavior; History remains a real link.

Both Inbox pages use the shared page-description block beneath the title strip, visible even when empty or loading. Review Draft Trip Items explains that the draft details were extracted from forwarded booking confirmations and need review before being added to an itinerary. Inbox history describes the received source emails and their processing status, distinguishing that record from the extracted items awaiting review.

## Notification selection

Notifications uses a single `tp-table-card` matching Inbox drafts, Inbox history and Favorites. Refresh, Mark all as read, Select all, Deselect all and Delete are right-aligned in its wrapping card-header toolbar, rather than page-heading actions. Its unpadded card body contains a custom flush Bootstrap list group, with separator borders instead of individually rounded cards and gaps. Each item retains a padded content body, stacked message/email/completion details, title-line date and badges, right-hand actions, and a narrow left-hand checkbox column vertically centered with an accessible item-specific label. Unread items retain a brand-colored inset left indicator without shifting the content alignment. Loading, error and empty states are padded within the same card body, along with the profile-preferences link.

Select all applies to displayed notifications only. The delete action reads `Delete (N items)`, is disabled with no selection or while loading/busy, and deletes only the selected notification IDs through the existing authorized per-item delete operation, never the delete-all endpoint. Unselected notifications remain untouched. Successful deletions refresh the navigation count; failed deletions show an error and remain selected for retry. Refreshing the list preserves selection only for notification IDs still present.

## Trips list filters

The `/trips` page provides search by trip name or description, an inclusive date-range overlap filter, and an Owned/Shared selector. Its compact filter card uses muted in-field prompts, screen-reader labels and descriptive title tooltips instead of visible labels above the controls. Empty date fields display From date/To date prompts without replacing the native date picker. At viewport widths of 768px and above, controls use Bootstrap `form-control-sm` / `form-select-sm` sizing; narrower mobile layouts restore normal-size text and 44px controls. Apply filters and Clear filters are adjacent icon-only buttons, each with descriptive title text and an accessible name. Clear filters is always visible, including when no filters are active. The filter card has no New Trip action; existing shell and empty-state creation actions remain. Owned is the default; Shared includes only non-owned trips shared with the signed-in user. Search, date range, access scope, page and page size live in the query string, so pagination retains the current list state. Filtering happens before count and pagination; clearing filters returns to the default Owned list. Invalid search or dates are shown without issuing an unfiltered request.

Clear filters resets applied and unsubmitted form values, validation messages and pagination, including when the URL is already `/trips`. Selecting a start date sets the end-date picker's minimum to that date and moves an empty or earlier end date to it; an existing later end date is preserved. Clearing the start date removes the end-date minimum. Manual input and query-string date ranges remain validated before loading results.

## Shared origin/return URLs

Add `EntryPageUrls.SharedList(page, pageSize)` and permit `/shared` in canonical-path **and fallback** checks. Allow only page/pageSize with the same bounded, canonicalized list rules. Preserve existing length limit, external/protocol-relative/backslash/control/encoded-path/unknown-query/duplicate-key rejection. No arbitrary return origin or fragment is authorized by adding Shared.

Shared cards may use the existing TripCard returnUrl parameter, normalized to Shared pagination. TripDetails currently does not consume that query parameter; this feature does not claim or add a custom detail-to-Shared return flow. Browser Back returns to Shared in the same tab. A cold detail/new-tab load does not depend on menu state. Detail/entry breadcrumbs retain their canonical Trips hierarchy. The URL helper accepts Shared when explicitly used as a return destination, but existing entry links keep their current canonical detail return rules and dirty-exit behavior.

## Errors, auth and alternate layouts

Nav visibility is not authorization. `/shared` requires authorization; API calls must authenticate and authorize independently. Revoked/deleted detail access uses existing unavailable/not-found-or-denied behavior, not cached permission. Shared empty state says no trips have been shared with the user and does not imply they should create their first owned trip. Loading, failure and empty states remain distinguishable.

Keep PrintLayout chrome-free and TripPrint's explicit layout. When printing a standard page, hide sidebar, upper toolbar, drawer/backdrop, rail controls and fixed chat launcher; remove shell width and toolbar-height offsets. Keep standard shell on Error/NotFound/route authorization fallback and preserve reconnect/error UI. Do not wrap MicrosoftIdentity account responses or other standalone documents in a new application shell.
