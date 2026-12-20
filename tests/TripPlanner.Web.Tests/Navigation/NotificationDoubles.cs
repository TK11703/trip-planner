using TripPlanner.Contracts.Notifications;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Navigation;

/// <summary>A notification client that returns a fixed unread total (or fails) and counts how often it was asked.</summary>
internal sealed class CountingNotifications(int unread = 0, Exception? failure = null) : INotificationApiClient
{
    public int RequestCount { get; private set; }

    public Task<int> GetTotalCountAsync(CancellationToken ct = default)
    {
        RequestCount++;
        return failure is null ? Task.FromResult(unread) : Task.FromException<int>(failure);
    }

    public Task<IReadOnlyList<NotificationResponse>> GetListAsync(CancellationToken ct = default) => throw new NotSupportedException();
    public Task<bool> MarkReadAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<int> MarkAllReadAsync(CancellationToken ct = default) => throw new NotSupportedException();
    public Task<CompleteNotificationResponse?> CompleteAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<bool> DeleteAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<int> DeleteAllAsync(CancellationToken ct = default) => throw new NotSupportedException();
    public Task<NotificationPreferencesResponse?> GetPreferencesAsync(CancellationToken ct = default) => throw new NotSupportedException();
    public Task<NotificationPreferenceResponse?> UpdatePreferenceAsync(string category, UpdateNotificationPreferenceRequest request, CancellationToken ct = default) => throw new NotSupportedException();
}
