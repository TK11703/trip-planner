# Tasks: Currency Preferences, Conversion, and Inbox Review

**Source**: [spec.md](spec.md) and the current [plan.md](plan.md)

**Scope**: The four simplified user stories only. Older expanded task lists and
their completion marks were superseded; none of them authorize extra work.

## Execution Notes

- The existing solution, projects, test infrastructure, and migration runner are
  already present; no setup or package tasks are needed.
- Complete tasks in phase order. Within a phase, separate test and implementation
  tasks may proceed in parallel when their file scopes do not conflict.
- Keep automated API and PostgreSQL tests in scope. Do not add or run automated
  UI, bUnit, browser, or E2E tests; the user will manually verify the UI.
- Recheck the current schema migration number before creating the planned `028_`
  migration.
- Trip-leg travel-cost currency changes, automatic conversion, conversion
  provenance/history, and changes to existing cost values are out of scope.

## Phase 1: Setup

The solution and project structure are already initialized; no setup task is
required.

## Phase 2: Foundational Currency Support

- [X] T001 [P] [Plan:2.1] Add API tests for the supported currency set, code validation, and display precision in `tests/TripPlanner.Api.Tests/Currencies/CurrencyCatalogTests.cs`.
- [X] T002 [Plan:2.1] Add the immutable shared provider-currency catalog and converter request/result contracts in `src/TripPlanner.Contracts/Currencies/CurrencyContracts.cs`.
- [X] T003 [P] [Plan:2.2] Add migration tests for USD defaults, legacy draft estimate backfill, and nullable unknown currency in `tests/TripPlanner.Database.Tests/Currencies/CurrencyPreferenceMigrationTests.cs`.
- [X] T004 [Plan:2.2] Add the forward-only profile/trip/draft currency migration in `src/TripPlanner.Database/Scripts/Schema/028_currency_preferences_and_inbox_cost_currency.sql`.
- [X] T005 [Plan:2.2] Expose the saved trip currency in the shared trip-detail contract and explicit read mappings/queries in `src/TripPlanner.Contracts/Trips/TripContracts.cs`, `src/TripPlanner.Database/Trips/TripReadRepository.cs`, and `src/TripPlanner.Database/Scripts/Queries/Trips/GetTripDetail.sql`.

## Phase 3: US1 - Save a Default Currency

- [X] T006 [US1] [Plan:3.1] Add profile currency API and persistence tests for save/read, invalid codes, legacy USD, user isolation, and unchanged existing trip currencies in `tests/TripPlanner.Api.Tests/UserProfiles/CurrencyPreferenceTests.cs` and `tests/TripPlanner.Database.Tests/UserProfiles/CurrencyPreferenceRepositoryTests.cs`.
- [X] T007 [US1] [Plan:3.1] Add profile currency contract, validation, endpoint mapping, and persistence in `src/TripPlanner.Contracts/Profile/UserProfileContracts.cs`, `src/TripPlanner.Api/Features/UserProfiles/UserProfileValidator.cs`, `src/TripPlanner.Api/Features/UserProfiles/UpdateProfileEndpoint.cs`, `src/TripPlanner.Database/UserProfiles/UserProfileRepository.cs`, `src/TripPlanner.Database/Scripts/Commands/UserProfiles/UpdateUserProfile.sql`, and `src/TripPlanner.Database/Scripts/Queries/UserProfiles/GetUserProfile.sql`.
- [X] T008 [US1] [Plan:3.2] Add the searchable currency selector and profile save/load integration in `src/TripPlanner.Web/Components/Shared/CurrencySelect.razor` and `src/TripPlanner.Web/Components/Pages/Profile.razor`; do not add automated UI tests.

## Phase 4: US2 - Choose the Currency Tracked by a Trip

- [X] T009 [US2] [Plan:4.1] Add API and PostgreSQL tests for profile-default trip creation, cost-preserving currency changes, missing confirmation, zero costs, and permission boundaries in `tests/TripPlanner.Api.Tests/Trips/TripCurrencyTests.cs` and `tests/TripPlanner.Database.Tests/Trips/TripCurrencyTests.cs`.
- [X] T010 [US2] [Plan:4.1] Add trip currency request validation and repository create/update logic, checking cost existence under the existing trip mutation transaction in `src/TripPlanner.Contracts/Trips/TripMutationContracts.cs`, `src/TripPlanner.Api/Features/Trips/CreateTrip/CreateTripEndpoint.cs`, `src/TripPlanner.Api/Features/Trips/UpdateTrip/UpdateTripEndpoint.cs`, `src/TripPlanner.Api/Features/Trips/UpdateTrip/UpdateTripValidator.cs`, `src/TripPlanner.Database/Trips/TripCommandRepository.cs`, `src/TripPlanner.Database/Scripts/Commands/Trips/InsertTrip.sql`, and `src/TripPlanner.Database/Scripts/Commands/Trips/UpdateTrip.sql`.
- [X] T011 [US2] [Plan:4.2] Preselect profile/saved trip currency and require explicit warning confirmation when costs exist in `src/TripPlanner.Web/Components/Trips/TripForm.razor`, `src/TripPlanner.Web/Components/Pages/Trips/NewTrip.razor`, and `src/TripPlanner.Web/Components/Pages/Trips/EditTrip.razor`.
- [X] T012 [US2] [Plan:4.2] Format existing cost, total, timeline, and printable values with the saved trip currency without changing total rules in `src/TripPlanner.Web/Features/Trips/MoneyFormatting.cs`, `src/TripPlanner.Web/Features/Trips/TripPrintFormatting.cs`, `src/TripPlanner.Web/Components/Trips/TripItineraryTable.razor`, `src/TripPlanner.Web/Components/Trips/TripPrintDocument.razor`, and existing trip/timeline projections.

## Phase 5: US3 - Use a Basic Currency Converter

- [X] T013 [US3] [Plan:5.3] Add deterministic API tests for rate parsing, pair validation, amount validation, rounding, same-currency/zero inputs, timeout, and provider errors in `tests/TripPlanner.Api.Tests/Currencies/CurrencyConversionTests.cs`.
- [X] T014 [US3] [Plan:5.1] Add the stateless conversion endpoint, request validation, decimal calculation, and fixed-origin Frankfurter `HttpClient` adapter in `src/TripPlanner.Api/Features/Currencies/CurrencyEndpointRouteBuilderExtensions.cs` and `src/TripPlanner.Api/Features/Currencies/CurrencyRateProvider.cs`, and register it in `src/TripPlanner.Api/Extensions/WebApplicationBuilderExtensions.cs`.
- [X] T015 [US3] [Plan:5.2] Add the standalone converter page and navigation entry with input invalidation, rate date/notice, explicit apply handoff support, and provider error state in `src/TripPlanner.Web/Components/Currencies/CurrencyConverter.razor`, `src/TripPlanner.Web/Components/Pages/Currencies/CurrencyConverterPage.razor`, and `src/TripPlanner.Web/Components/Layout/NavMenu.razor`; do not add automated UI tests.

## Phase 6: US4 - Review an Interpreted Inbox Item Cost

- [X] T016 [US4] [Plan:6.1] Add recognizer/parser tests for known, missing, malformed, and unsupported item-estimate currency without location guessing in `tests/TripPlanner.Api.Tests/EmailIngestion/ParsedItemCurrencyRecognitionTests.cs`.
- [X] T017 [US4] [Plan:6.1] Extend email recognition, draft contracts, insert/read/update/merge SQL, and repository mappings for suggested item estimate currency in `src/TripPlanner.Api/Features/EmailIngestion/EmailParserService.cs`, `src/TripPlanner.Api/Features/EmailIngestion/DraftReRecognitionService.cs`, `src/TripPlanner.Contracts/EmailIngestion/EmailIngestionContracts.cs`, `src/TripPlanner.Database/EmailIngestion/IParsedItemDraftRepository.cs`, `src/TripPlanner.Database/EmailIngestion/ParsedItemDraftRepository.cs`, `src/TripPlanner.Database/Scripts/Commands/EmailIngestion/InsertParsedItemDraft.sql`, `src/TripPlanner.Database/Scripts/Commands/EmailIngestion/UpdateParsedItemDraft.sql`, `src/TripPlanner.Database/Scripts/Commands/EmailIngestion/MergeParsedItemDraftRecognition.sql`, `src/TripPlanner.Database/Scripts/Queries/EmailIngestion/GetParsedItemDrafts.sql`, and `src/TripPlanner.Database/Scripts/Queries/EmailIngestion/GetParsedItemDraftById.sql`.
- [X] T018 [US4] [Plan:6.2] Show the interpreted amount/currency, allow amount and currency edits, select trip/default review currency, and explicitly apply converter output only to unsaved draft state in `src/TripPlanner.Web/Components/EmailIngestion/DraftEditForm.razor` and `src/TripPlanner.Web/Components/Pages/EmailIngestion/EditDraft.razor`; do not add automated UI tests.
- [X] T019 [US4] [Plan:6.4] Add confirmation tests that reject missing/mismatched draft currency and verify successful matching-currency confirmation in `tests/TripPlanner.Api.Tests/EmailIngestion/ParsedItemCurrencyConfirmationTests.cs`.
- [X] T020 [US4] [Plan:6.3] Require a supported final currency matching the selected trip before confirming a nonblank estimate, and preserve the existing idempotent item-creation transaction in `src/TripPlanner.Api/Features/EmailIngestion/UpdateDraftEndpoint.cs`, `src/TripPlanner.Api/Features/EmailIngestion/ConfirmDraftEndpoint.cs`, and `src/TripPlanner.Database/TripItems/TripItemRepository.cs`.
- [X] T021 [US4] [Plan:6.4] Add PostgreSQL persistence and no-write-on-discard/failure tests for draft currency and item confirmation in `tests/TripPlanner.Database.Tests/EmailIngestion/ParsedItemCurrencyTests.cs`.

## Phase 7: Cross-Cutting Validation

- [ ] T022 [Plan:7.1] Run the Release solution build and focused API/Database test projects, record exit codes and counts, and provide the user with a manual UI verification checklist; do not run E2E or UI tests.

## Completion Criteria

- All 22 tasks are complete, with applicable API and PostgreSQL tests passing.
- The Release solution build succeeds.
- Manual UI verification is handed off to the user; no automated UI/E2E result is claimed.
- PostgreSQL integration-test execution remains blocked until Docker is available; the persistent local AppHost database must not be used as a substitute.
