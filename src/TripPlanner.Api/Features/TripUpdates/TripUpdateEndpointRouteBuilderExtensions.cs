using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Extensions;

namespace TripPlanner.Api.Features.TripUpdates;

public static class TripUpdateEndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapTripUpdateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/trips/{tripId:guid}")
            .RequireAuthorization(WebApplicationBuilderExtensions.AuthenticatedUserPolicy)
            .WithTags("Trip Updates");

        group.MapGetTripUpdates();
        group.MapCreateTripNote();
        return endpoints;
    }
}
