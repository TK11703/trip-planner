# Navigation and Layout Contract

Status: proposed design for implementation, not observed runtime behavior.

## Inventory and access

| Category | Item | Href / behavior | Visibility |
|---|---|---|---|
| Brand / top item | Existing BrandMark and Home | `/` | Everyone |
| Trips | **New Trip** (primary styled anchor) | Existing `EntryPageUrls.TripCreate("/trips")`, `/trips/new?returnUrl=%2Ftrips` | Signed in |
| Trips | Trips | `/trips` (owned list) | Signed in |
| Trips | Shared | `/shared` (received, non-owned trips) | Signed in |
| Trips | Favorites | `/favorites` | Signed in |
| Account | Existing account identity | Preserve current label/initial fallback, not a new profile summary | Signed in |
| Account | Profile | `/profile` | Signed in |
| Account | Inbox | `/inbox/drafts` | Signed in |
| Account | Notifications | `/notifications`, existing count badge when positive | Signed in |
| Account | Sign out | `MicrosoftIdentity/Account/SignOut` | Signed in |
| Account | Sign in | `MicrosoftIdentity/Account/SignIn` | Visitor |
| Help | FAQ / About | `/faq`, `/about` | Everyone |
| Appearance | Theme | Existing Light/Dark ThemeSelector and persistence API | Signed in |

Use category headings and semantic lists inside a named navigation landmark, not application-menu ARIA keyboard semantics. Omit empty groups. Do not add trips, counts, weather or sidebar widgets beyond this inventory. Keep one ThemeSelector mounted. Preserve the home-page “Sign in to begin” anchor outside navigation for visitors, including when navigation is closed.

Active items use both visible styling and `aria-current="page"`. Home matches exactly; Shared matches `/shared` ignoring pagination; Trips matches the `/trips` route family (including detail/entry canonical hierarchy), Favorites its route family, Inbox `/inbox/drafts` family, others their own routes. Do not mark every parent and New Trip active simultaneously: New Trip is an action, not a second current section. Shared stays active on its list; existing trip detail/entry pages use the canonical Trips hierarchy even when arrived at from Shared. Query/fragment changes must not lose section highlighting.

Active styling and `aria-current` must update after enhanced navigation and browser Back/Forward without requiring a full document reload. The interactive sidebar synchronizes its current path with the browser's enhanced-load event as well as ordinary navigation notifications.

## Layout and interaction

- Standard layout is a left navigation region and a visually distinct right `main`, separated by a border/surface. No top horizontal global nav, account dropdown or application footer/copyright region.
- Desktop (>=992px): full-viewport-height 17.5rem sidebar with vertical scrolling, sticky top; collapse to 3rem reopen rail. Main expands by the released width.
- Narrow (<992px): 3rem opener rail and width-flexible main by default; open a full-height overlay drawer no wider than `min(17.5rem, calc(100vw - 3rem))`. Underlying main does not shrink when drawer opens. Closed controls are not focusable. At 360px, reduce inner padding and wrap content/breadcrumbs; no shell-induced horizontal scrolling.
- Rail stays in the left navigation region, not a toolbar before the breadcrumb. Opener is visible, named, keyboard-operable and at least 44px in its touch dimension; state uses aria-expanded/aria-controls.
- Mobile drawer has a named dialog container with aria-modal when open, a named Close button, nested navigation and a backdrop. Move focus into it on open, trap Tab/Shift+Tab, block background interaction, and release all state on close/disposal/viewport transition.
- Escape/backdrop/Close returns focus to opener. Following a destination closes the drawer and gives focus to the new page h1 through existing router behavior, with a main fallback on pages without h1. Do not steal focus back from destination.
- Respect prefers-reduced-motion and visible focus in both themes. Do not rely on hover-only labels.
- Keep static-SSR destinations usable before interactive attachment (progressive semantic disclosure), without making the layout itself interactive. Do not claim a control works until hydration/browser checks prove it.
- No cross-session/cross-tab collapse persistence is required.

## Breadcrumb/right-content boundary

Main contains page Body without an extra title/toolbar inserted ahead of its breadcrumb. PageTitle is metadata and is not visible preceding content. EntryPageShell keeps its existing order: EntryBreadcrumb, loading/error or heading, form. Detail and list pages keep their existing page-owned trails as first visible right-side content. Shared, Favorites, Profile, Inbox, and Notifications each render Home > current destination before loading, empty/error or page content. Inbox history renders Home > Inbox > History, with Inbox linking to `/inbox/drafts`. Pages with no current trail (Home, Error, NotFound, authorization fallback) need not invent one.

Do not move trails into a global menu or infer entity names from URLs. Full existing trip/leg/item/favorite/draft/import entry trails remain unchanged and load independently. Ancestors, navigation, pagination, New Trip and trip cards remain real hrefs; allow browser middle/modifier click and Open in new tab without forcing a new tab.

## Shared origin/return URLs

Add `EntryPageUrls.SharedList(page, pageSize)` and permit `/shared` in canonical-path **and fallback** checks. Allow only page/pageSize with the same bounded, canonicalized list rules. Preserve existing length limit, external/protocol-relative/backslash/control/encoded-path/unknown-query/duplicate-key rejection. No arbitrary return origin or fragment is authorized by adding Shared.

Shared cards may use the existing TripCard returnUrl parameter, normalized to Shared pagination. TripDetails currently does not consume that query parameter; this feature does not claim or add a custom detail-to-Shared return flow. Browser Back returns to Shared in the same tab. A cold detail/new-tab load does not depend on menu state. Detail/entry breadcrumbs retain their canonical Trips hierarchy. The URL helper accepts Shared when explicitly used as a return destination, but existing entry links keep their current canonical detail return rules and dirty-exit behavior.

## Errors, auth and alternate layouts

Nav visibility is not authorization. `/shared` requires authorization; API calls must authenticate and authorize independently. Revoked/deleted detail access uses existing unavailable/not-found-or-denied behavior, not cached permission. Shared empty state says no trips have been shared with the user and does not imply they should create their first owned trip. Loading, failure and empty states remain distinguishable.

Keep PrintLayout chrome-free and TripPrint's explicit layout. When printing a standard page, hide sidebar, drawer/backdrop, rail controls and fixed chat launcher; remove shell width offsets. Keep standard shell on Error/NotFound/route authorization fallback and preserve reconnect/error UI. Do not wrap MicrosoftIdentity account responses or other standalone documents in a new application shell.
