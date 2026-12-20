# Contract: Destinations, Route Families, and Shell State

**Feature**: `047-mobile-bottom-nav` | Companion to [`bottom-navigation.md`](bottom-navigation.md). This file defines the single list of destinations, the single route-family matcher, the parity table that keeps the sidebar and the bar in agreement, the shared in-memory state, and the two script interfaces. `Features/Navigation/*`, `NavMenu.razor`, `QuickNav.razor`, `sidebarNavigation.js`, and `quickNavigation.js` MUST mirror it; the tests in section 8 fail when they disagree.

## 1. Destination catalog (`Features/Navigation/NavigationCatalog.cs`)

```csharp
public enum DestinationKind { Link, Primary, UnreadBadge, SignIn, SignOut }

public sealed record NavigationDestination(
    string Id, string Label, string Href, string Icon, RouteFamily? Family, DestinationKind Kind = DestinationKind.Link);

public sealed record NavigationGroup(string Title, IReadOnlyList<NavigationDestination> Items);

public static class NavigationCatalog
{
    public static IReadOnlyList<NavigationGroup> SignedIn { get; }   // Plan, Review, Help, Account
    public static IReadOnlyList<NavigationGroup> Visitor { get; }    // Explore, Help, Account
    public static IReadOnlyList<NavigationDestination> Quick { get; } // Trips, Inbox, New Trip, Notifications (same instances)
}
```

Signed-in groups, in order (these are today's items, labels, hrefs, and icons; nothing is added or removed):

| Group | Id | Label | Href | Icon | Family | Kind |
|---|---|---|---|---|---|---|
| Plan | `new-trip` | New Trip | `EntryPageUrls.TripCreate("/trips")` (`/trips/new?returnUrl=%2Ftrips`) | `add` | none | Primary |
| Plan | `trips` | Trips | `/trips` | `trip` | Trips | Link |
| Plan | `favorites` | Favorites | `/favorites` | `favorite` | Favorites | Link |
| Plan | `currency` | Currency converter | `/currency-converter` | `refresh` | CurrencyConverter | Link |
| Review | `inbox` | Inbox | `/inbox/drafts` | `inbox` | Inbox | Link |
| Review | `notifications` | Notifications | `/notifications` | `notification` | Notifications | UnreadBadge |
| Help | `faq` | FAQ | `/faq` | `help` | Faq | Link |
| Help | `about` | About | `/about` | `info` | About | Link |
| Account | `profile` | Profile Settings | `/profile` | `settings` | Profile | Link |
| Account | `sign-out` | Sign out | `MicrosoftIdentity/Account/SignOut` (relative, as today) | `sign-out` | none | SignOut |

Visitor groups: Explore (`home`: Home, `/`, `home`, family Home), Help (`faq`, `about` as above), Account (`sign-in`: Sign in, `MicrosoftIdentity/Account/SignIn`, `sign-in`, kind SignIn).

`Quick` is `[trips, inbox, new-trip, notifications]` in that order and the bar's four link tabs render exactly these; More is a button defined by `QuickNav`, not a destination.

**Sidebar rendering from the catalog** (must reproduce today's markup): each item is `<li><a class="sidebar-link[ active]" href="{Href}" aria-current="page"? aria-label="{Label}" title="{Label}"><ActionIcon Name="{Icon}" CssClass="sidebar-link-icon" /><span class="sidebar-link-label">{Label}</span></a></li>`, with these differences by kind: `Primary` adds `sidebar-primary-link`, never `active` and never `aria-current`; `UnreadBadge` has `aria-label` only on the icon-only rail (`NotificationLabel`) and renders the `notification-badge` and the hidden "N total" text; `SignIn` and `SignOut` have no `active` and no `aria-current`. The profile block's settings cog (`.sidebar-profile-settings`) is account chrome, not a catalog item: it stays as it is and never carries `aria-current`.

## 2. Route families (`Features/Navigation/RouteFamily.cs`)

```csharp
public enum RouteFamily { Home, Trips, Favorites, Profile, Inbox, Notifications, CurrencyConverter, Faq, About }

public static class RouteFamilies
{
    public static RouteFamily? Resolve(string path);
    public static bool IsMatch(string path, RouteFamily family);
}
```

Input is an absolute path with no query string or fragment (`new Uri(...).AbsolutePath` or `window.location.pathname`; both are already what `NavMenu` passes). The matcher trims trailing `/` characters, and an empty result becomes `/`. The rules reproduce today's `NavMenu.IsCurrent` exactly:

| Family | Exact match | Prefix match |
|---|---|---|
| Home | `/` (ordinal) | none |
| Trips | `/trips` (**ordinal, case-sensitive**, as today) | `/trips/` (ignore case) |
| Favorites | `/favorites` (ignore case) | `/favorites/` (ignore case) |
| Profile | `/profile` (ignore case) | none |
| Inbox | `/inbox` (ignore case) | `/inbox/` (ignore case) |
| Notifications | `/notifications` (ignore case) | none |
| CurrencyConverter | `/currency-converter` (ignore case) | none |
| Faq | `/faq` (ignore case) | none |
| About | `/about` (ignore case) | none |

The families do not overlap, so `Resolve` returns at most one. This is the only code in the Web project that decides a family from a path; `NoSecondRouteFamilyTests` fails when any other file does.

## 3. Quick tab mapping (`Features/Navigation/QuickNavigation.cs`)

```csharp
public enum QuickTab { None, Trips, Inbox, Notifications, More }
public static QuickTab CurrentTab(string path);   // never returns a "New Trip" value
```

| Resolved family | Tab marked current |
|---|---|
| Trips | Trips |
| Inbox | Inbox |
| Notifications | Notifications |
| Favorites, CurrencyConverter, Faq, About, Profile | More |
| Home, or no family | none |

New Trip has no `QuickTab` value, so the new-trip page marks Trips (its path is `/trips/new`, in the Trips family) and New Trip is never marked, as in the sidebar.

## 4. Parity table

The address list shared by `RouteFamilyTests`, `NavigationParityTests`, and the E2E current-tab case. "Sidebar" is the single item with `aria-current="page"` at 1280px signed in; "Bar" is the tab marked at 360px. For every row they MUST agree under the mapping in section 3 (Favorites and the other no-tab families show as More on the bar).

| Address (path only; query and fragment never reach the matcher) | Family | Sidebar | Bar |
|---|---|---|---|
| `/` | Home | none | none |
| `/trips`, `/trips/`, `/trips?scope=shared&page=2` | Trips | Trips | Trips |
| `/trips/new?returnUrl=%2Ftrips` | Trips | Trips (not New Trip) | Trips |
| `/trips/{id}`, `/trips/{id}/edit`, `/trips/{id}/share`, `/trips/{id}/items/new?...`, `/trips/{id}/legs/new` | Trips | Trips | Trips |
| `/Trips/abc` | Trips | Trips | Trips |
| `/Trips` | none (preserved quirk) | none | none |
| `/inbox`, `/inbox/drafts`, `/inbox/drafts/new`, `/inbox/history`, `/inbox/drafts/{id}/edit` | Inbox | Inbox | Inbox |
| `/notifications`, `/notifications/`, `/Notifications` | Notifications | Notifications | Notifications |
| `/notifications/x` | none | none | none |
| `/favorites`, `/favorites/new`, `/favorites/import/{id}`, `/favorites/{id}/edit` | Favorites | Favorites | More |
| `/currency-converter` | CurrencyConverter | Currency converter | More |
| `/faq`, `/about` | Faq, About | FAQ, About | More |
| `/profile` | Profile | Profile Settings | More |
| `/profile/x` | none | none | none |
| `/shared`, `/not-found`, `/Error`, `/anything-else` | none | none | none |

`/trips/{id}/print` uses `PrintLayout`, which has no sidebar and no bar; it is excluded.

## 5. Shared state (`Features/Navigation/ShellNavigationState.cs`)

Scoped (one per circuit), registered in `WebApplicationBuilderExtensions` next to `NotificationCountState`. In-memory only; nothing is persisted. Calls come from the circuit's synchronization context (components marshal with `InvokeAsync`).

```csharp
public sealed class ShellNavigationState
{
    public string CurrentPath { get; }        // "/" until set
    public int UnreadCount { get; }           // 0 until set
    public bool DrawerOpen { get; }           // the modal drawer is open (narrow viewport only)
    public bool DrawerReady { get; }          // NavMenu is attached and knows the viewport
    public event Action? Changed;             // any property above changed
    public event Action? DrawerToggleRequested;

    public void InitializeLocation(string uri);    // first caller wins; stores new Uri(uri).AbsolutePath
    public void SetPath(string path);
    public void SetUnreadCount(int count);         // negative values are treated as 0
    public void SetDrawerOpen(bool open);
    public void SetDrawerReady(bool ready);
    public void RequestDrawerToggle();
}
```

Rules:

| Rule | Detail |
|---|---|
| Change detection | Each setter raises `Changed` only when the value actually changes; `RequestDrawerToggle` raises only `DrawerToggleRequested` |
| Single writer | Only `NavMenu` calls `SetPath`, `SetUnreadCount`, `SetDrawerOpen`, `SetDrawerReady`. `QuickNav` calls `InitializeLocation` and `RequestDrawerToggle` and reads the rest |
| Unread count | `NavMenu` keeps its existing request, account-change handling, failure handling, and `NotificationCountState` refresh; it calls `SetUnreadCount(_unreadCount)` after each refresh. The bar never requests it |
| Drawer open | `NavMenu` calls `SetDrawerOpen(_isNarrow && _drawerOpen)` from one helper used at every `_drawerOpen` change (toggle, close, escape, viewport change, destination selected, toggle request) |
| Drawer ready | `NavMenu` calls `SetDrawerReady(true)` inside `OnViewportChanged` (the first script callback), so `_isNarrow` is known |
| Toggle request | `NavMenu` handles `DrawerToggleRequested` by `if (_isNarrow) SetDrawerOpen(!_drawerOpen)` and re-rendering; it ignores the request when not narrow |
| Dispose | `NavMenu` unsubscribes and calls `SetDrawerOpen(false)` and `SetDrawerReady(false)`; `QuickNav` unsubscribes from `Changed` and `AuthenticationStateChanged` |
| Missing service | `NavMenu` reads the service with `GetService` (as it does `NotificationCountState`), so it still works when the service is not registered (its existing tests); `QuickNav` requires it |

## 6. `NavMenu` responsibilities added by this feature

| Change | Detail |
|---|---|
| Catalog rendering | Groups come from `NavigationCatalog.SignedIn` inside `<Authorized>` and `NavigationCatalog.Visitor` inside `<NotAuthorized>` through one render helper; `_currentPath`, the badge, the rail-only Notifications name, and the existing classes are unchanged |
| Matching | The private enum and `IsCurrent` are removed; links use `RouteFamilies.IsMatch(_currentPath, family)` |
| Root class | `RootClass` adds `sidebar-has-quick-nav` when the authentication state is signed in (read from the same state as the count); it is absent for visitors |
| Publishing | As in section 5 |

Everything else (collapse and expand, `_isNarrow`, the 991.98px query, backdrop, focus trap, destination click closing, theme sync) is unchanged.

## 7. Script interfaces

### 7.1 `wwwroot/js/sidebarNavigation.js` (extended)

| Change | Detail |
|---|---|
| New query | `phoneMedia = window.matchMedia("(max-width: 767.98px)")`; `change` listener added in `initialize`, removed in `dispose` |
| On phone-query change | If the drawer is open: `setOpen(false, false)` and `dotNet.invokeMethodAsync("OnViewportChanged", media.matches)` (existing callback; resets the drawer state). Focus is relocated to `document.getElementById("main-content")?.focus({ preventScroll: true })` in the next animation frame when it was inside the drawer that was just closed, or when it was last inside `.quick-nav` and the bar is leaving (query no longer matches). The browser has already dropped focus from a hidden bar by the time the query fires, so the last focus in the bar is tracked with a `focusin` listener on `document` (added in `initialize`, removed in `dispose`) instead of read from `document.activeElement` |
| Focus return | On close with `restoreFocus`, focus `#quick-nav-more` when it exists and is displayed, otherwise the hamburger (`opener`); the lookup happens at call time inside the existing `requestAnimationFrame`, never cached at `initialize` |
| Unchanged | The 991.98px query and its `OnViewportChanged` call, Escape, Tab trap, body scroll lock, `main.inert` and `chatShell.inert`, `enhancedload` push, destination click handling |

### 7.2 `wwwroot/js/quickNavigation.js` (new, module-based interop)

```js
export function observe(element) { /* idempotent: disconnects any previous observer, then observes `element` */ }
export function dispose()        { /* disconnects the observer and removes --tp-bottom-nav-height from <html> */ }
```

| Rule | Detail |
|---|---|
| What it does | A `ResizeObserver` on the bar. On each callback it reads `element.getBoundingClientRect().height`; above zero it sets `--tp-bottom-nav-height` to that many pixels on `document.documentElement.style`; zero (bar `display: none`) removes the property so the token default applies |
| What it never does | Decide visibility, read the viewport width, call `matchMedia`, listen to `resize`, `focusin`, or `focusout`, or call back into .NET |
| Missing `ResizeObserver` | `observe` returns without effect; the token default remains |
| Lifecycle | `QuickNav` imports `./js/quickNavigation.js` in `OnAfterRenderAsync` once the bar element exists, calls `observe(_root)`, and on dispose calls `dispose()` then disposes the module reference, ignoring `JSDisconnectedException` (the same pattern as `NavMenu`) |
| Colors | None; the scripts contain no raw color (existing scan) |

## 8. Verification map

| Section | Checked by |
|---|---|
| 1 | `NavigationCatalogTests`; `SidebarInventoryTests` (unchanged: same groups, labels, hrefs, icons, badge, classes) |
| 2 | `RouteFamilyTests`, `NoSecondRouteFamilyTests` |
| 3, 4 | `RouteFamilyTests`, `NavigationParityTests`, `QuickNavRenderingTests`, E2E current-tab case |
| 5, 6 | `ShellNavigationStateTests`, `NavMenuShellStateTests`, `QuickNavRenderingTests` (one count request in total) |
| 7 | `BottomNavStylesTests` (script structure), E2E More, crossing, and focus-return cases |
