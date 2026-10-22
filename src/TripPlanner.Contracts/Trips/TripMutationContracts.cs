namespace TripPlanner.Contracts.Trips;

public sealed record CreateTripRequest(
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly EndDate,
    string? CurrencyCode = null);

public sealed record UpdateTripRequest(
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly EndDate,
    string? CurrencyCode = null,
    bool ConfirmCurrencyChangeWithCosts = false);

public sealed record CreateTripResponse(
    Guid TripId,
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly EndDate,
    string CurrencyCode = "USD");
