# Currency UI Contract

This document describes the simplified currency user journeys implemented by
spec 034. Automated UI and end-to-end tests are intentionally excluded; the
user will verify these flows manually.

## Profile default

The profile page provides a searchable currency selector using the supported
currency catalog. Search filters the app-owned snapshot of the 165 codes
supported by Frankfurter v2 on 2026-10-22; it does not fetch options
dynamically. It loads and saves the user's default currency. The selected
default preselects the currency for new trips and is a fallback target when
reviewing an Inbox item without an assigned trip.

## Trip currency

The basic trip details form allows the user to select a currency. A new trip
defaults to the profile preference; an existing trip displays its saved
currency. If a user changes the currency on a trip that has costs, the form
requires acknowledgement that the existing amounts are not converted.
Existing cost values are displayed using the saved trip currency.

## Standalone converter

The authenticated `/currency-converter` page lets a user enter an amount and
choose source and target currencies. A result shows the converted amount, rate
date when available, and an indicative-rate notice. Editing an input invalidates
the previous result; provider errors are shown without presenting a stale or
success-shaped result.

The source and target currency selectors appear above their respective amount
fields, with an arrow between the source and target groups to indicate
conversion direction. New amount is read-only and is cleared when an input
changes. The Convert button appears in the card footer.

On larger screens, the standalone page uses equal 6/12 converter and guidance
columns; the cards stack on smaller screens. The guidance card
contains a blue information alert explaining current-day indicative use,
Frankfurter as the rate source, the possibility of an earlier reference-rate
date, and differences from bank/card rates and fees.

The converter is temporary and does not save conversion history. Its optional
apply handoff supports applying the result to an Inbox draft form; it does not
automatically change a trip or saved draft.

## Inline item and travel-leg cost conversion

Item estimates and travel-leg costs display the trip currency code beside the
amount instead of a hard-coded dollar sign. A Convert button toggles a compact
widget beneath the field, prefilled with the current amount. The user chooses
the source currency; the target is fixed to the trip currency.

Convert displays an indicative result, rate date when available, and any error.
Apply copies a representable result into the unsaved cost field, updates field
validation and the unsaved-changes guard, closes the widget, and returns focus
to its trigger. Editing the cost field closes the widget so a prior preview
cannot overwrite a newly entered amount. Closing without applying changes no
cost. The existing Save and Cancel behavior remains the persistence boundary.

Amounts must fit the existing cost range and two-decimal storage precision.
No original currency, exchange rate, or conversion history is saved, and no
new per-item or per-leg currency is introduced. The standalone page keeps its
existing appearance and freely selectable target currency.

## Inbox item estimate review

The draft editor displays any interpreted item estimate and currency separately
from transportation cost. The user can edit the amount and currency. When a
trip is assigned, its currency is the review target; otherwise, the profile
default is used when available.

If the interpreted currency differs from the review target, the user can open
the converter and explicitly apply the returned amount to the unsaved form.
Changing the trip assignment does not silently convert or relabel the estimate.
Missing or unsupported currency requires user review. The amount and currency
are saved through the normal draft save action.

Before a reviewed estimate becomes a trip item, its currency must match the
selected trip's current currency. The UI communicates validation failures and
keeps the user in control of editing the draft.
