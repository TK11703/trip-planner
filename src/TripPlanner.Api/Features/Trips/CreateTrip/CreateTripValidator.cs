using TripPlanner.Contracts.Currencies;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.Validation;

namespace TripPlanner.Api.Features.Trips.CreateTrip;

public sealed class CreateTripValidator
{
    public ValidationResult Validate(CreateTripRequest request)
    {
        var v = ValidationProblemDetailsFactory.RequireNonEmpty(request.Name, "name", "Trip name is required.");
        if (!v.IsValid) return v;
        if (request.CurrencyCode is not null && !CurrencyCatalog.TryGet(request.CurrencyCode, out _))
        {
            return ValidationResult.Fail("Select a supported trip currency.", "currencyCode");
        }
        return ValidationProblemDetailsFactory.RequireEndOnOrAfterStart(
            request.StartDate, request.EndDate, "endDate",
            "The trip end date must be on or after the start date.");
    }
}
