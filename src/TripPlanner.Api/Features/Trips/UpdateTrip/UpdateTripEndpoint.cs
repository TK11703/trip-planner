using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Features.Notifications;
using TripPlanner.Api.Features.TripDataChat;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Audit;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Audit;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;
using TripPlanner.Database.TripSharing;

namespace TripPlanner.Api.Features.Trips.UpdateTrip;

public static class UpdateTripEndpoint
{
    public static RouteGroupBuilder MapUpdateTrip(this RouteGroupBuilder group)
    {
        group.MapPut("/{tripId:guid}", HandleAsync).WithName("UpdateTrip");
        return group;
    }

    private static async Task<Results<Ok<CreateTripResponse>, BadRequest<ApiError>, NotFound<ApiError>>> HandleAsync(
        Guid tripId,
        UpdateTripRequest request,
        ICurrentUser currentUser,
        ITripAccessResolver accessResolver,
        UpdateTripValidator validator,
        ITripCommandRepository commands,
        IAuditRepository audit,
        IItineraryNotificationService itineraryNotifications,
        IClock clock,
        ITripSearchIndexer indexer,
        CancellationToken cancellationToken)
    {
        var callerId = currentUser.UserId;
        // Editing trip metadata is allowed for the owner and collaborators; viewers cannot change it.
        var access = await accessResolver.ResolveAsync(callerId, tripId, cancellationToken);
        if (access is null || !access.CanEditContent())
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "trip", tripId.ToString(), AuditResults.Denied, clock.UtcNow, cancellationToken);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            await audit.RecordAsync(callerId, AuditOperations.TripUpdate, "trip", tripId.ToString(), AuditResults.ValidationFailed, clock.UtcNow, cancellationToken);
            return TypedResults.BadRequest(validation.Error!);
        }
        var result = await commands.UpdateAsync(
            access.OwnerUserId,
            tripId,
            request,
            cancellationToken,
            new TripUpdateActorContext(callerId, currentUser.Email, currentUser.DisplayName),
            clock.UtcNow);
        if (result.RequiresCurrencyConfirmation)
        {
            await audit.RecordAsync(callerId, AuditOperations.TripUpdate, "trip", tripId.ToString(), AuditResults.ValidationFailed, clock.UtcNow, cancellationToken);
            return TypedResults.BadRequest(ApiError.ValidationFailed(
                "Existing cost amounts will not be converted. Confirm this currency change to continue.",
                nameof(request.CurrencyCode)));
        }
        if (result.AffectedRows == 0)
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "trip", tripId.ToString(), AuditResults.Denied, clock.UtcNow, cancellationToken);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        await audit.RecordAsync(callerId, AuditOperations.TripUpdate, "trip", tripId.ToString(), AuditResults.Success, clock.UtcNow, cancellationToken);
        await indexer.IndexTripAsync(tripId, cancellationToken);
        await itineraryNotifications.NotifyChangeAsync(tripId, access.OwnerUserId, callerId, currentUser.DisplayName, ItineraryChangeKind.TripUpdated, tripId, cancellationToken);
        return TypedResults.Ok(new CreateTripResponse(
            tripId,
            request.Name,
            request.Description,
            request.StartDate,
            request.EndDate,
            result.CurrencyCode ?? request.CurrencyCode ?? "USD"));
    }
}
