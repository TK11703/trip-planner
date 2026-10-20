using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Database.Notifications;

namespace TripPlanner.Api.Features.Notifications;

public static class DeleteAllNotificationsEndpoint
{
    public static RouteGroupBuilder MapDeleteAllNotifications(this RouteGroupBuilder group)
    {
        group.MapDelete("/", HandleAsync).WithName("DeleteAllNotifications");
        return group;
    }

    private static async Task<Ok<DeleteAllNotificationsResponse>> HandleAsync(
        ICurrentUser currentUser,
        INotificationRepository repository,
        IClock clock,
        CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAllAsync(currentUser.UserId, clock.UtcNow, cancellationToken);
        return TypedResults.Ok(new DeleteAllNotificationsResponse(deleted));
    }
}
