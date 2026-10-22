# Currency API Contract

This document describes the simplified currency feature currently implemented
by spec 034. Currency values identify how amounts are displayed and reviewed;
the application does not reprice existing costs when a trip currency changes.

## Supported currencies

The application uses a fixed, app-owned snapshot of the 165 codes listed by
Frankfurter v2 on 2026-10-22, including non-fiat units returned by that
provider. Clients should use the shared catalog for selectors and validate
codes at API boundaries. Currency codes are normalized to uppercase. The
application does not infer a currency from a user's location. Availability can
vary by currency pair even when both codes are in the catalog.

## Profile preference

Profile read and update contracts expose `defaultCurrencyCode`. The preference
is initialized to USD for profiles without a saved value. The profile update
endpoint accepts only a supported code and saves it for the authenticated user.

The preference is a default for new trips and Inbox item review. Updating it
does not modify currencies on existing trips or drafts.

## Trip currency

Trip create, update, and detail contracts expose `currencyCode`. New trips use
the authenticated user's default currency when no trip currency is provided.
The selected trip currency is used for displaying trip costs and as the target
currency when reviewing an Inbox estimate.

Changing a trip's currency does not convert or rewrite existing cost values.
When a trip already has costs, the update requires explicit acknowledgement.
The acknowledgement and cost check are validated as part of the trip mutation.

## Stateless conversion

Authenticated clients call `POST /api/currencies/convert` with:

```json
{
  "amount": 125.50,
  "sourceCurrencyCode": "EUR",
  "targetCurrencyCode": "USD"
}
```

The response includes the converted amount, source and target codes, and, when
an external rate was needed, the indicative rate and its date. The endpoint
does not save quotes or conversion history. Same-currency and zero-amount
requests do not require a provider rate.

The server validates supported codes and the amount, requests rates only from
the configured fixed Frankfurter endpoint, and calculates the result using
decimal arithmetic and target-currency display precision. The returned value
is indicative and may differ from a bank or card rate; it does not include
fees. Provider failures are returned as safe service errors, not successful
conversion results.

Conversion requests have a bounded provider timeout. Cancellation is
propagated. Amounts and user or trip data are not included in provider requests.

## Inbox estimate review

Parsed item draft contracts include `estimatedCost` and
`estimatedCostCurrencyCode`, independently of transportation `travelCost`
fields. Recognition may populate an estimate and supported currency only when
the message provides explicit evidence. Missing, malformed, or unsupported
currency remains unknown; location and traveler preferences are not evidence.

Draft update accepts a traveler-reviewed amount and supported currency code.
The UI may use the stateless converter to propose a value, but applying the
result only changes the unsaved form. Saving the draft persists the review.
Changing the assigned trip does not relabel or convert the estimate.

When confirming a draft as a trip item, a nonblank estimate must have a
supported currency matching the selected trip's current currency. The API and
database confirmation path both enforce this rule so a concurrent trip
currency change cannot create a mismatched item.

## Errors and privacy

Existing API validation and authorization response conventions apply. Invalid
currency values and amounts are validation errors; missing or inaccessible
resources follow the existing not-found behavior. Provider failures do not
expose upstream response bodies or implementation details.

Currency conversion is stateless. The application does not persist rates,
quotes, conversion provenance, or historical conversion records.
