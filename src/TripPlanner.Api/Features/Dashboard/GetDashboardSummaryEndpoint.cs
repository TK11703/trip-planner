using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Audit;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Errors;
using TripPlanner.Database.Audit;

namespace TripPlanner.Api.Features.Dashboard;

public static class GetDashboardSummaryEndpoint
{
    public static RouteGroupBuilder MapGetDashboardSummary(this RouteGroupBuilder group)
    {
        group.MapGet("/summary", HandleAsync).WithName("GetDashboardSummary");
        return group;
    }

    private static async Task<Results<Ok<DashboardSummaryResponse>, BadRequest<ApiError>>> HandleAsync(
        ICurrentUser currentUser,
        IDashboardSummaryService service,
        IAuditRepository audit,
        IClock clock,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (!DashboardLimit.TryParse(request.Query["limit"], out var limit))
        {
            return TypedResults.BadRequest(ApiError.ValidationFailed("limit must be a whole number.", "limit"));
        }

        var summary = await service.GetSummaryAsync(currentUser.UserId, currentUser.Email, limit, cancellationToken);
        await audit.RecordAsync(currentUser.UserId, AuditOperations.TripRead, "trip-list", null, AuditResults.Success, clock.UtcNow, cancellationToken);
        return TypedResults.Ok(summary);
    }
}
