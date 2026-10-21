using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Features.Notifications;
using TripPlanner.Api.Features.TripDataChat;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Audit;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Database.Audit;
using TripPlanner.Database.TripItems;
using TripPlanner.Database.Trips;
using TripPlanner.Database.TripSharing;
using TripPlanner.Database.TripUpdates;

namespace TripPlanner.Api.Features.TripItems;

public static class TrackedItemEndpoints
{
    public static RouteGroupBuilder MapTrackedItems(this RouteGroupBuilder group)
    {
        group.MapPost("/", CreateAsync).WithName("CreateTrackedItem");
        group.MapPut("/{trackedItemId:guid}", UpdateAsync).WithName("UpdateTrackedItem");
        group.MapDelete("/{trackedItemId:guid}", DeleteAsync).WithName("DeleteTrackedItem");
        return group;
    }

    private static async Task<Results<Created, BadRequest<ApiError>, NotFound<ApiError>>> CreateAsync(
        Guid tripId, CreateTrackedItemRequest request,
        ICurrentUser currentUser, ITripAccessResolver accessResolver, TrackedItemValidator validator,
        ITripReadRepository tripReads, ITripItemRepository items,
        IAuditRepository audit, IItineraryNotificationService itineraryNotifications, IClock clock, ITripSearchIndexer indexer, CancellationToken ct)
    {
        var callerId = currentUser.UserId;
        var access = await accessResolver.ResolveAsync(callerId, tripId, ct);
        if (access is null || !access.CanEditContent())
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", tripId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        var ownerId = access.OwnerUserId;
        var trip = await tripReads.GetDetailAsync(ownerId, tripId, ct);
        if (trip is null)
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", tripId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        trip = trip with { Legs = await items.GetLegsAsync(ownerId, tripId, ct) };
        var validation = validator.Validate(request, trip);
        if (!validation.IsValid)
        {
            await audit.RecordAsync(callerId, AuditOperations.TrackedItemCreate, "tracked-item", tripId.ToString(), AuditResults.ValidationFailed, clock.UtcNow, ct);
            return TypedResults.BadRequest(validation.Error!);
        }
        Guid? id;
        try
        {
            id = await items.CreateTrackedItemAsync(
                ownerId,
                tripId,
                request,
                clock.UtcNow,
                ct,
                new TripUpdateActorContext(callerId, currentUser.Email, currentUser.DisplayName));
        }
        catch (TripLegItemEligibilityException ex)
        {
            // The leg became a flight, train, bus, or boat between validation and the write.
            await audit.RecordAsync(callerId, AuditOperations.TrackedItemCreate, "tracked-item", tripId.ToString(), AuditResults.ValidationFailed, clock.UtcNow, ct);
            return TypedResults.BadRequest(ApiError.ValidationFailed(ex.Message, "tripLegId"));
        }

        if (id is null)
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", tripId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        await audit.RecordAsync(callerId, AuditOperations.TrackedItemCreate, "tracked-item", id.Value.ToString(), AuditResults.Success, clock.UtcNow, ct);
        await indexer.IndexTripAsync(tripId, ct);
        await itineraryNotifications.NotifyChangeAsync(tripId, ownerId, callerId, currentUser.DisplayName, ItineraryChangeKind.TripItemCreated, id.Value, ct);
        return TypedResults.Created($"/api/trips/{tripId}/items/{id}");
    }

    private static async Task<Results<NoContent, BadRequest<ApiError>, NotFound<ApiError>>> UpdateAsync(
        Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request,
        ICurrentUser currentUser, ITripAccessResolver accessResolver, TrackedItemValidator validator,
        ITripReadRepository tripReads, ITripItemRepository items,
        IAuditRepository audit, IItineraryNotificationService itineraryNotifications, IClock clock, ITripSearchIndexer indexer, CancellationToken ct)
    {
        var callerId = currentUser.UserId;
        var access = await accessResolver.ResolveAsync(callerId, tripId, ct);
        if (access is null || !access.CanEditContent())
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", trackedItemId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        var ownerId = access.OwnerUserId;
        var trip = await tripReads.GetDetailAsync(ownerId, tripId, ct);
        if (trip is null)
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", trackedItemId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        trip = trip with { Legs = await items.GetLegsAsync(ownerId, tripId, ct) };
        var validation = validator.Validate(request, trip);
        if (!validation.IsValid)
        {
            await audit.RecordAsync(callerId, AuditOperations.TrackedItemUpdate, "tracked-item", trackedItemId.ToString(), AuditResults.ValidationFailed, clock.UtcNow, ct);
            return TypedResults.BadRequest(validation.Error!);
        }
        int affected;
        try
        {
            affected = await items.UpdateTrackedItemAsync(
                ownerId,
                tripId,
                trackedItemId,
                request,
                ct,
                new TripUpdateActorContext(callerId, currentUser.Email, currentUser.DisplayName),
                clock.UtcNow);
        }
        catch (TripLegItemEligibilityException ex)
        {
            await audit.RecordAsync(callerId, AuditOperations.TrackedItemUpdate, "tracked-item", trackedItemId.ToString(), AuditResults.ValidationFailed, clock.UtcNow, ct);
            return TypedResults.BadRequest(ApiError.ValidationFailed(ex.Message, "tripLegId"));
        }

        if (affected == 0)
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", trackedItemId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        await audit.RecordAsync(callerId, AuditOperations.TrackedItemUpdate, "tracked-item", trackedItemId.ToString(), AuditResults.Success, clock.UtcNow, ct);
        await indexer.IndexTripAsync(tripId, ct);
        await itineraryNotifications.NotifyChangeAsync(tripId, ownerId, callerId, currentUser.DisplayName, ItineraryChangeKind.TripItemUpdated, trackedItemId, ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound<ApiError>>> DeleteAsync(
        Guid tripId, Guid trackedItemId,
        ICurrentUser currentUser, ITripAccessResolver accessResolver, ITripItemRepository items,
        IAuditRepository audit, IItineraryNotificationService itineraryNotifications, IClock clock, ITripSearchIndexer indexer, CancellationToken ct)
    {
        var callerId = currentUser.UserId;
        var access = await accessResolver.ResolveAsync(callerId, tripId, ct);
        if (access is null || !access.CanEditContent())
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", trackedItemId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        var affected = await items.DeleteTrackedItemAsync(
            access.OwnerUserId,
            tripId,
            trackedItemId,
            ct,
            new TripUpdateActorContext(callerId, currentUser.Email, currentUser.DisplayName),
            clock.UtcNow);
        if (affected == 0)
        {
            await audit.RecordAsync(callerId, AuditOperations.AccessDenied, "tracked-item", trackedItemId.ToString(), AuditResults.Denied, clock.UtcNow, ct);
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }
        await audit.RecordAsync(callerId, AuditOperations.TrackedItemDelete, "tracked-item", trackedItemId.ToString(), AuditResults.Success, clock.UtcNow, ct);
        await indexer.DeleteSourceAsync(tripId, "tracked_item", trackedItemId, ct);
        await itineraryNotifications.NotifyChangeAsync(tripId, access.OwnerUserId, callerId, currentUser.DisplayName, ItineraryChangeKind.TripItemDeleted, trackedItemId, ct);
        return TypedResults.NoContent();
    }
}
