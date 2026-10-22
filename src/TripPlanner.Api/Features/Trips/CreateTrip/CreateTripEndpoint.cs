using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Security;
using TripPlanner.Api.Features.TripDataChat;
using TripPlanner.Contracts.Audit;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Currencies;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Audit;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;
using TripPlanner.Database.UserProfiles;

namespace TripPlanner.Api.Features.Trips.CreateTrip;

public static class CreateTripEndpoint
{
    public static RouteGroupBuilder MapCreateTrip(this RouteGroupBuilder group)
    {
        group.MapPost("/", HandleAsync).WithName("CreateTrip");
        return group;
    }

    private static async Task<Results<Created<CreateTripResponse>, BadRequest<ApiError>>> HandleAsync(
        CreateTripRequest request,
        ICurrentUser currentUser,
        CreateTripValidator validator,
        ITripCommandRepository commands,
        IUserProfileRepository profiles,
        IAuditRepository audit,
        IClock clock,
        ITripSearchIndexer indexer,
        CancellationToken cancellationToken)
    {
        var ownerId = currentUser.UserId;
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            await audit.RecordAsync(ownerId, AuditOperations.TripCreate, "trip", null, AuditResults.ValidationFailed, clock.UtcNow, cancellationToken);
            return TypedResults.BadRequest(validation.Error!);
        }

        var currencyCode = request.CurrencyCode;
        if (currencyCode is null)
        {
            currencyCode = (await profiles.GetAsync(ownerId, cancellationToken))?.DefaultCurrencyCode ?? "USD";
        }

        if (!CurrencyCatalog.TryGet(currencyCode, out var currency))
        {
            var error = ApiError.ValidationFailed("Select a supported trip currency.", "currencyCode");
            await audit.RecordAsync(ownerId, AuditOperations.TripCreate, "trip", null, AuditResults.ValidationFailed, clock.UtcNow, cancellationToken);
            return TypedResults.BadRequest(error);
        }

        var resolvedRequest = request with { CurrencyCode = currency!.Code };
        var tripId = await commands.InsertAsync(
            ownerId,
            resolvedRequest,
            clock.UtcNow,
            cancellationToken,
            new TripUpdateActorContext(ownerId, currentUser.Email, currentUser.DisplayName));
        await indexer.IndexTripAsync(tripId, cancellationToken);
        await audit.RecordAsync(ownerId, AuditOperations.TripCreate, "trip", tripId.ToString(), AuditResults.Success, clock.UtcNow, cancellationToken);
        var response = new CreateTripResponse(tripId, request.Name, request.Description, request.StartDate, request.EndDate, currency.Code);
        return TypedResults.Created($"/api/trips/{tripId}", response);
    }
}
