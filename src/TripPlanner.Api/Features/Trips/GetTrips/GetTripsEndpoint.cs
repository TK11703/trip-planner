using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Audit;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Audit;
using TripPlanner.Database.Trips;

namespace TripPlanner.Api.Features.Trips.GetTrips;

public static class GetTripsEndpoint
{
    public static RouteGroupBuilder MapGetTrips(this RouteGroupBuilder group)
    {
        group.MapGet("/", HandleAsync).WithName("GetTrips");
        return group;
    }

    private static async Task<Results<Ok<TripListResponse>, BadRequest<ApiError>>> HandleAsync(
        int? page,
        int? pageSize,
        HttpRequest request,
        ICurrentUser currentUser,
        ITripReadRepository repository,
        IAuditRepository audit,
        IClock clock,
        CancellationToken cancellationToken)
    {
        var scope = TripListScope.Accessible;
        if (request.Query.TryGetValue("scope", out var scopeValues))
        {
            if (scopeValues.Count != 1 || !TryParseScope(scopeValues[0], out scope))
            {
                return TypedResults.BadRequest(ApiError.ValidationFailed(
                    "Scope must be exactly one of: accessible, owned, shared.", "scope"));
            }
        }

        var ownerId = currentUser.UserId;
        var effectivePage = QueryLimits.CoerceTripPage(page);
        var effectivePageSize = QueryLimits.CoerceTripPageSize(pageSize);
        var trips = scope == TripListScope.Accessible
            ? await repository.GetPageAsync(ownerId, currentUser.Email, effectivePage, effectivePageSize, cancellationToken)
            : await repository.GetScopedPageAsync(ownerId, currentUser.Email, scope, effectivePage, effectivePageSize, cancellationToken);
        await audit.RecordAsync(ownerId, AuditOperations.TripRead, "trip-list", null, AuditResults.Success, clock.UtcNow, cancellationToken);
        return TypedResults.Ok(trips);
    }

    private static bool TryParseScope(string? value, out TripListScope scope)
    {
        scope = value switch
        {
            "accessible" => TripListScope.Accessible,
            "owned" => TripListScope.Owned,
            "shared" => TripListScope.Shared,
            _ => (TripListScope)(-1)
        };
        return scope != (TripListScope)(-1);
    }
}
