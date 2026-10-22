# Research: Currency Preferences and Conversion

> **SUPERSEDED - HISTORICAL RESEARCH.** This research supports the earlier expanded
> currency design and must not be used to implement the current simplified scope.
> See the current [specification](spec.md) and [plan](plan.md).

**Date**: 2026-10-21 | **Feature**: [spec.md](spec.md)

## 1. Existing selector and form patterns

**Decision**: Add CurrencySelect as a focused searchable Blazor input, using the existing timezone selector's local filtering and selection behavior as prior art; do not replace timezone UI or add JavaScript widgets.

**Rationale**: [TimezoneSelect](../../src/TripPlanner.Web/Components/Shared/TimezoneSelect.razor) derives from InputBase, preserves selected values across searches, limits matches to 50 and uses Bootstrap list styling. [Profile](../../src/TripPlanner.Web/Components/Pages/Profile.razor) already places timezone and map defaults in User Data. Currency belongs beside timezone, with a separate optional country/region suggestion.

The new selector must explicitly implement Arrow navigation, Enter selection, Escape cancel, Tab exit, active-descendant semantics and no-match feedback. The current timezone input is useful visual prior art, not proof that all keyboard behavior already exists.

**Alternatives considered**: A native dropdown requires excessive scrolling; a generic combobox refactor or third-party component introduces unrelated churn.

## 2. Existing monetary behavior and compatibility

**Decision**: Preserve existing numbers as USD and preserve actual current total membership rules.

**Rationale**:

- [MoneyFormatting](../../src/TripPlanner.Web/Features/Trips/MoneyFormatting.cs) explicitly formats USD, independent of ambient culture.
- Item estimates and travel costs are currently numeric(12,2). [Estimated expense migration](../../src/TripPlanner.Database/Scripts/Schema/009_estimated_expenses.sql) distinguishes null and zero.
- [GetTripDetailEndpoint](../../src/TripPlanner.Api/Features/Trips/GetTripDetail/GetTripDetailEndpoint.cs) totals leg-assigned item estimates plus leg travel costs; unassigned estimates are excluded.
- [TimelineRepository](../../src/TripPlanner.Database/Timeline/TimelineRepository.cs) makes leg subtotals item-only and carries travel cost separately.
- [UpdateTripEndpoint](../../src/TripPlanner.Api/Features/Trips/UpdateTrip/UpdateTripEndpoint.cs) permits collaborators to edit ordinary metadata. Restrict only currency changes to owners, not the whole existing form.

**Alternatives considered**: Inferring legacy denomination from new profile settings corrupts historical meaning. Reverting totals to feature 017's older assumption changes unrelated behavior.

## 3. Explicit conversion and refresh

**Decision**: Primary form amounts are trip-denominated. Inline conversion is a secondary draft operation, followed by Apply and normal Save/Accept. Refresh explicitly obtains another dated quote; it never reprices on read or on an unrelated save.

**Rationale**: The planning request explicitly adds refresh to the earlier fixed-rate specification. Capturing that change in the spec avoids contradictory downstream tasks. Cancel and failed saves must preserve previous persisted provenance.

**Alternatives considered**: Automatically converting on every save makes title edits change budgets. Persisting on Convert makes Cancel misleading. Treating the main numeric field as a foreign amount contradicts the requested UX.

## 4. Rate provider

**Decision**: Use Frankfurter's current v2 blended rates through an API-side typed HttpClient. Fix the origin to `https://api.frankfurter.dev`; obtain just the requested pair with `/v2/rates?base=EUR&quotes=USD&expand=providers`.

**Verified documentation**:

- [Official documentation](https://frankfurter.dev/) documents v2, `base`, `quotes`, and `expand=providers`. Each result row has date/base/quote/rate; attribution is an optional array of contributing provider keys. Pegged-currency rows can omit it.
- [API discovery](https://api.frankfurter.dev/) identifies v2 as current and v1 as frozen; [OpenAPI](https://api.frankfurter.dev/v2/openapi.json) supplies the provider schema.
- [License and terms](https://frankfurter.dev/license/) and the documentation FAQ permit commercial use of blended calculations. Provider-specific endpoints have their own source terms.
- The documentation says no API key or daily/monthly quota is required, but requests are abuse-rate-limited. This is not unlimited throughput or an SLA.
- Currency data includes historical/retired entries and does not define ISO monetary fractional digits. Dates can differ by row, and refreshed data may be revised or unchanged. Do not rely on a single global date.

**Rationale**: Native JSON/HttpClient, broader currency coverage including three-decimal currencies, source attribution, and no new secret. Send only currency codes; calculate amounts locally. Select valid supported fiat currencies from the app catalog, then handle unavailable pairs explicitly.

**Alternatives considered**:

- Frankfurter v1 is simpler but frozen and ECB-centric.
- [ECB raw reference feed](https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml) is EUR-based XML and requires triangulation and narrower coverage; not needed for a general indicative converter.
- A paid key-based API is unnecessary for initial scope. No second provider or silent fallback is introduced.

**Operational limits**: Public availability and future coverage are not guaranteed. Use an eight-second total operation timeout, bounded existing retry policy for transient GET failures within that budget, cancellation propagation, and explicit 503/504 responses. Never retry writes as if quote application were harmless.

Fetch on explicit Convert/Refresh; initially avoid an application-level rate cache. Upstream caching/non-trading days still apply. Show effective date, obtained time, Frankfurter blended source and contributor keys when supplied. Reject future-dated, older-than-seven-calendar-day, missing, duplicated/conflicting, wrong-pair, nonpositive, nonfinite or unrepresentable rates.

## 5. Currency catalog and minor units

**Decision**: Keep a reviewed app-owned snapshot of the codes returned by
[Frankfurter v2's currencies endpoint](https://api.frankfurter.dev/v2/currencies),
with display names from the provider and currency fraction digits from
[Unicode CLDR supplemental currency data](https://github.com/unicode-org/cldr/blob/main/common/supplemental/supplementalData.xml).
The snapshot added on 2026-10-22 contains 165 codes, including non-fiat units
listed by Frankfurter.

**Rationale**: Browser/server cultures can differ, multiple cultures use one currency, and a provider's symbol list is not a minor-unit specification. Offline seeded metadata permits selectors, same-currency entry and existing-trip reads during rate outages. Pair availability can still vary; a catalog entry does not promise every conversion pair.

**Alternatives considered**: RegionInfo-only discovery is locale/runtime-dependent; calling the provider while rendering a dropdown couples preferences to uptime; a currency SDK adds unnecessary dependencies.

**Boundary**: Include all codes returned by the provider endpoint in the reviewed snapshot, including non-fiat units and metals; do not call the endpoint to populate selectors at runtime. Provider availability remains pair-specific, even for selectable codes.

## 6. Exact arithmetic and repeated currency changes

**Decision**: Keep the existing rounded monetary columns, widen them to numeric(13,3), and add original/entry provenance plus an unrounded numeric contribution to each cost-bearing table. Use PostgreSQL numeric for both preview and commit, rounding once to target minor units. Bound each displayed cost to ten integer digits; reject overflow before write.

**Rationale**: Multiplying already rounded display amounts on every trip-currency change compounds rounding. An unconstrained-scale PostgreSQL numeric value preserves the finite decimal products across transitions. Do not map that accumulator into System.Decimal; read only rounded bounded values. Preview and commit share SQL calculation rules; standalone conversion uses the same calculation.

**Alternatives considered**: Float/double lose monetary correctness; decimal-only chained arithmetic can silently round intermediate products; a new arbitrary-precision library or separate money project is unnecessary when PostgreSQL already supplies exact numeric.

**Boundary**: Provider rate coefficients fit decimal and numeric(28,18); reject unrepresentable or overprecision input, never silently truncate it. PostgreSQL numeric resource limits remain finite; precision/range exhaustion must fail the entire operation explicitly. All dates use date; all absolute timestamps use timestamptz/DateTimeOffset.

## 7. Quote binding, concurrency and transactions

**Decision**: Store ephemeral quote snapshots with caller ID, purpose, pair, input, target trip/revision and optional cost/version; ten-minute expiry. Apply reauthorizes and rechecks bindings inside the existing trip-row mutation lock. Trip currency changes bind the whole financial revision, including assignment changes that affect inclusion.

**Rationale**: [TripCommandRepository](../../src/TripPlanner.Database/Trips/TripCommandRepository.cs) and [TripItemRepository](../../src/TripPlanner.Database/TripItems/TripItemRepository.cs) already wrap mutations and activity in transactions. Extend those transactions instead of saving provenance afterward. Persisted snapshots work across replicas without sticky sessions or a new distributed cache. Never fetch external rates under a database lock.

**Alternatives considered**: Trusting rates or converted amounts from a browser permits tampering; in-memory tokens fail across replicas; signed tokens introduce key-sharing requirements that are unnecessary with the existing database.

Expired snapshots are deleted in bounded batches during quote creation. Persisted costs copy required provenance rather than depend on an ephemeral quote FK. Concurrent financial changes invalidate currency-change confirmation; expired or wrong-bound quotes require a new preview.

## 8. Inbox currency loss

**Decision**: Extend recognition and item-estimate currency storage, review, update and confirm paths; reuse the same quote preparation and monetary command service as manual entry.

**Rationale**: [EmailIngestionContracts](../../src/TripPlanner.Contracts/EmailIngestion/EmailIngestionContracts.cs) currently labels recognized TravelCostCurrency but does not write it onto legs, and estimated costs have no currency member. [ConfirmDraftEndpoint](../../src/TripPlanner.Api/Features/EmailIngestion/ConfirmDraftEndpoint.cs) currently passes the raw estimated number to the normal item request. A UI-only currency badge would therefore leave the underlying mis-denomination bug.

**Alternatives considered**: Relabeling an imported EUR number as USD is incorrect. Editing only DraftEditForm would miss recognition, persistence, confirmation and retry behavior. Auto-accepting a conversion bypasses the existing human review boundary.

## 9. Schema and error conventions

**Decision**: Add the next forward-only schema script and do not edit applied scripts. New endpoints use ProblemDetails; old ApiError paths stay intact.

**Rationale**: [DatabaseInitializer](../../src/TripPlanner.Database/Initialization/DatabaseInitializer.cs) now uses a migration ledger, checksum validation, advisory lock and per-script transaction. Older migration comments describing reruns are stale and must not drive design. Existing API handlers use ApiError; replacing every handler is not part of currency work.

**Alternatives considered**: Rewriting old migrations invalidates checksums. Broad error-contract migration is unrelated. Swallowing provider errors or defaulting to rate=1 violates the specification.

## Resolution

All planning unknowns have a concrete decision. Provider access remains an external runtime dependency, not an unresolved product decision or a claim of service reliability. The plan uses existing tooling; implementation must validate the adapter schema and catalog snapshot against the cited official sources before checking them in.
