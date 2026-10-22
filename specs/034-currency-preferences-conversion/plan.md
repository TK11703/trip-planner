# Implementation Plan: Basic Currency Preferences, Conversion, and Inbox Review

**Date**: 2026-10-21 | **Spec**: [spec.md](spec.md)

## Summary

Implement only the four user journeys in the current specification:

1. Save a default currency on the user's profile.
2. Set a trip currency, use it for existing cost displays, and require a warning
   before changing it when any saved costs exist. Changing the denomination never
   changes the numeric costs.
3. Provide an on-demand standalone indicative converter and compact form helpers
   that explicitly apply a conversion into the trip currency before normal save.
4. Let Inbox recognition suggest an itinerary item's estimated amount and currency.
   The traveler reviews the suggestion and can use the standalone converter, then
   explicitly apply the result to the draft before normal save/acceptance.

Use an app-owned snapshot of provider-supported currencies shared by the API and
Web; do not add a database catalog or region/location model. Add three currency-code fields:
profile default, trip denomination, and the editable Inbox estimated-cost
denomination. Existing costs remain plain numeric values interpreted in the
existing USD compatibility context; no provenance, quote persistence, rate history,
automatic conversion, or trip-currency transition ledger is introduced.

The shared converter calls one fixed public rate provider only on explicit
conversion. The API validates input and calculates the displayed result. No rate
or converted amount is saved by the converter. For Inbox use, applying a displayed
result updates the unsaved draft form only; the existing draft save/confirm flow
remains the persistence boundary.

## Technical Context

**Language/Version**: C# 14, .NET 10 (`net10.0`; SDK 10.0.402).

**Primary Dependencies**: Existing ASP.NET Core Minimal APIs, Blazor
InteractiveServer, Bootstrap 5.3, `HttpClient`, `System.Text.Json`, Dapper,
Npgsql, and existing xUnit/Testcontainers infrastructure. No new project,
framework, ORM, package, currency SDK, or client-side framework.

**Storage**: PostgreSQL with the existing forward-only schema migration runner.
The next schema script is `028_currency_preferences_and_inbox_cost_currency.sql`
(recheck its sequence immediately before implementation). Add profile and trip
currency codes plus a nullable editable currency code for imported item estimates.
Backfill existing profile/trip codes to USD; treat existing draft estimates as USD.
Unknown newly interpreted currency remains null until the user selects one.
The supported list supplies display precision for converter results only; existing
cost inputs and stored trip costs retain the application's current two-decimal
precision and are never rounded during a trip-currency change.

**Testing**: Existing API xUnit tests and Database xUnit/Testcontainers tests.
Build the Web project but do not author or run automated UI/bUnit or E2E tests;
the user will manually verify the UI with their own login. Tests for provider
parsing, API validation, database migration/persistence, and authorization remain
in scope.

**Target Platform**: Existing authenticated Blazor web application and container
deployment.

**Performance Goals**: No provider request while loading profiles, trips, or
Inbox drafts. One provider request per explicit conversion. No database lookups
or writes for converter quotes.

**Constraints**: Preserve claim-derived identity, owner-scoped SQL, parameterized
Dapper queries, cancellation propagation, current collaborators' edit permissions,
legacy USD values, current total membership, current two-decimal cost storage,
and forward-only migrations. A trip-currency update with costs must be checked
and written atomically; no cost amount is recalculated.

**Project Type**: Brownfield multi-project .NET application with Minimal API,
Blazor Web, shared contracts, and PostgreSQL/Dapper.

**Explicit exclusions**: Home-region selection; independent per-item/leg
currencies; conversion refresh; original-cost provenance; quote
snapshots or rate history; background provider calls; new total rules; email
leg/travel-cost currency changes; automated browser/UI testing.

## Constitution Check

| Principle | Result | Plan evidence |
|---|---|---|
| I. Trip-planning domain | PASS | Currency labels support trip planning; no payment processing. |
| II. .NET Application Stack | PASS | Existing .NET 10, Blazor, and Aspire composition remain unchanged. |
| III. Minimal API Vertical Slices | PASS | Profile, trip, converter, and Inbox API changes remain in their existing feature slices. |
| IV. PostgreSQL with Dapper | PASS | Additive SQL migration and existing repository patterns only. |
| V. Container App Readiness | PASS | Provider origin is fixed; no local-only dependency or required secret. |
| User isolation and authorization | PASS | Profile remains claim-scoped; trip/draft operations reuse existing access checks. |
| Small independently verifiable increments | PASS | Profile, trip, converter, and Inbox review are separate story phases. |
| Scope discipline | PASS | No stored conversion history, automated repricing, or UI/E2E test work. |

No constitutional exceptions.

## Applied Guidelines

- Reuse the existing `TimezoneSelect` searchable-input behavior and profile field
  layout; do not refactor timezone selection.
- Keep API handlers thin, validate at request boundaries, and move database work
  through the existing Dapper repositories.
- Use the existing `TripCommandRepository` transaction/lock pattern for checking
  whether costs exist during a trip-currency change.
- Reuse existing draft update, ownership, confirmation, and item validation paths.
- No matching framework migration guidelines apply; this is an additive feature,
  not a framework migration or application rewrite.

## Implementation Steps

### Phase 1: Setup

The solution, test projects, migration runner, and feature directory already
exist; no scaffolding or project setup is needed.

### Phase 2: Foundational Currency Support

#### Step 2.1: Shared supported-currency catalog and contracts

- **Requirements**: REQ-001, REQ-002, REQ-006, REQ-009
- **Design inputs**: [spec.md](spec.md), `.specify/memory/constitution.md`
- **Description**: Add an immutable shared snapshot of currency codes listed by
  Frankfurter v2, with display names and CLDR fraction-digit precision. Include
  non-fiat units returned by the provider; do not add country/region metadata or
  a database catalog. Share conversion request/result DTOs between Web and API.
  API validation and UI options use the same catalog. Catalog changes are
  ordinary reviewed code changes and do not trigger provider calls while the UI
  renders.

#### Step 2.2: Add the minimal additive currency migration

- **Requirements**: REQ-002, REQ-003, REQ-010, REQ-011, REQ-012
- **Design inputs**: [spec.md](spec.md), [data-model.md](data-model.md); existing schema scripts through
  `027_trip_note_length.sql`; current profile, trip, and draft SQL.
- **Description**: Add profile default and trip currency codes with USD defaults.
  Add nullable `estimated_cost_currency_code` for pending Inbox item estimates.
  Backfill existing estimates to USD. Keep importer-unknown currency null.
  Use existing numeric columns without widening them, add supported currency
  validation at the API boundary, and do not create quote/provenance tables.

### Phase 3: US1 - Save a Default Currency

#### Step 3.1: Persist and validate the profile preference

- **Requirements**: REQ-001, REQ-003, REQ-009, REQ-010
- **Design inputs**: [spec.md](spec.md); existing
  `UserProfileContracts`, `UpdateProfileEndpoint`, `UserProfileRepository`.
- **Description**: Extend profile response/update contracts and repository SQL.
  Validate the selected code against the shared catalog. Preserve existing profile
  update semantics, claim-scoped identity, and USD for users without a saved code.

#### Step 3.2: Add the searchable profile selector

- **Requirements**: REQ-001
- **Design inputs**: Existing `TimezoneSelect.razor` and
  `Components/Pages/Profile.razor`.
- **Description**: Add a focused searchable currency selector displaying code
  and name. Integrate it into the profile save flow. Do not add home-region
  suggestions or automated UI tests.

### Phase 4: US2 - Choose the Currency Tracked by a Trip

#### Step 4.1: Persist trip currency and enforce the cost-change warning

- **Requirements**: REQ-002, REQ-003, REQ-005, REQ-009, REQ-010
- **Design inputs**: Existing trip contracts, `CreateTripEndpoint`,
  `UpdateTripEndpoint`, `TripCommandRepository`, and SQL scripts.
- **Description**: Add optional currency to trip creation/update contracts.
  Creation uses the profile default when omitted by a legacy client and USD only
  when no profile value exists. Update verifies the code. When a currency change
  is requested, check under the existing trip mutation lock whether any item
  estimate or leg travel cost is non-null (zero counts). Require explicit
  confirmation if costs exist. Save only the trip code; never recalculate a cost.
  Preserve current authorization (owner/collaborator can edit; viewer cannot).

#### Step 4.2: Integrate trip form and currency-aware displays

- **Requirements**: REQ-002, REQ-003, REQ-004, REQ-005
- **Design inputs**: Existing `TripForm.razor`, New/Edit trip pages,
  `MoneyFormatting`, trip detail/timeline projections, print formatting.
- **Description**: Preselect the profile default on trip creation and the saved
  currency on edit. Show a clear confirmation warning only when changing currency
  while costs exist. Display all existing trip costs and totals with the trip
  code; retain existing values, precision, and total inclusion behavior in details,
  timeline, and print views.

### Phase 5: US3 - Use a Basic Currency Converter

#### Step 5.1: Implement a non-persistent conversion API

- **Requirements**: REQ-006, REQ-007, REQ-008, REQ-009
- **Design inputs**: [spec.md](spec.md); existing API HTTP-client registration
  and error conventions.
- **Description**: Add one authenticated conversion endpoint and a small
  `HttpClient` adapter for the fixed Frankfurter v2 public rate endpoint.
  Validate supported source/target codes, nonnegative bounded amount, and
  provider response pair/rate/date. Calculate with decimal arithmetic and round
  to the target catalog's display precision. Handle identical codes and zero
  without claiming an external rate. Return an indicative-rate notice and
  effective rate date. Apply a bounded request timeout and report unavailable
  rates explicitly. Do not persist requests, quotes, or results.

#### Step 5.2: Add the standalone converter page

- **Requirements**: REQ-006, REQ-007, REQ-008, REQ-014
- **Design inputs**: Existing Blazor page, navigation, and typed API-client patterns.
- **Description**: Add the standalone converter route and navigation entry. Provide
  amount/source/target input, Convert, input-change result invalidation, rate date,
  indicative/fees notice, and a readable failure state. Support opening with an
  Inbox draft's values and an explicit action that returns/applies a result to the
  unsaved draft. Keep that handoff transient in the current client flow; do not add
  a server-side saved quote or monetary record.

  Reuse the converter's API and cancellation/error behavior in a compact
  presentation beneath item-estimate and travel-leg cost inputs. Display the
  trip currency code beside each cost, allow source-currency selection, and fix
  the target to the trip currency. Apply only representable two-decimal results
  to unsaved form state, notify validation and the navigation guard, and preserve
  normal save/cancel behavior. The standalone presentation remains unchanged.

#### Step 5.3: Verify converter behavior without UI/E2E tests

- **Requirements**: REQ-006, REQ-007, REQ-008
- **Design inputs**: Existing API xUnit test conventions.
- **Description**: Add API/service tests for valid provider responses, incorrect
  pairs, malformed/unavailable provider responses, timeout/cancellation, rounding,
  zero and same-currency inputs, invalid amounts, and proof that requests create
  no monetary persistence.

### Phase 6: US4 - Review an Interpreted Inbox Item Cost

#### Step 6.1: Recognize and preserve a suggested item estimate

- **Requirements**: REQ-011, REQ-012
- **Design inputs**: Existing `EmailParserService`, email ingestion contracts,
  `ParsedItemDraftRepository`, and draft SQL.
- **Description**: Extend item recognition to return an optional estimated amount
  and a separately interpreted currency code. Prompt the recognizer not to infer
  currency from venue or user location; normalize only a valid catalog code.
  Preserve amount and nullable interpreted currency on the pending draft and
  round-trip them through draft insert/list/read/update mappings. Keep existing
  transportation-leg travel-cost behavior unchanged; this scope concerns itinerary
  item estimates.

#### Step 6.2: Review the suggestion and apply converter results to draft state

- **Requirements**: REQ-012, REQ-013, REQ-014
- **Design inputs**: Existing `DraftEditForm.razor`, `EditDraft.razor`,
  `IEmailIngestionApiClient`, trip selection, and the standalone converter.
- **Description**: Show the interpreted amount and currency as an untrusted
  suggestion. Let the traveler edit amount and currency. Use the assigned trip
  currency as the required accepted denomination, or the profile default if no
  trip is selected. If currency is unknown/ambiguous, require explicit selection.
  Provide a transient handoff to the standalone converter and an explicit apply
  action that updates only the unsaved draft form. Changing trip assignment must
  not convert or relabel the amount.

#### Step 6.3: Enforce reviewed currency at confirmation

- **Requirements**: REQ-013, REQ-015, REQ-016
- **Design inputs**: Existing `UpdateDraftEndpoint`, `ConfirmDraftEndpoint`,
  `TrackedItemValidator`, draft command/repository, and item confirmation
  transaction.
- **Description**: Require each nonblank estimated amount to have a supported,
  explicit currency. Before item confirmation, resolve the selected trip's
  current currency and reject a draft whose final amount is not in that currency.
  Save the reviewed numeric amount unchanged through the existing idempotent
  transaction. Do not automatically convert, silently relabel, or persist the
  converter result before the normal update/confirm request.

#### Step 6.4: Verify imported item cost behavior

- **Requirements**: REQ-011, REQ-012, REQ-013, REQ-014, REQ-015, REQ-016
- **Design inputs**: Existing API and database test fixtures for email ingestion,
  draft updates, and confirmation.
- **Description**: Add non-UI tests for recognized amount/currency separation,
  unknown currency review, persistence/readback, changed trip denomination,
  mismatch rejection, successful reviewed confirmation, discard, idempotent retry,
  and no trip write on failed/canceled draft actions.

### Phase 7: Cross-Cutting Validation

#### Step 7.1: Run targeted non-UI verification and prepare manual review

- **Requirements**: REQ-001, REQ-002, REQ-003, REQ-004, REQ-005, REQ-006, REQ-007, REQ-008, REQ-009, REQ-010, REQ-011, REQ-012, REQ-013, REQ-014, REQ-015, REQ-016
- **Design inputs**: [spec.md](spec.md), implementation steps above.
- **Description**: Run focused API and database tests and the Release solution
  build. Do not run E2E or automated UI tests. Provide the user a short manual
  checklist for profile selection, new/edit trip currency, the cost-change
  warning, converter failure/success, and Inbox review/apply/accept behavior.
  Record any skipped or unverified checks honestly.

## Project Structure

```text
src/
  TripPlanner.Contracts/
    Currencies/CurrencyContracts.cs                 # new shared catalog and converter DTOs
    Profile/UserProfileContracts.cs                 # add profile currency
    Trips/TripMutationContracts.cs                  # add trip currency/confirmation
    Trips/TripContracts.cs                           # expose saved trip currency
    EmailIngestion/EmailIngestionContracts.cs        # add draft cost currency
  TripPlanner.Api/
    Features/Currencies/                             # new catalog validation/provider/endpoint
    Features/UserProfiles/                            # profile validation/update
    Features/Trips/                                   # create/update currency rules
    Features/EmailIngestion/                          # recognize/update/confirm item estimate
  TripPlanner.Database/
    Scripts/Schema/028_currency_preferences_and_inbox_cost_currency.sql
    Scripts/Commands/UserProfiles/
    Scripts/Commands/Trips/
    Scripts/Commands/EmailIngestion/
    Scripts/Queries/UserProfiles/
    Scripts/Queries/Trips/
    Scripts/Queries/EmailIngestion/
    UserProfiles/ UserProfileRepository.cs
    Trips/ TripCommandRepository.cs TripReadRepository.cs
    EmailIngestion/ ParsedItemDraftRepository.cs
  TripPlanner.Web/
    Components/Shared/CurrencySelect.razor           # new searchable selector
    Components/Currencies/CurrencyConverter.razor    # new converter
    Components/Pages/Currencies/                    # new standalone converter page
    Components/Pages/Profile.razor
    Components/Trips/TripForm.razor
    Components/TripItems/                             # currency-aware cost labels
    Components/EmailIngestion/DraftEditForm.razor
    Features/Trips/MoneyFormatting.cs
tests/
  TripPlanner.Api.Tests/Currencies/
  TripPlanner.Api.Tests/UserProfiles/
  TripPlanner.Api.Tests/EmailIngestion/
  TripPlanner.Database.Tests/Currencies/
  TripPlanner.Database.Tests/UserProfiles/
  TripPlanner.Database.Tests/EmailIngestion/
```

## Testing Strategy

- **appType**: Mixed authenticated API and server-rendered/interactive web UI.
- **Critical user journeys**:
  1. Save and reload a profile default while isolating another user's profile.
  2. Create/edit a trip using profile/saved currency; confirm warning leaves amounts
     unchanged; verify display and print currency labels.
  3. Convert a valid amount and observe rate date/notice; reject bad/unavailable
     pairs without persisting anything.
  4. Review an Inbox item estimate, require explicit currency for ambiguous
     suggestions, apply a conversion to draft state, and confirm only a matching
     trip-currency amount.
- **primaryValidationStack**: Existing xUnit unit/API tests; Testcontainers
  PostgreSQL for migration and repository semantics; Release solution build.
- **fallbackMatrix**:
  - `infra-tier`: Testcontainers with PostgreSQL using Docker (Docker was available
    during planning) → no fallback to SQLite for PostgreSQL-specific behavior;
    report unavailable Docker as an unverified DB integration gate.
  - `browser-tier`: Automated browser/UI test tier is intentionally excluded by
    the user for this iteration; no Playwright or bUnit tests are planned. The
    user manually verifies the rendered UI with their own authenticated login.
- **Environment requirements**: .NET SDK 10.0.402; Docker for real PostgreSQL
  integration tests; outbound HTTPS to the public rate provider only for a manual
  smoke check. Deterministic API tests use fake `HttpMessageHandler` responses.
- **knownGaps**: Automated rendered UI, keyboard, viewport, and authenticated
  browser behavior are not verified in this iteration. Public-provider uptime is
  not a deterministic CI dependency.
- **Test data strategy**: Existing isolated test database fixtures and generated
  user/trip/draft IDs; test-only rate responses; cleanup through existing fixture
  lifecycle. Never use production user/trip data or secrets.
- **Acceptance criteria**: API/database tests prove defaults, validation, identity
  isolation, migration backfill, atomic currency warning behavior, converter
  non-persistence, importer null/known currency handling, and confirmation gates.
  UI acceptance is completed by the user manually; do not claim it from build/tests.
- **Validation review expectations**: Report exact build/test commands, exit codes,
  passed/failed/skipped counts, migration coverage, and all manual/unverified
  scenarios separately.
- **Unit/integration test infrastructure**: Reuse existing xUnit projects,
  `WebApplicationFactory` API fixtures, Testcontainers PostgreSQL and test auth.
  Stub the external currency provider at `HttpMessageHandler`; there is no
  cross-service contract broker, quote database, or new test base project.

## Requirement Mapping

| REQ ID | Description | Plan Items | Implementation Evidence |
|---|---|---|---|
| REQ-001 | Save a searchable profile currency default | 2.1, 3.1, 3.2 | `CurrencyContracts.cs`, profile contracts/API/repository, `CurrencySelect.razor`, `Profile.razor` |
| REQ-002 | Default and select trip currency | 2.1, 2.2, 4.1, 4.2 | Trip request/response, trip command/read repositories, `TripForm.razor` |
| REQ-003 | Keep trip currency independent of profile/participants | 2.2, 3.1, 4.1, 4.2 | Profile/trip migration, owner-scoped trip persistence and detail responses |
| REQ-004 | Label costs/totals/print with trip currency | 4.2 | `MoneyFormatting.cs`, trip detail/timeline/print projections |
| REQ-005 | Warn on currency change with costs; preserve values | 4.1, 4.2 | `UpdateTripEndpoint`, `TripCommandRepository`, `TripForm.razor` |
| REQ-006 | Convert amount between supported currencies | 2.1, 5.1, 5.2, 5.3 | Shared conversion DTO/catalog, currency endpoint/provider, converter page |
| REQ-007 | Show indicative date/fees and provider failures | 5.1, 5.2, 5.3 | Provider validation, converter result/error state, API tests |
| REQ-008 | Converter does not persist monetary data | 5.1, 5.2, 5.3 | Stateless endpoint/provider flow and non-persistence tests |
| REQ-009 | Preserve auth, permissions, identity isolation | 2.1, 3.1, 4.1, 5.1 | API validators/handlers and owner-scoped repositories |
| REQ-010 | Preserve USD legacy profile/trip values | 2.2, 3.1, 4.1 | Forward migration defaults and legacy API behavior |
| REQ-011 | Recognize amount/currency as untrusted suggestions | 2.2, 6.1, 6.4 | Recognition prompt/model, draft persistence and tests |
| REQ-012 | Edit suggestion; require explicit unknown currency | 2.2, 6.1, 6.2, 6.4 | Draft DTO/SQL, `DraftEditForm.razor`, validation tests |
| REQ-013 | Use trip currency or profile default as Inbox target | 6.2, 6.3 | Draft currency target selection and confirmation validation |
| REQ-014 | Explicitly apply standalone result to draft state | 5.2, 6.2 | Transient converter handoff and unsaved form update |
| REQ-015 | Confirm only traveler-reviewed trip-currency amount | 6.3, 6.4 | `ConfirmDraftEndpoint`, item confirmation transaction, API/DB tests |
| REQ-016 | Cancel/discard/failure causes no trip cost write | 6.3, 6.4 | Existing draft confirmation boundary and transactional tests |

## Task Breakdown

### Phase 1: Setup

The existing solution and project structure are already initialized; no scaffold
task is required.

### Phase 2: Foundational Currency Support

- [ ] T001 [Plan:2.1] Add API tests for the supported currency set, code validation, and display precision in `tests/TripPlanner.Api.Tests/Currencies/CurrencyCatalogTests.cs`.
- [ ] T002 [Plan:2.1] Add the immutable shared provider-currency catalog and converter request/result contracts in `src/TripPlanner.Contracts/Currencies/CurrencyContracts.cs`.
- [ ] T003 [Plan:2.2] Add migration tests for USD defaults, legacy draft estimate backfill, and nullable unknown currency in `tests/TripPlanner.Database.Tests/Currencies/CurrencyPreferenceMigrationTests.cs`.
- [ ] T004 [Plan:2.2] Add the forward-only profile/trip/draft currency migration in `src/TripPlanner.Database/Scripts/Schema/028_currency_preferences_and_inbox_cost_currency.sql`.
- [ ] T005 [Plan:2.2] Expose the saved trip currency in the shared trip-detail contract and explicit read mappings/queries in `src/TripPlanner.Contracts/Trips/TripContracts.cs`, `src/TripPlanner.Database/Trips/TripReadRepository.cs`, and `src/TripPlanner.Database/Scripts/Queries/Trips/GetTripDetail.sql`.

### Phase 3: US1 - Save a Default Currency

- [ ] T006 [US1] [Plan:3.1] Add profile currency API and persistence tests for save/read, invalid codes, legacy USD, user isolation, and unchanged existing trip currencies in `tests/TripPlanner.Api.Tests/UserProfiles/CurrencyPreferenceTests.cs` and `tests/TripPlanner.Database.Tests/UserProfiles/CurrencyPreferenceRepositoryTests.cs`.
- [ ] T007 [US1] [Plan:3.1] Add profile currency contract, validation, endpoint mapping, and persistence in `src/TripPlanner.Contracts/Profile/UserProfileContracts.cs`, `src/TripPlanner.Api/Features/UserProfiles/UserProfileValidator.cs`, `src/TripPlanner.Api/Features/UserProfiles/UpdateProfileEndpoint.cs`, `src/TripPlanner.Database/UserProfiles/UserProfileRepository.cs`, `src/TripPlanner.Database/Scripts/Commands/UserProfiles/UpdateUserProfile.sql`, and `src/TripPlanner.Database/Scripts/Queries/UserProfiles/GetUserProfile.sql`.
- [ ] T008 [US1] [Plan:3.2] Add the searchable currency selector and profile save/load integration in `src/TripPlanner.Web/Components/Shared/CurrencySelect.razor` and `src/TripPlanner.Web/Components/Pages/Profile.razor` without adding automated UI tests.

### Phase 4: US2 - Choose the Currency Tracked by a Trip

- [ ] T009 [US2] [Plan:4.1] Add API and PostgreSQL tests for profile-default trip creation, cost-preserving currency changes, missing confirmation, zero costs, and permission boundaries in `tests/TripPlanner.Api.Tests/Trips/TripCurrencyTests.cs` and `tests/TripPlanner.Database.Tests/Trips/TripCurrencyTests.cs`.
- [ ] T010 [US2] [Plan:4.1] Add trip currency request validation and repository create/update logic, checking cost existence under the existing trip mutation transaction in `src/TripPlanner.Contracts/Trips/TripMutationContracts.cs`, `src/TripPlanner.Api/Features/Trips/CreateTrip/CreateTripEndpoint.cs`, `src/TripPlanner.Api/Features/Trips/UpdateTrip/UpdateTripEndpoint.cs`, `src/TripPlanner.Api/Features/Trips/UpdateTrip/UpdateTripValidator.cs`, `src/TripPlanner.Database/Trips/TripCommandRepository.cs`, `src/TripPlanner.Database/Scripts/Commands/Trips/InsertTrip.sql`, and `src/TripPlanner.Database/Scripts/Commands/Trips/UpdateTrip.sql`.
- [ ] T011 [US2] [Plan:4.2] Preselect profile/saved trip currency and require explicit warning confirmation when costs exist in `src/TripPlanner.Web/Components/Trips/TripForm.razor`, `src/TripPlanner.Web/Components/Pages/Trips/NewTrip.razor`, and `src/TripPlanner.Web/Components/Pages/Trips/EditTrip.razor`.
- [ ] T012 [US2] [Plan:4.2] Format existing cost, total, timeline, and printable values with the saved trip currency without changing total rules in `src/TripPlanner.Web/Features/Trips/MoneyFormatting.cs`, `src/TripPlanner.Web/Features/Trips/TripPrintFormatting.cs`, `src/TripPlanner.Web/Components/Trips/TripItineraryTable.razor`, `src/TripPlanner.Web/Components/Trips/TripPrintDocument.razor`, and existing trip/timeline projections.

### Phase 5: US3 - Use a Basic Currency Converter

- [ ] T013 [US3] [Plan:5.3] Add deterministic API tests for rate parsing, pair validation, amount validation, rounding, same-currency/zero inputs, timeout, and provider errors in `tests/TripPlanner.Api.Tests/Currencies/CurrencyConversionTests.cs`.
- [ ] T014 [US3] [Plan:5.1] Add the stateless conversion endpoint, request validation, decimal calculation, and fixed-origin Frankfurter `HttpClient` adapter in `src/TripPlanner.Api/Features/Currencies/CurrencyEndpointRouteBuilderExtensions.cs` and `src/TripPlanner.Api/Features/Currencies/FrankfurterRateProvider.cs`, and register it in `src/TripPlanner.Api/Extensions/WebApplicationBuilderExtensions.cs`.
- [ ] T015 [US3] [Plan:5.2] Add the standalone converter page and navigation entry with input invalidation, rate date/notice, explicit apply handoff support, and provider error state in `src/TripPlanner.Web/Components/Currencies/CurrencyConverter.razor`, `src/TripPlanner.Web/Components/Pages/Currencies/CurrencyConverterPage.razor`, and `src/TripPlanner.Web/Components/Layout/NavMenu.razor` without automated UI tests.

### Phase 6: US4 - Review an Interpreted Inbox Item Cost

- [ ] T016 [US4] [Plan:6.1] Add recognizer/parser tests for known, missing, malformed, and unsupported item-estimate currency without location guessing in `tests/TripPlanner.Api.Tests/EmailIngestion/ParsedItemCurrencyRecognitionTests.cs`.
- [ ] T017 [US4] [Plan:6.1] Extend email recognition, draft contracts, insert/read/update/merge SQL, and repository mappings for suggested item estimate currency in `src/TripPlanner.Api/Features/EmailIngestion/EmailParserService.cs`, `src/TripPlanner.Api/Features/EmailIngestion/DraftReRecognitionService.cs`, `src/TripPlanner.Contracts/EmailIngestion/EmailIngestionContracts.cs`, `src/TripPlanner.Database/EmailIngestion/IParsedItemDraftRepository.cs`, `src/TripPlanner.Database/EmailIngestion/ParsedItemDraftRepository.cs`, `src/TripPlanner.Database/Scripts/Commands/EmailIngestion/InsertParsedItemDraft.sql`, `src/TripPlanner.Database/Scripts/Commands/EmailIngestion/UpdateParsedItemDraft.sql`, `src/TripPlanner.Database/Scripts/Commands/EmailIngestion/MergeParsedItemDraftRecognition.sql`, `src/TripPlanner.Database/Scripts/Queries/EmailIngestion/GetParsedItemDrafts.sql`, and `src/TripPlanner.Database/Scripts/Queries/EmailIngestion/GetParsedItemDraftById.sql`.
- [ ] T018 [US4] [Plan:6.2] Show the interpreted amount/currency, allow amount and currency edits, select trip/default review currency, and explicitly apply converter output only to unsaved draft state in `src/TripPlanner.Web/Components/EmailIngestion/DraftEditForm.razor` and `src/TripPlanner.Web/Components/Pages/EmailIngestion/EditDraft.razor` without automated UI tests.
- [ ] T019 [US4] [Plan:6.4] Add confirmation tests that reject missing/mismatched draft currency and verify successful matching-currency confirmation in `tests/TripPlanner.Api.Tests/EmailIngestion/ParsedItemCurrencyConfirmationTests.cs`.
- [ ] T020 [US4] [Plan:6.3] Require a supported final currency matching the selected trip before confirming a nonblank estimate, and preserve the existing idempotent item-creation transaction in `src/TripPlanner.Api/Features/EmailIngestion/UpdateDraftEndpoint.cs`, `src/TripPlanner.Api/Features/EmailIngestion/ConfirmDraftEndpoint.cs`, and `src/TripPlanner.Database/TripItems/TripItemRepository.cs`.
- [ ] T021 [US4] [Plan:6.4] Add PostgreSQL persistence and no-write-on-discard/failure tests for draft currency and item confirmation in `tests/TripPlanner.Database.Tests/EmailIngestion/ParsedItemCurrencyTests.cs`.

### Phase 7: Cross-Cutting Validation

- [ ] T022 [Plan:7.1] Run the Release solution build and focused API/Database test projects, record exit codes and counts, and provide the user with a manual UI verification checklist; do not run E2E or UI tests.

## Complexity Tracking

No constitutional violations or new infrastructure are proposed.
