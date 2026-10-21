# Validation Guide: Latest Trip Updates

This is a planned validation procedure, not evidence that the feature is implemented. Specification: [spec.md](spec.md); interfaces: [API](contracts/trip-updates.md) and [Overview widget](contracts/overview-widget.md); persistence: [data model](data-model.md).

## Prerequisites

- .NET 10 SDK and existing restored repository dependencies.
- Functional Docker for the existing real PostgreSQL test fixtures.
- Existing local Aspire/Entra configuration through user secrets/environment providers. Do not print or commit secrets.
- Microsoft.Playwright browser binaries matching the existing E2E package and isolated test identities for owner, collaborator, viewer, and unrelated user.
- No new dependency installation is planned. If a validation command fails specifically for missing restored dependencies/browser binaries, follow that existing tool's restore/install procedure rather than adding packages.

Capability probe from the repository root:

```powershell
dotnet --version
docker info --format '{{.ServerVersion}}'
node --version
```

Planning observations: SDK 10.0.402, Docker daemon 29.8.2, Node v22.20.0. Browser binaries and local authenticated app readiness were not verified.

## Existing focused baseline

```powershell
dotnet test .\tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj --no-restore --filter 'FullyQualifiedName~TripDetailsTableViewTests|FullyQualifiedName~TripDetailsPrintButtonTests' --verbosity minimal
```

Observed before implementation: exit code 0, 42 passed, 0 failed, 0 skipped. This is not the full solution baseline and not new-feature evidence. Some current tests intentionally assert the soon-to-be-removed widgets; update only those expectations during implementation.

## Automated validation after implementation

Use the existing VSTest/xUnit runner and focused feature namespaces. Names below are planned test namespace/class selectors; ensure each command executes a nonzero number of real tests.

```powershell
dotnet test .\tests\TripPlanner.Database.Tests\TripPlanner.Database.Tests.csproj --no-restore --filter 'FullyQualifiedName~TripUpdates' --verbosity minimal
dotnet test .\tests\TripPlanner.Api.Tests\TripPlanner.Api.Tests.csproj --no-restore --filter 'FullyQualifiedName~TripUpdates' --verbosity minimal
dotnet test .\tests\TripPlanner.Web.Tests\TripPlanner.Web.Tests.csproj --no-restore --filter 'FullyQualifiedName~TripUpdates|FullyQualifiedName~TripDetailsTableViewTests|FullyQualifiedName~TripDetailsPrintButtonTests' --verbosity minimal
node --test .\tests\TripPlanner.Web.Tests\TripUpdates\tripUpdates.test.mjs
```

The dependency-free Node tests cover relative-time thresholds, equivalent event-zone offsets, daylight-saving transitions, and timer disposal. Run the Web tests with `--configuration Release` if an active debugger locks the Debug output.

### Persistence and API acceptance matrix

Use unique synthetic identities/trips/drafts per case and the real migrated PostgreSQL fixtures. Clean only records created by the test. Do not assume existing user data.

1. Fresh migration and upgrade of populated pre-feature schema; no fabricated historical rows. Also upgrade a database with the original `026_trip_updates.sql` ledger entry and a 4,000-character Note: its checksum and Note must remain unchanged, while `027_trip_note_length.sql` rejects new 501-character Notes and accepts 500.
2. Trip create/update -> Audit; leg/item create/update/delete -> Leg/Item; share add/change/remove -> Share; each actual change has exactly one entry.
3. Unchanged saves still succeed with zero new activity. Failed validation/access, reads, rejected proposals, and rollback produce zero successful activity.
4. Force activity insertion failure and verify both business mutation and activity roll back. Confirm cancellation also leaves neither partially saved.
5. Note post/reopen, plain-text sanitization, trimmed validation, 500-character boundary, blank/501-character rejection, no itinerary changes.
6. Retry the same Note request UUID with identical text -> same identity, one row; different text -> 409, original unchanged.
7. Confirm both Inbox Planner outcomes through the acceptance route; accepted entity, confirmed reference, and one normal activity commit together with the actual accepting actor. Repeat/concurrently confirm the same draft -> original result, no second entity/activity.
8. Owner/collaborator/viewer/unrelated/signed-out matrix; no actor/owner/category spoofing. Revoke access while entry is pending and verify the trip lock defines an authorized-before/denied-after ordering.
9. At least 30 mixed entries plus more than 100 for pagination; equal recorded timestamps; concurrent inserts; stable cursor traversal, malformed/cross-trip cursor rejection, correct maximum page size, zero N+1 queries.
10. Deleted leg/item -> safe historical summary, no live link. Trip deletion -> no remaining feed access. No raw share member IDs/emails, reservation secrets, audit failures, or other-trip links in responses.
11. Cross-owner queries/commands are rejected in SQL as well as by endpoints. Distinguish authorized empty history from a revoked/missing trip.

Add runnable repository/API test classes that cover these cases, not empty `[Fact]` bodies. API fixture dependencies on directory, AI, email, and search may be isolated; PostgreSQL semantics must not be mocked.

## Browser and user journeys

Run the existing local host using configured secrets:

```powershell
dotnet run --project .\src\TripPlanner.AppHost
```

Use the assigned local URL from Aspire; do not assume a port. Confirm API/Web health before browser flows. Start long-lived local services through the normal managed process tooling, verify readiness, and stop task-owned helpers when validation finishes.

Run the planned executable C# browser flows through the existing project:

```powershell
dotnet test .\tests\TripPlanner.E2E.Tests\TripPlanner.E2E.Tests.csproj --no-restore --filter 'FullyQualifiedName~TripUpdates' --verbosity minimal
```

If matching browser binaries are missing after the chosen test command reports that failure, use the generated script from the built existing project:

```powershell
& .\tests\TripPlanner.E2E.Tests\bin\Debug\net10.0\playwright.ps1 install chromium
```

Do not mark skipped placeholders, intercepted API-only demos, or reference-site screenshots as implemented end-to-end evidence. Browser fixtures must document their app URL and isolated identity setup; missing credentials are a blocker, not a reason to add an authentication bypass.

### Flow A - Notes and authorization

1. Open an owned trip's Overview.
2. Within 60 seconds, type and save a trip Note using only keyboard navigation.
3. Confirm Note category/icon/color, actor, viewer-local timestamp with time-zone identifier and UTC offset, and one returned entry; reload and verify persistence.
4. Repeat as collaborator; open as viewer and verify identical readable content without a writable composer.
5. Check unrelated/signed-out access denial and revoked collaborator submission.
6. Submit script-like text and confirm literal safe rendering.
7. Inject a recoverable save failure; draft/request ID remains, safe error appears, retry saves once. A reload failure leaves old entries visibly not refreshed.

**Pass**: SC-001, SC-002, SC-004, SC-005, SC-007; no unauthorized disclosure or mutation.

### Flow B - Evolving activity and preserved navigation

1. As isolated owner/collaborator, perform trip, leg, item, and share changes, including deletion and accepted draft creation.
2. Return to Overview/Refresh and verify matching action category/actor, source for accepted drafts, and newest-first order.
3. Verify a failed/no-op action produces no extra entry, and a manual Note does not add Audit.
4. Follow an existing subject link; deleted subject summaries are not linked.
5. Verify Travel Legs, Sharing, guidance, Details table/timeline, Map, return URLs, and print behavior still work. Costs remain where applicable outside the removed summary widgets.

**Pass**: SC-002, SC-003, SC-006, SC-009; all five categories and preserved surfaces exercised.

### Flow C - Actual width, scrolling, themes, and keyboard

Use at least 30 visible entries, plus older pages, including long subject/actor names and unbroken text. Verify category labels follow their update titles.

1. At 360px, 768px, and 1440px viewport widths, measure card width versus its right-column parent: difference <= 1 CSS pixel; no horizontal document overflow.
2. Verify replaced summary widgets and the "There's more to explore" filler are absent. The card appears above Sharing in the right column.
3. Measure scrollHeight > clientHeight for the entry region. Scroll entries and verify the composer is outside that region, usable, and not covered.
4. Change sidebar state and viewport height; observe the bound update without leaked handlers.
5. Test 200% zoom and mobile keyboard opening; where a minimum control height exceeds available space, confirm page scrolling reaches every control.
6. Assert five distinct icons and category labels, inspect rendered color values in light/dark themes, and check text contrast.
7. Tab through Refresh, overflow list/Load older, textarea, and Add note; verify no focus trap or unsolicited focus movement on reload.
8. Load older entries, retry an older-page failure, then Refresh to include a new collaborator update without duplicate rows.

**Pass**: SC-003, SC-007, SC-008, SC-009. Class-name or screenshot-only checks do not prove these geometry thresholds.

## Final regression and evidence

After focused suites and real browser journeys, run the canonical cross-cutting regression command:

```powershell
dotnet test TripPlanner.slnx --no-restore --verbosity minimal
```

For each executed tier report command, exit code, pass/fail/skip counts, and scope. A nonzero exit code is failure; zero matched tests/skipped placeholders are not proof. Capture browser geometry/theme assertions and actual authenticated app behavior separately from bUnit.

Record independent infrastructure/browser/auth blockers with the exact failure and resulting unverified behaviors. Docker failure does not justify skipping available browser testing; missing browser setup does not justify mocking PostgreSQL. Do not claim the feature verified until new behavior is implemented, persisted, and exercised end to end.
