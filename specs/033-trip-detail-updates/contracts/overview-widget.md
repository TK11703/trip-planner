# UI Contract: Latest Trip Updates

## Placement and preserved behavior

- Overview only, titled **Latest Trip Updates**, in the right `col-lg-4` above Sharing, alongside the Travel Legs column.
- Remove the three Overview summary widgets: Legs, Travel Items, Estimated total.
- Retain Travel Legs and Sharing in their existing 8/4-column responsive layout. Remove the "There's more to explore" planning-tip filler. Preserve sharing permissions, links, and content.
- Do not remove estimates from itinerary/table/timeline/print contracts, leg summaries, or editing forms.
- Preserve Overview/Details/Map routing, timeline/table selection, date/return URLs, sidebar behavior, and PrintLayout.
- The user-shared [Latest Project Updates reference](https://webapplayers.com/inspinia/bootstrap/index.html) informs hierarchy, not copied source/assets: leading colored icon, heading/category, time, message, actor, and subtle separators.

## Card structure

1. **Header**: h2 title, an icon-only Refresh action with "Refresh trip updates" title/accessible name, and a far-right icon-only Collapse/Expand action. The toggle exposes `aria-expanded` and `aria-controls`, with its title/name describing the next action. No invented unread-notification count.
2. **Entry list**: semantic ordered list, newest first, independently vertically scrollable, accessible region name and keyboard focus when overflowing.
3. **Composer footer**: a semantic Bootstrap card footer containing a labeled multiline "Add a trip note" box, validation text, and Add note button for owners/collaborators, or the read-only explanation for viewers. Fixed in the card's flex layout, outside the collapsible body and scrollable list, and not position-fixed over the page.

The card starts expanded for each trip. Collapsing hides only the entry region and removes the card's minimum height, leaving the header and footer visible. Users can continue typing and saving notes while collapsed; saving does not reopen the feed. Retain loaded entries, pagination, scroll position and unsaved note text across toggles. Header actions remain keyboard reachable; Refresh can update the feed without reopening a collapsed card. Changing trips restores the expanded state and clears the prior trip's draft. Use Blazor-owned state rather than Bootstrap JavaScript DOM mutation.

Each entry displays:

- Decorative category icon in a colored circular/small rounded marker. A vertical dotted connector runs from the bottom of each icon to the top of the next icon, with no tail after the final entry. Follow the Travel Legs connector layout using logical positioning and shared size/spacing variables.
- Dotted horizontal separators run only beneath the text/content column between entries, not across the icon column. No separator follows the last entry. Both connector and separator colors follow the theme's border color.
- Event-only heading (for example, New Note, New Trip Leg, Update Trip Leg, Updated Trip, Trip Shared) followed immediately by the visible category label.
- Relative elapsed time on the heading row, right aligned. On narrow screens, let the event/category group wrap while keeping the timestamp alongside it. Use the recorded absolute instant, not the trip's scheduled local time; offsets and daylight saving must not skew the duration.
- Show Just now for less than a minute (including future clock skew), then completed minutes, hours, days, approximate 30-day months, and 365-day years. Refresh elapsed labels every 30 seconds without fetching the feed, and dispose the timer with the card.
- Preserve the ISO `datetime` and an exact viewer-local date/time with zone/offset and UTC instant in the tooltip and accessible label. Explicit UTC text remains the pre-interop fallback.
- Small, normal-foreground plain-text message with line breaks and long-word wrapping, matching the timestamp/actor font size without muted secondary coloring.
- Omit the redundant generated message for `item.created` and `item.deleted` entries; keep their event heading, item name, category, timestamp, actor, workflow source and available subject link. Other event messages and user Notes remain visible. This is display-only; stored activity and API contracts are unchanged.
- For Leg/Item entries, retain the historical subject title below the heading in small normal text, including when the subject has been deleted.
- Display-safe actor name and a secondary Inbox Planner label when applicable.
- Local leg/item navigation only if the scoped response says the subject is still available. Deleted subjects use historical text, not a broken link.

Use existing `EntryPageUrls.TripDetails` with `tab: "details"`, `view: "table"`, and the existing `leg-{id}` / `item-{id}` fragment for subject references. These are readable by viewers; do not route viewers to edit-only entry pages or introduce new subject detail screens.

## Category mapping

Use Bootstrap theme-aware subtle backgrounds/emphasis text plus existing ActionIcon:

| Category | Color family | Icon name | Visible label |
|----------|--------------|-----------|---------------|
| Audit | Secondary / gray | `history` | Audit |
| Leg | Primary / blue-brand | `leg` | Leg |
| Item | Success / green | `item` | Item |
| Share | Warning / amber | `share` | Share |
| Note | Info / cyan | `document` | Note |

If the current theme makes primary and info too similar, use a narrowly scoped alternative hue for one category while preserving contrast. Acceptance must confirm distinct rendered colors, not merely different CSS class names. Icons and text retain meaning without color; SVGs are decorative.

## Height and overflow

- Card width equals its right-column parent width (within 1 CSS pixel in browser assertions).
- Use a flex-column card with `min-width: 0`; entry region has `min-height: 0; overflow-y: auto; overflow-x: hidden`.
- Before interop, provide a CSS dynamic-viewport fallback. A scoped module calculates available height from the card top to the visual viewport bottom minus a 16px gutter.
- Recalculate on viewport resize, sidebar layout transitions, zoom/visualViewport changes, composer/status changes, and mobile keyboard resize. Use coalesced measurement with ResizeObserver where appropriate.
- Change only a component-owned CSS size property. Do not alter Blazor-owned rows, focus, or content through interop.
- Header/composer never shrink below usable control sizes. If measured space cannot fit them plus a usable entry area, set a safe minimum and allow page scrolling; all controls remain reachable even when fitting entirely within a tiny viewport is impossible.
- Dispose observers, listeners, animation-frame callbacks, and module references when the component is disposed. Do not accumulate handlers on tab switches.
- Respect reduced motion; no animated feed insertion or forced smooth scrolling.
- The list supports keyboard scrolling without trapping focus. Tab reaches Load older and then the composer/next page controls.

## Interaction states

| State | Expected presentation |
|-------|-----------------------|
| Initial loading | Neutral loading text/status; no false "no updates" |
| Empty authorized trip | "No updates yet! Updates will automatically be created based on your trip changes or added notes."; editors can add the first Note |
| Loaded | Entries plus Load older when a cursor exists |
| Refreshing | Existing entries remain while status shows work in progress |
| Older-page failure | Keep entries/cursor, explicit retry message; never imply end of history |
| Reload failure | Mark existing entries as not refreshed, keep retry available |
| Saving | Disable duplicate submits; keep text visible |
| Save failure | Inline safe error, retain draft/request UUID for retry |
| Save success | Reconcile returned entry at the head; clear only the successfully saved draft; announce success without moving keyboard focus |
| Viewer | Same readable feed, no writable composer; optional concise read-only explanation |
| Access lost / trip changed | Clear inaccessible/prior-trip entries and draft; prevent stale async results from resurfacing them |

Successful new note IDs are deduplicated against loaded rows. An identical uncertain-result retry displays the original Note once. Do not automatically scroll away from what a traveler is reading when older pages or refreshed entries load.

## Accessibility and responsive acceptance

- Semantic heading hierarchy, ordered list, actual buttons/links, persistent textarea label, associated field errors, concise live status.
- No raw HTML rendering of messages; preserve text safely.
- 360px, 768px, and 1440px widths, light/dark themes, expanded/compact sidebar, 200% zoom, and mobile keyboard.
- With at least 30 entries, list scrollHeight exceeds clientHeight while the composer is not a descendant of the scrolling element; scrolling leaves the composer within the card.
- No Overview-induced horizontal page overflow; long words, timestamps, and actor/subject labels wrap without obscuring controls.
- Test actual measured geometry and keyboard behavior with Playwright. bUnit/class-presence assertions alone do not verify width/height/overflow.
