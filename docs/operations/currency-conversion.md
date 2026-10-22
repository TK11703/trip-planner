# Currency Preferences and Conversion

## Overview

The currency feature stores a user's default currency and a currency for each
trip. Currency is a denomination for display and review; changing a trip's
currency does not convert existing costs. Inbox item estimates are suggestions
that the traveler reviews before saving or confirming.

## Supported currency catalog

The shared catalog contains the 165 codes returned by Frankfurter's
`/v2/currencies` endpoint on 2026-10-22, including non-fiat units the provider
lists. The app keeps this reviewed snapshot in code so selectors and API
validation work without a provider request during page rendering. Currency
search filters the full catalog by code or display name; it does not fetch
additional options dynamically.

Display precision follows CLDR currency fraction digits (0, 2, or 3 digits for
the currently listed codes). Provider support for an individual currency pair
can vary, and a listed code does not guarantee every conversion pair is
available. The catalog snapshot must be reviewed and updated when provider
coverage changes. The system does not infer a currency from user location.

## Conversion provider

The authenticated `POST /api/currencies/convert` endpoint provides a temporary,
indicative conversion. It uses the fixed Frankfurter rate endpoint and does not
persist quotes or conversion history. The amount is calculated by the API;
only the currency pair is needed to request a provider rate. Same-currency and
zero-amount conversions do not need a provider call.

Rates are indicative, exclude bank/card fees, and may differ from the rate a
traveler ultimately pays. Provider errors are surfaced as errors; callers
should not reuse an older result after the amount or currency pair changes.

## Inline trip cost conversion

Item and travel-leg cost forms provide a compact conversion helper. The source
currency is selectable, but the destination is always the saved trip currency.
Applying a result updates only the unsaved numeric field; the normal form Save
action persists it. Closing the helper without applying, or canceling the
form, does not save a converted cost.

The cost prefix displays the trip currency code. No per-cost currency, original
amount, or rate history is stored, so existing trip totals remain denominated in
the trip currency. Results outside the existing cost range or two-decimal
precision are rejected before applying.

## Inbox estimate currency

Email recognition may suggest an item amount and currency only when the email
contains explicit evidence. Unsupported or ambiguous currencies remain
unknown. A suggested amount/currency is untrusted until reviewed by the user.

The draft editor can invoke the converter and apply a result to unsaved form
state. The user then saves the draft normally. Assigning a different trip does
not change the amount or currency. Confirmation requires a nonblank estimate's
currency to match the selected trip's current currency.

## Database and deployment safety

Schema migration `028_currency_preferences_and_inbox_cost_currency.sql`
introduces profile default currency, trip currency, and nullable Inbox estimate
currency. Existing Inbox estimates are backfilled to USD by the migration.

Do not apply this migration manually to an application database. Use the
project's normal migration process for the intended environment and review the
standard deployment and backup procedures before production rollout.

## Verification

API tests cover currency catalog validation, conversion behavior, and Inbox
currency review and confirmation. Database persistence tests require an
isolated PostgreSQL test environment. The persistent local AppHost database
must not be used as a substitute for an isolated test database.
