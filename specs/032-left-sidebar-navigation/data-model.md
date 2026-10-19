# Data Model: Left Sidebar Navigation

## Persisted domain (unchanged)

### Trip

Source: existing Database trip SQL and `Contracts/Trips/TripContracts.cs`.

| Field | Meaning / constraints |
|---|---|
| trip_id | UUID identity, stable ordering tie-breaker |
| owner_user_id | Existing stable owner identity; not supplied by list request |
| name, description | Existing content; description nullable, list preview at most 500 characters |
| start_date, end_date | Existing PostgreSQL date / DateOnly values |
| updated_at_utc | Existing timestamptz / DateTimeOffset instant |

One owner per trip; trip has many legs, tracked items and shares. No new column, timestamps or ownership transfer.

### TripShare

Source: `src/TripPlanner.Database/Scripts/Schema/007_trip_sharing.sql`.

Fields: trip_share_id UUID PK; trip_id FK with cascading delete; member_user_id required text; member_display_name/member_email nullable text; access_level constrained to viewer/collaborator; created_by_user_id text; created_at_utc/updated_at_utc timestamptz. Unique `(trip_id, member_user_id)`. Existing member/trip indexes remain.

Membership matches the authenticated caller by stable ID **or** non-null case-insensitive email from validated claims. Email is not a new client-provided authorization field. Multiple shares may match one caller via email; the new list is unique by trip, not membership row. Existing access resolution and share mutation rules remain unchanged.

### Relationships and audience rules

| Audience | Inclusion | Output relationship |
|---|---|---|
| accessible (existing default) | Existing owned-or-shared query | Existing behavior retained |
| owned (new explicit view) | Trip owner equals authenticated caller | IsOwner=true, AccessLevel=Owner |
| shared (new explicit view) | Owner differs, and at least one current ID/email-matching membership | IsOwner=false; Viewer/Collaborator display metadata |

Owned and shared are disjoint. No owner exclusion based only on share-table presence. A share to someone else does not make that trip appear in the caller's Shared view. Deleting a trip removes it from both views. Removing the last matching membership removes a non-owned trip on the next read. Removing one of multiple matching rows does not revoke the others.

## Contract/read projections

### TripListScope (proposed Contracts vocabulary)

Accessible, Owned, Shared, mapped at the API boundary to exact lowercase query tokens `accessible`, `owned`, `shared`. It is not persisted, not an access level and not a caller identity. Reject unknown/numeric/repeated scope inputs before repository access. Absence defaults to Accessible for compatibility.

### TripSummary / TripListResponse (existing JSON unchanged)

TripSummary: TripId Guid; Name string; StartDate/EndDate DateOnly; UpdatedAtUtc DateTimeOffset; ItemCount int; AccessLevel existing enum; IsOwner bool; Description nullable string.

TripListResponse: Trips list, Page int, PageSize int, TotalCount int. No membership emails/IDs, database entities or new sensitive metadata returned.

For scoped reads, validate/normalize page and page size using existing QueryLimits: default page 1, default size 12, maximum size 50. Use long offset arithmetic for large valid page values. Count the filtered unique trips before pagination; stable order is start_date descending, trip_id ascending. A page past the end has Trips=[] and the **filtered total**, not zero unless there are no matches. Count legs plus tracked items once each, not once per matching membership. A private nullable row projection can carry the count-only SQL row; it is never emitted as a null trip in the API response.

Shared access metadata uses Viewer if any matching row is viewer, otherwise Collaborator. This conservative list badge is not the authority for detail/mutation access and does not replace the existing server-side resolver. No claimed remediation of the resolver's current multi-match ambiguity.

## UI-only entities (no database storage)

### NavigationDestination

Label, real href/action, category, authentication visibility, active-match rule, optional unread badge, optional primary-action prominence. Inventory and matching are specified in [navigation contract](contracts/navigation.md). Existing identity label/initial fallback and unread count cap are reused, not persisted anew.

### SidebarPresentation

Wide mode: Expanded ⇄ CollapsedRail. Narrow mode: ClosedRail ⇄ OpenDrawer.

- Default wide expanded, narrow closed; 992px breakpoint.
- Collapse closes access to hidden menu controls and gives width to main in wide mode; closing the narrow drawer leaves main unobscured.
- Narrow open traps focus, makes the background inert, and exposes modal state.
- Escape/backdrop/Close → closed rail, opener receives focus.
- Destination navigation → closed rail, destination heading (main fallback) receives focus.
- Viewport transition → dispose trap/inert state, apply safe new-mode default.
- Component disposal → remove listeners/module references and restore background state.
- State is local to mounted NavMenu, not a new account preference or cross-tab contract.

### Authentication/notification presentation

Visitor: only public destinations and Sign in; no notification API request. Signed-in user: identity and existing account destinations, theme, New Trip and Shared. Reset count before user changes/new fetches; ignore stale responses for another principal. Zero/failure → no unread badge; positive values displayed up to `99+` with accessible text. No new count polling.

### BreadcrumbItem (existing)

Label, optional Href, IsCurrent. Page-owned, first right-side body content when a trail exists; exactly one current item and ancestor anchors. Preserve full existing entry hierarchy. Shared list adds Home > Shared. No new persisted breadcrumb or origin state.

## Schema/migration impact

None. Add parameterized scoped read SQL in Database; keep ownership, sharing constraints, permissions, date/time representations and recent-trip reads unchanged. Benchmark/index changes need later query-plan evidence, not speculative schema work in this feature.
