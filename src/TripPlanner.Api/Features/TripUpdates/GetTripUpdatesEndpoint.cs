using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.TripUpdates;

namespace TripPlanner.Api.Features.TripUpdates;

public static class GetTripUpdatesEndpoint
{
    public static RouteGroupBuilder MapGetTripUpdates(this RouteGroupBuilder group)
    {
        group.MapGet("/updates", HandleAsync)
            .WithName("GetTripUpdates")
            .Produces<TripUpdatePageResponse>()
            .Produces<ApiError>(StatusCodes.Status400BadRequest)
            .Produces<ApiError>(StatusCodes.Status404NotFound);
        return group;
    }

    private static async Task<Results<Ok<TripUpdatePageResponse>, BadRequest<ApiError>, NotFound<ApiError>>> HandleAsync(
        Guid tripId,
        int? pageSize,
        string? before,
        ICurrentUser currentUser,
        ITripAccessResolver accessResolver,
        TripUpdateService service,
        CancellationToken cancellationToken)
    {
        var callerId = currentUser.UserId;
        var access = await accessResolver.ResolveAsync(callerId, tripId, cancellationToken);
        if (access is null)
        {
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }

        var result = await service.GetPageAsync(
            access.OwnerUserId,
            tripId,
            callerId,
            currentUser.Email,
            pageSize ?? TripUpdateLimits.DefaultPageSize,
            before,
            cancellationToken);
        return result.Status switch
        {
            TripUpdateServiceStatus.Success => TypedResults.Ok(result.Page!),
            TripUpdateServiceStatus.InvalidCursor => TypedResults.BadRequest(ApiError.ValidationFailed("The update page size or cursor is invalid.")),
            _ => TypedResults.NotFound(ApiError.NotFoundOrDenied())
        };
    }
}
