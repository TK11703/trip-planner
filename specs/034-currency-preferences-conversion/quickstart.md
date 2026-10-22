# Validation Guide: Currency Preferences and Conversion

> **SUPERSEDED - DO NOT EXECUTE.** This guide covers the discarded expanded
> implementation and automated browser validation. The current plan excludes
> automated UI/E2E tests; see [spec.md](spec.md) and [plan.md](plan.md).

**Status**: Implementation-time instructions, not executed feature evidence.

**Related**: [plan](plan.md), [data model](data-model.md), [HTTP contract](contracts/currency-api.md), [UI contract](contracts/currency-ui.md).

## 1. Prerequisites and safety

- .NET 10 SDK, functional Docker, existing restored dependencies and configured local AppHost authentication.
- Testcontainers image `pgvector/pgvector:pg16` for real PostgreSQL semantics.
- Existing Microsoft.Playwright .NET test project and Chromium. Reuse its driver; no npm package or second E2E framework.
- Isolated owner, collaborator, viewer and unrelated-user test identities; never use production trips or copy secrets into source.
- Deterministic FX HttpMessageHandler/server fixtures for integration tests. Public-provider access is a separate optional smoke check, not required for deterministic CI.
- Only use fixture-owned databases and IDs. Do not apply the planned migration to a shared/production database from this guide.

Planning observed Docker 29.8.2 responding, Node v22.20.0 and .NET SDK 10.0.402. Browser binaries, authenticated test sessions and application startup were not verified.

## 2. Baseline and focused tests

Run the pre-change baseline before implementing source changes. CI's canonical commands are:

```powershell
dotnet build TripPlanner.slnx -c Release
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
dotnet test TripPlanner.slnx -c Release --no-build --verbosity normal
if ($LASTEXITCODE -ne 0) { throw 'Baseline tests failed' }
```

Record pass/fail/skip counts and exit codes. No baseline results are claimed by this planning command.

While implementing, use the smallest combined filter covering the changed slice. Proposed new test names below are design targets; the commands are meaningful only after those tests exist. Zero discovered tests is not PASS.

```powershell
dotnet test tests\TripPlanner.Database.Tests\TripPlanner.Database.Tests.csproj --filter "FullyQualifiedName~Currency|FullyQualifiedName~TimelineQueryTests|FullyQualifiedName~UserProfileRepositoryTests"
dotnet test tests\TripPlanner.Api.Tests\TripPlanner.Api.Tests.csproj --filter "FullyQualifiedName~Currency|FullyQualifiedName~ConfirmDraft|FullyQualifiedName~UpdateProfile|FullyQualifiedName~TimelineEndpoint"
dotnet test tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj --filter "FullyQualifiedName~Currency|FullyQualifiedName~MoneyFormatting|FullyQualifiedName~TripPrint|FullyQualifiedName~Profile"
```

Each command needs its own exit-code/count record. Integration tests must use real PostgreSQL; a mock repository is not locking, numeric, migration or owner-isolation evidence. After focused tests pass, repeat the canonical Release build/test command.

## 3. Deterministic data fixtures

Use unique trip/user IDs per test, current UTC fake clock, and provider fixtures returning explicit directional dated rates.

| Fixture | Expected outcome |
|---|---|
| USD trip, assigned item EUR 100 at USD 1.10/EUR, assigned direct USD 25 | Item subtotal USD 135; original EUR 100 retained |
| Same trip, leg travel cost USD 40, unassigned item USD 7 | Overall trip estimate USD 175; leg item subtotal USD 135; unassigned USD 7 excluded |
| Missing and explicit zero estimates | Missing excluded; zero remains recorded and displays as zero |
| JPY source/target | Entry accepts integer money only; conversion rounds final contribution to 0 digits |
| BHD source/target | Entry accepts up to 3 digits; 1.234 valid, 1.2345 invalid |
| USD target, exact unrounded contribution 0.005 | Displayed contribution USD 0.01, half-away-from-zero |
| Two contributions each 0.005 in USD | Total USD 0.02, not rounded aggregate USD 0.01 |
| USD 100 -> EUR at 0.9, trip EUR -> GBP at 0.8 | GBP 72; entry remains USD 100 -> EUR at 0.9 |
| Refresh previous cost at GBP 0.75/USD | GBP 75; entry reset directly USD -> GBP; old trip transition not applied again |
| USD 0.01 -> JPY at 40, then JPY -> USD at 0.025 | Interim displayed JPY 0; final USD 0.01, proving no intermediate-display rounding |
| Provider rate date exactly 7 days old vs 8 days old | First accepted with date visible; second rejected |
| Original/converted amount or transition exceeds allowed range | Explicit failure; no partial write or hidden omission |

All rate numbers above are synthetic arithmetic fixtures, not market facts.

## 4. API and persistence journeys

### A. Preference and trip default

1. As owner A, load Profile Settings; confirm legacy USD, unset country.
2. Select Canada; accept CAD suggestion, then explicitly select EUR and save.
3. Change country and confirm EUR is not overwritten automatically.
4. Reload in another session; create a trip and verify EUR preselection and saved code.
5. Override a second trip to USD; change the profile to CAD. Both trips retain their own codes.
6. User B cannot read/update A's preference. Omitted new profile fields preserve existing values on old-client updates.

### B. Conversion, preserve, refresh and cancel

1. Create a USD item with direct numeric cost; confirm no provider call.
2. Open inline converter; enter EUR 100, Convert at 1.10, review and Apply.
3. Before Save, read persisted state independently: it remains the old value.
4. Save and reopen: USD 110, original EUR 100, dated/source-labelled rate retained.
5. Change fixture rate to 1.20; reload and edit title only. USD 110 and snapshot remain unchanged; provider call count stays unchanged.
6. Refresh -> Apply -> Cancel. Persisted state remains USD 110.
7. Refresh -> Apply -> Save. Persisted USD 120 and provenance change only for this cost.
8. Attempt forged rate/amount, another user's quote, wrong-purpose quote, altered pair/input, expired quote and stale revisions. Every operation fails explicitly without state change.
9. Remove the estimate; confirm nullable provenance clears and totals change. Repeat with zero; zero is retained without provider access.

### C. Trip currency transition and concurrency

1. Seed original USD 100 converted to EUR 90 plus direct EUR and travel costs.
2. Owner selects GBP in basic trip details, previews old-to-new rate and totals.
3. Cancel: metadata/currency/costs remain unchanged.
4. Re-preview; concurrently edit another cost or move an item between assigned/unassigned. Confirming the stale preview returns a conflict, preserves unsaved form fields and makes no partial changes.
5. Obtain another preview, confirm and Save. Verify GBP totals, untouched original entry rate, transition record, activity and revisions in one commit.
6. Repeat through another denomination using a fixture that exposes intermediate rounding. Verify calculations use unrounded contributions.
7. Collaborator may edit ordinary metadata and permitted costs but cannot change denomination; viewer and unrelated users cannot mutate costs.
8. Force a write failure mid-transition; verify metadata, rows, transition and activity all roll back.

### D. Inbox review and acceptance

1. Recognize a supported original EUR item estimate and a separate travel-leg amount. Verify the correct original currencies survive recognition/update/read-back.
2. Choose USD trip; see original currency and inline fixed USD target.
3. Convert and Apply in the form; Accept. Verify original metadata and authoritative USD amount persisted.
4. Repeat with missing/ambiguous currency: acceptance is blocked until explicitly selected or the proposed cost is removed.
5. Change target trip after a preview: original input remains, previous preview cannot apply.
6. Expire the quote between draft Save and Accept: require another preview, retaining the original imported amount.
7. Retry a successful confirmation: same existing item/leg, no duplicate, no new quote or repeated activity.
8. Simulate provider unavailable/malformed/429/timeout and a permission revoked before commit: no confirmed draft or partial itinerary write.

### E. Migration

1. Create a fixture database at the previous ledger state with null, zero and nonzero currency-less item/travel costs.
2. Apply the new migration through DatabaseInitializer.
3. Verify exact existing values remain USD, null versus zero preserved, profile region unset, no invented historical rate date.
4. Restart initializer: no second application; original migration checksums remain unchanged.
5. Verify three-decimal costs on the migrated schema, composite/group constraints, illegal Stay provenance rejection and decimal overflow handling.
6. Test a fresh database bootstrapping every migration as well as the legacy upgrade path.

## 5. Browser startup and execution

Start the application through the existing Aspire composition in a dedicated terminal:

```powershell
dotnet run --project src\TripPlanner.AppHost\TripPlanner.AppHost.csproj
```

Use the actual web URL from Aspire; verify Web/API health/readiness before opening tests. Do not claim successful startup from a live process alone.

Existing harness variables:

```powershell
$env:TRIPPLANNER_E2E_BASEURL = 'https://localhost:<actual-web-port>'
$env:TRIPPLANNER_E2E_STORAGESTATE = 'C:\absolute\private-test-state\owner.json'
dotnet test tests\TripPlanner.E2E.Tests\TripPlanner.E2E.Tests.csproj --filter "FullyQualifiedName~Currency"
```

The new browser fixtures must consume the existing storage-state convention and provide separate collaborator/viewer contexts when needed. Use isolated authenticated sessions; keep state files outside version control. Resolve the actual port/path before running.

If the test reports Chromium missing, use the existing output's Playwright installer (after the project has built), not npm:

```powershell
pwsh tests\TripPlanner.E2E.Tests\bin\Debug\net10.0\playwright.ps1 install chromium
```

Do not install browsers preemptively during planning or hide an installation failure. An unavailable app/auth/browser means unverified browser coverage, not a passing feature.

Required browser files/journeys:

- `CurrencyPreferenceFlowTests`: search by USD, dollar and Canada; Arrow/Enter select; Escape restore; save/reload; new-trip default and owner/collaborator basic-details behavior.
- `CurrencyCostFlowTests`: direct numeric input, inline source/fixed target, Convert/Apply/Save, refresh/cancel and refresh/save, recognized import and unresolved source feedback.
- `CurrencyTripConversionFlowTests`: owner confirmation, stale preview conflict, standalone tool/navigation and comparison of timeline/detail/print codes and values.

At desktop and 360px, assert actual element geometry and `scrollWidth <= clientWidth`, keyboard focus after opening/closing, result/status announcements and long-currency-name layout. A screenshot alone is not proof of these thresholds. Verify no geolocation permission prompt, no lost form values after a quote error, and no obsolete async result under changed inputs.

## 6. Provider smoke check

Optional, separate from CI arithmetic fixtures: call the public provider with currency codes only, using its documented v2 response shape. Confirm a matching pair row, valid date, positive decimal coefficient and optional provider keys. Do not assert a hard-coded market rate or promise a changed quote after Refresh.

Failure must be recorded as live-provider unavailable, not hidden behind a successful fixture response. Never send an amount, user location, email, itinerary or credential to the provider.

## 7. Evidence and completion

For every tier report exact command, exit code, pass/fail/skip counts and tested boundaries. Zero/non-discovered tests and skipped authenticated flows are not PASS. Keep logs/screenshots/traces free of personal information; use session artifacts for evidence rather than creating unrelated tracked reports.

Record:

```text
environment: Docker / SDK / browser / app / authenticated-session availability
startup: PASS | FAIL | UNVERIFIED, command and readiness signal
integration: PASS | FAIL | UNVERIFIED, exit code and counts
browser: PASS | FAIL | UNVERIFIED, exit code and counts
provider-smoke: PASS | FAIL | NOT RUN, separate from fixture evidence
known-gaps: SQL, browser, provider, or auth limitations by capability
overall: PASS | FAIL | NEEDS_SIGNOFF
```

The feature is ready only when SC-001 through SC-008 have evidence, all relevant role/isolation and failure cases pass, and no unresolved partial-write/rounding/denomination defect remains. Implementation reviewers must compare this plan with the actual tests, not infer correctness from file presence or prose checklists.
