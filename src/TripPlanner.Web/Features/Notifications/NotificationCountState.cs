namespace TripPlanner.Web.Features.Notifications;

/// <summary>Lets the notifications page tell the sidebar that the signed-in user's notification total changed.</summary>
public sealed class NotificationCountState
{
    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}
