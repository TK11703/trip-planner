using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using System.Globalization;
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

        if (!TryGetSingleQueryValue(request, "q", out var searchValue)
            || !TryGetSingleQueryValue(request, "from", out var fromValue)
            || !TryGetSingleQueryValue(request, "to", out var toValue))
        {
            return TypedResults.BadRequest(ApiError.ValidationFailed(
                "Search and date filters must each be supplied at most once.", "filters"));
        }

        var search = searchValue?.Trim();
        if (search is { Length: > 100 } || search?.Any(char.IsControl) == true)
        {
            return TypedResults.BadRequest(ApiError.ValidationFailed(
                "Search text must be 100 characters or fewer and contain no control characters.", "q"));
        }
        if (string.IsNullOrEmpty(search)) search = null;

        if (!TryParseDate(fromValue, "from", out var dateFrom, out var fromError))
            return TypedResults.BadRequest(ApiError.ValidationFailed(fromError!, "from"));
        if (!TryParseDate(toValue, "to", out var dateTo, out var toError))
            return TypedResults.BadRequest(ApiError.ValidationFailed(toError!, "to"));
        if (dateFrom is { } start && dateTo is { } end && start > end)
        {
            return TypedResults.BadRequest(ApiError.ValidationFailed(
                "The start of the date range must be on or before its end.", "from"));
        }

        var ownerId = currentUser.UserId;
        var effectivePage = QueryLimits.CoerceTripPage(page);
        var effectivePageSize = QueryLimits.CoerceTripPageSize(pageSize);
        var hasFilters = search is not null || fromValue is not null || toValue is not null;
        var trips = hasFilters
            ? await repository.GetFilteredPageAsync(ownerId, currentUser.Email, scope, search, dateFrom, dateTo,
                effectivePage, effectivePageSize, cancellationToken)
            : scope == TripListScope.Accessible
                ? await repository.GetPageAsync(ownerId, currentUser.Email, effectivePage, effectivePageSize, cancellationToken)
                : await repository.GetScopedPageAsync(ownerId, currentUser.Email, scope, effectivePage, effectivePageSize, cancellationToken);
        await audit.RecordAsync(ownerId, AuditOperations.TripRead, "trip-list", null, AuditResults.Success, clock.UtcNow, cancellationToken);
        return TypedResults.Ok(trips);
    }

    private static bool TryGetSingleQueryValue(HttpRequest request, string key, out string? value)
    {
        value = null;
        if (!request.Query.TryGetValue(key, out var values)) return true;
        if (values.Count != 1) return false;
        value = values[0];
        return value is not null;
    }

    private static bool TryParseDate(string? value, string field, out DateOnly? date, out string? error)
    {
        date = null;
        error = null;
        if (value is null) return true;
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }

        error = $"The {field} date must use yyyy-MM-dd format.";
        return false;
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
