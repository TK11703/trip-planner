# Data Model: Currency Preferences, Conversion, and Inbox Review

**Status**: Current simplified design

**Feature**: [spec.md](spec.md)

**Implementation plan**: [plan.md](plan.md)

This document describes only the persisted fields and currency behavior required
by the simplified feature. It is a design artifact; no schema change is made by
this document.

## Design Principles

- Currency codes are selected from a small shared application catalog. The
  catalog is code, not a database table, and contains no country or region data.
- A profile default is a convenience for new trips and Inbox review; it does not
  control the denomination of existing trips.
- A trip has one denomination. Its item estimates and leg travel costs remain
  plain numeric values in that trip currency.
- An Inbox estimate is untrusted until the traveler reviews it. A converter result
  is temporary until explicitly applied to the draft and saved through the
  existing draft/confirmation flow.
- Conversion rates, original-cost provenance, and trip-currency transitions are
  not persisted.

## Persisted Fields

| Existing record | Field | Type | Nullability and default | Meaning |
|---|---|---|---|---|
| `users` | `default_currency_code` | `text` | Not null; `USD` for existing and new users | The user's default for new-trip preselection and Inbox review when no trip is assigned. |
| `trips` | `currency_code` | `text` | Not null; `USD` for existing and new trips | The denomination used to label the trip's costs and totals. |
| Pending Inbox item draft | `estimated_cost_currency_code` | `text` | Nullable; existing estimates are treated as `USD` | The interpreted or traveler-edited currency for the draft's item estimate. Null represents an unknown or unselected currency. |

The three codes are uppercase supported currency codes validated against the
shared application catalog at the API boundary. They do not have foreign keys to
a database catalog because no such catalog is introduced.

## Existing Monetary Fields

`tracked_items.estimated_cost` and `trip_legs.travel_cost` remain unchanged. Their
numeric type, precision, null behavior, and existing total-inclusion rules are
preserved. Each amount is interpreted in the owning trip's `currency_code`; no
currency column is added to either cost-bearing record.

The pending Inbox draft's existing estimated amount is likewise retained without
changing its numeric precision. Its `estimated_cost_currency_code` records the
current editable draft denomination, not a historical conversion or original-cost
provenance record.

## Currency Catalog and Converter

The shared catalog defines each supported code, its display name, and the
precision used to present converter results. It is used by API validation and
currency selectors; it is not seeded or queried from PostgreSQL.

The standalone converter returns a temporary amount, source and target codes,
effective rate date, and indicative-rate notice. A conversion request or result
does not create or update a database record. The rate provider is called only
when the user explicitly requests a conversion.

## Relationships and Currency Semantics

- A user profile, stored in the existing `users` row, has one default currency.
  Updating it does not change any trip.
- Each trip has one saved currency, independent of the creator's later profile
  changes and other participants' preferences.
- An Inbox draft may be assigned to a trip using the existing draft relationship.
  Its review currency is that trip's currency, or the profile default when no
  trip is assigned.
- Recognition may populate a draft amount and its interpreted currency. The
  traveler can edit both. An unknown currency stays null until the traveler
  selects one; the system does not infer currency from location or venue.
- If the traveler converts an Inbox estimate, explicitly applying the result
  updates the draft's editable amount and currency in the review form. It does
  not directly update a trip item. Normal draft save and confirmation remain the
  persistence boundary.
- A nonblank estimate cannot be confirmed unless its currency is supported and
  matches the selected trip currency. The reviewed numeric value is stored
  unchanged as the trip's item estimate; the system does not convert it again.
- Changing a trip's currency when any saved item estimate or leg travel cost
  exists requires explicit warning confirmation. Confirmation changes only
  `trips.currency_code`; the numeric cost values remain unchanged.

## Migration

Add the next forward-only schema migration, tentatively
`028_currency_preferences_and_inbox_cost_currency.sql`; recheck the available
ordinal before implementation.

The migration adds `users.default_currency_code` and `trips.currency_code` with
USD compatibility defaults and adds nullable
`parsed_item_drafts.estimated_cost_currency_code`. Existing draft estimates are
backfilled as USD. It does not rewrite or widen existing cost amounts. Newly
recognized estimates with unknown currency remain nullable until traveler review.

## Explicitly Not Persisted

- Currency catalog, country/region mapping, or location preference.
- Currency columns on tracked items or trip legs.
- Conversion quotes, exchange-rate snapshots, conversion history, or provider
  provenance.
- Original foreign amount alongside a converted amount.
- Trip-currency transition or financial revision records.
- Separate confirmation state for a quote. The existing draft and item
  confirmation lifecycle remains authoritative.
