# Feature Specification: Basic Currency Preferences and Converter

**Feature Branch**: `main` (existing working branch; no branch created)

**Feature Directory**: `specs/034-currency-preferences-conversion`

**Created**: 2026-10-21

**Status**: Approved - simplified scope; implementation in progress

**Input**: Keep this feature small: a profile default currency, a trip currency,
Inbox review of an email-interpreted item cost, and a basic standalone currency
converter.

## Scope Baseline

- **Discovery method**: User-directed reset of the earlier currency specification.
- **Capabilities considered**: Profile preferences, trip denomination, standalone
  conversion, Inbox review of interpreted item costs, inline trip-cost conversion,
  imported-cost conversion automation, and historical conversion/currency-transition
  tracking.
- **Capabilities in scope**: Profile preferences, trip denomination, user-reviewed
  Inbox item costs, standalone conversion, and explicit inline form conversion
  into the trip currency. Independent per-cost currencies and historical
  conversion/currency-transition tracking are excluded.
- The earlier expanded plan, tasks, contracts, research, and data model describe
  discarded scope and are historical. The current `plan.md`, `tasks.md`, and
  `data-model.md` are the active planning artifacts; only they and this
  specification govern implementation.

## Clarifications

### Scope reset 2026-10-21

- Undo the previous currency implementation and its tests.
- Keep the specification and planning documents.
- Replace the expanded specification with a smaller scope, now including
  user-reviewed Inbox cost suggestions.
- A trip currency may be changed after costs exist, but the user must acknowledge
  a warning: existing numbers remain unchanged and require manual correction.
- Inbox recognition may suggest an amount and currency from an email. The user
  reviews and accepts or edits the amount. If conversion is needed, the user may
  use the standalone converter and explicitly apply its result to the draft.
- For an Inbox draft assigned to a trip, the review currency is that trip's
  currency; otherwise it is the user's profile default. Imported currency is an
  interpretation, not an authoritative booking fact.
- Applying a converter result to a draft is an explicit user action. It changes
  only the draft's editable amount; normal draft save/acceptance is still required.
- Automated E2E and UI testing are not requested for this iteration; the user
  will verify the UI with their own login. Focused non-UI tests remain in scope.

## User Scenarios & Testing

### User Story 1 - Save a Default Currency (Priority: P1)

A signed-in traveler selects a default currency on their profile using a
searchable selector similar to the timezone preference.

**Why this priority**: A saved preference avoids repeated currency selection.

**Independent Test**: Save EUR, return to the profile, and verify EUR is retained
for that user without affecting another user's preference.

**Acceptance Scenarios**:

1. **Given** the profile currency selector, **When** the traveler searches by
   currency code or name, **Then** they can select a supported currency without
   scrolling through the full list.
2. **Given** a valid currency selection, **When** the profile save succeeds,
   **Then** the selection is retained on subsequent visits.
3. **Given** existing trips, **When** the profile currency changes, **Then** those
   trips retain their saved currencies and costs.

### User Story 2 - Choose the Currency Tracked by a Trip (Priority: P1)

A traveler chooses a currency in basic trip details. Estimated item and travel
costs are plain numeric amounts expressed in that trip currency.

**Why this priority**: Costs and totals need an explicit, consistent denomination.

**Independent Test**: Create a trip from a EUR profile, select USD, and verify
saved costs and totals are labeled USD regardless of another participant's default.

**Acceptance Scenarios**:

1. **Given** a saved profile default, **When** a new trip form opens, **Then** that
   currency is preselected and can be changed.
2. **Given** an existing trip, **When** its details are opened for editing,
   **Then** the saved trip currency is selected.
3. **Given** a trip currency, **When** costs or totals are displayed or printed,
   **Then** they use the trip currency rather than the viewer's profile default.
4. **Given** existing costs, **When** a permitted editor changes the trip currency,
   **Then** the app warns that numbers will not be converted and requires explicit
   confirmation before saving the change.
5. **Given** that confirmation, **When** the currency change is saved, **Then** the
   numeric costs remain unchanged and the user can correct them manually.
6. **Given** a canceled warning or failed save, **When** the change does not
   complete, **Then** the previously saved currency and costs remain unchanged.

### User Story 3 - Use a Basic Currency Converter (Priority: P2)

A traveler opens a standalone tool, enters an amount and source currency, and
selects a target currency to see an indicative converted amount.

**Why this priority**: Users can look up a conversion and manually enter the
result in a cost field without introducing conversion tracking into trip data.

**Independent Test**: Convert a known amount using a known rate, verify the result
and rate date, and verify no trip, item, or profile data changes.

**Acceptance Scenarios**:

1. **Given** valid inputs, **When** the traveler requests a conversion,
   **Then** the tool displays the converted amount, source and target codes,
   effective rate date, and an indicative-rate notice.
2. **Given** an existing result, **When** an input changes, **Then** the old result
   is no longer presented as the result for the new inputs.
3. **Given** an unavailable rate or provider, **When** conversion is requested,
   **Then** an understandable error is displayed and no fabricated result appears.
4. **Given** any converter action, **When** it completes, **Then** it does not
   persist a trip cost or change saved trip, item, or profile data; the result
   remains temporary unless the traveler explicitly applies it to an Inbox draft.

### User Story 4 - Review an Interpreted Inbox Cost (Priority: P2)

A traveler reviews an imported Inbox item that may include an amount and a
currency interpreted from its source email. The traveler decides whether to
accept or edit the amount before the item is added to a trip. If the interpreted
currency differs from the review currency, the traveler can use the standalone
converter and explicitly apply the result to the draft.

**Why this priority**: Email recognition can save entry time, but the traveler must
remain responsible for checking the amount and its denomination.

**Independent Test**: Review a synthetic draft containing EUR 50 assigned to a
USD trip; verify both the interpreted amount and currency are visible, use the
converter to produce a USD result, explicitly apply that result, and confirm that
only the reviewed amount is saved in the trip currency. Verify declining or
editing the suggestion does not silently accept the interpreted value.

**Acceptance Scenarios**:

1. **Given** an email draft with an unambiguous interpreted amount and currency,
   **When** the traveler reviews it, **Then** the original interpreted value and
   currency are shown as a suggestion, not treated as verified data.
2. **Given** an email draft with an unknown or ambiguous currency,
   **When** the traveler reviews it, **Then** no currency is silently guessed and
   the traveler must select the currency before accepting a nonblank cost.
3. **Given** a draft assigned to a trip, **When** the review form opens, **Then**
   it identifies that trip's currency as the currency required for the accepted
   amount. Without a trip assignment, it identifies the profile default.
4. **Given** the suggested source currency differs from the review currency,
   **When** the traveler uses the standalone converter, **Then** the draft amount
   changes only after the traveler explicitly applies the displayed result.
5. **Given** the traveler edits the amount or currency, **When** the draft is
   accepted, **Then** the confirmed item uses the reviewer's final amount and the
   selected trip currency; the application does not automatically convert it.
6. **Given** the draft is canceled, discarded, or fails to save, **When** it is
   not accepted, **Then** no item or cost is added to the trip.

### Edge Cases

- Legacy profiles and trips without a currency retain the application's historical
  USD interpretation; no currency is inferred from location.
- An unsupported currency is rejected rather than saved as arbitrary text.
- A zero cost is still an existing cost for the currency-change warning.
- A blank cost remains unknown, not zero.
- A zero converter amount returns zero; identical source and target currencies
  return the same amount without needing an exchange rate.
- Negative, nonnumeric, or out-of-range converter inputs show validation errors.
- A selectable currency can have an unavailable conversion pair; this does not
  prevent preference selection or reading existing trips.
- A recognized amount without an unambiguous currency remains a suggestion only;
  it cannot be silently labeled with the trip currency.
- Changing the assigned trip while reviewing a draft updates the required review
  currency but does not automatically convert or relabel the amount.

## Requirements

### Functional Requirements

- **REQ-001**: A signed-in user MUST be able to save a default currency on their
  profile using a selector searchable by currency code and name.
- **REQ-002**: A new trip MUST preselect its creator's default currency, and basic
  trip details MUST allow a supported currency to be selected and saved.
- **REQ-003**: Existing trips MUST retain their saved currency independently of
  profile changes and the preferences of other participants.
- **REQ-004**: Item estimates, leg travel costs, and existing total/print surfaces
  MUST identify amounts using the trip's currency. Existing total membership
  rules MUST remain unchanged.
- **REQ-005**: Changing trip currency with any saved cost MUST require confirmation
  of a warning that existing numbers will not be converted and must be corrected
  manually. Confirming MUST leave numeric costs unchanged.
- **REQ-006**: The standalone converter MUST accept an amount, source currency,
  and target currency and display an indicative result with its effective rate date.
  Item and travel-leg cost forms MUST also provide an optional inline helper
  with a selectable source currency and the trip currency as its fixed target.
- **REQ-007**: The converter MUST explain that rates exclude bank/card markups and
  fees, invalidate results when inputs change, and report unavailable conversions.
- **REQ-008**: Converter actions MUST NOT directly persist a converted amount to
  any trip or item, modify preferences, or create saved conversion history.
  Applying an inline result MUST update only the unsaved form; the normal Save
  action remains required.
- **REQ-009**: Existing authentication, trip-edit permissions, user isolation, and
  save-failure behavior MUST be preserved; currency changes require no new role.
- **REQ-010**: Currency-less legacy profiles and trips MUST use USD without
  changing their existing numeric amounts.
- **REQ-011**: Inbox recognition MAY suggest a cost amount and interpreted
  currency from email content. The review experience MUST distinguish suggestions
  from user-confirmed values and MUST NOT treat interpreted currency as authoritative.
- **REQ-012**: Inbox review MUST display the suggested amount and interpreted
  currency when available, permit the traveler to edit both, and require an
  explicit currency selection when a nonblank amount has unknown or ambiguous
  currency.
- **REQ-013**: The Inbox review currency MUST be the selected trip currency when
  a trip is assigned; otherwise it MUST be the user's saved profile default.
  Changing trip assignment MUST NOT silently convert or relabel the amount.
- **REQ-014**: The traveler MUST be able to open the standalone converter using
  the draft's amount and source currency, then explicitly apply the displayed
  result as the draft amount in the review currency. Applying a result MUST NOT
  persist a trip cost until the normal draft save/acceptance succeeds.
- **REQ-015**: Confirming an Inbox item with a nonblank cost MUST save the final
  traveler-reviewed numeric amount as denominated in the selected trip currency.
  The system MUST NOT automatically convert a suggestion or silently reinterpret
  an unknown currency.
- **REQ-016**: Canceling, discarding, or failing to save an Inbox draft MUST NOT
  create or update trip items or their costs.

### Explicitly Out of Scope

- Home-country collection, location inference, and region-to-currency suggestions.
- Inline conversion into a currency other than the trip currency and saved-cost
  Refresh actions.
- Automatic conversion or repricing of existing costs or trip totals.
- Per-cost original currencies, saved exchange rates, provenance, or rate history.
- Currency-transition ledgers, cross-rate translation, financial revisions, and
  persistent quote/preview machinery.
- Automatic Inbox cost conversion, silent acceptance, and persistent foreign-cost
  provenance or exchange-rate history.
- New total-inclusion rules, payment processing, or guaranteed exchange rates.
- Automated browser journeys and UI test authoring for this iteration.

### Key Entities

- **Profile currency preference**: The user's saved default currency.
- **Trip currency**: The denomination used to label a trip's costs and totals.
- **Conversion result**: A temporary displayed calculation with amount, currencies,
  rate date, and indicative-rate notice; not a saved trip record.
- **Inbox cost suggestion**: An email-interpreted amount and optional currency
  shown for traveler review; not a confirmed trip cost.

## Assumptions

- Currency is selected explicitly; location-based defaults can be reconsidered later.
- Users may manually enter a converter result or explicitly apply it to an Inbox
  draft; a quote alone never changes a saved cost.
- Inbox recognition is best-effort: recognized amount or currency may be missing
  or ambiguous, and the traveler remains responsible for the final value.
- Existing numeric storage and cost-entry precision remain unchanged. Currency
  precision expansion is not part of this iteration.
- The earlier provider choice and infrastructure design are not mandatory.
  Replanning must choose the simplest suitable approach using existing patterns.
- Retained historical planning artifacts must be revised before reuse.

## Success Criteria

### Measurable Outcomes

- **SC-001**: A user can find and save a currency by code or name without traversing
  the entire option list.
- **SC-002**: A new trip uses the profile default, and existing trips retain their
  saved denomination in all preference-change scenarios.
- **SC-003**: All existing cost and total displays, including printouts, identify
  the trip currency and preserve existing numeric totals.
- **SC-004**: Every currency change with existing costs requires the warning;
  confirming changes no saved numeric amount, and canceling changes nothing.
- **SC-005**: Valid converter requests match the supplied reference rate to the
  displayed precision; input changes never leave a misleading previous result.
- **SC-006**: Converter success and failure paths make no changes to saved trip,
  item, or profile data.
- **SC-007**: Every imported nonblank cost is visibly presented for traveler
  review before confirmation; ambiguous currency cannot be silently accepted as
  the trip currency.
- **SC-008**: An explicitly applied converter result remains a draft edit until
  Inbox acceptance succeeds; cancellation or failure leaves trip monetary data
  unchanged.
