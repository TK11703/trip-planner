using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.TripUpdates;

namespace TripPlanner.Api.Features.TripUpdates;

public static class CreateTripNoteEndpoint
{
    public static RouteGroupBuilder MapCreateTripNote(this RouteGroupBuilder group)
    {
        group.MapPost("/updates/notes", HandleAsync)
            .WithName("CreateTripNote")
            .Produces<TripUpdateResponse>(StatusCodes.Status201Created)
            .Produces<TripUpdateResponse>(StatusCodes.Status200OK)
            .Produces<ApiError>(StatusCodes.Status400BadRequest)
            .Produces<ApiError>(StatusCodes.Status404NotFound)
            .Produces<ApiError>(StatusCodes.Status409Conflict);
        return group;
    }

    private static async Task<Results<
        Created<TripUpdateResponse>,
        Ok<TripUpdateResponse>,
        BadRequest<ApiError>,
        NotFound<ApiError>,
        Conflict<ApiError>>> HandleAsync(
        Guid tripId,
        CreateTripNoteRequest request,
        ICurrentUser currentUser,
        ITripAccessResolver accessResolver,
        TripUpdateNoteValidator validator,
        TripUpdateService service,
        IClock clock,
        CancellationToken cancellationToken)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            return TypedResults.BadRequest(validation.Error!);
        }

        var callerId = currentUser.UserId;
        var access = await accessResolver.ResolveAsync(callerId, tripId, cancellationToken);
        if (access is null || !access.CanEditContent())
        {
            return TypedResults.NotFound(ApiError.NotFoundOrDenied());
        }

        var actor = new TripUpdateActorContext(
            callerId,
            currentUser.Email,
            SafeDisplayName(currentUser.DisplayName, callerId, currentUser.Email));
        var result = await service.AddNoteAsync(
            access.OwnerUserId,
            tripId,
            actor,
            request,
            clock.UtcNow,
            cancellationToken);

        return result.Status switch
        {
            TripUpdateServiceStatus.Success when result.IsCreated
                => TypedResults.Created($"/api/trips/{tripId}/updates", result.Entry!),
            TripUpdateServiceStatus.Success => TypedResults.Ok(result.Entry!),
            TripUpdateServiceStatus.Conflict => TypedResults.Conflict(ApiError.ValidationFailed(
                "This note request id was already used for different text.")),
            _ => TypedResults.NotFound(ApiError.NotFoundOrDenied())
        };
    }

    private static string? SafeDisplayName(string? name, string userId, string? email)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var trimmed = name.Trim();
        if (string.Equals(trimmed, userId, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrWhiteSpace(email)
                && string.Equals(trimmed, email.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }
        return trimmed.Length <= TripUpdateLimits.MaximumActorDisplayNameLength
            ? trimmed
            : trimmed[..TripUpdateLimits.MaximumActorDisplayNameLength];
    }
}
