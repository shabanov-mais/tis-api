using Microsoft.AspNetCore.SignalR;
using TaskApi.Business.Services.Interfaces;
using TaskApi.Presentation.Hubs;

namespace TaskApi.Presentation.Services;

/// <summary>
/// SignalR hub üzərindən istifadəçilərə push göndərir. Push uğursuzluğu
/// əsas əməliyyatı (DB yazıldıqdan sonra çağırılır) poza bilməz — ona görə
/// bütün göndərmələr udulur və yalnız loglanır.
/// </summary>
public class RealtimeNotifier(
    IHubContext<RealtimeHub, IRealtimeClient> hubContext,
    ILogger<RealtimeNotifier> logger) : IRealtimeNotifier
{
    public Task NotifyNotificationCreatedAsync(Guid userId, UserNotificationDto notification) =>
        SendToUserAsync(userId, client => client.NotificationCreated(notification));

    public Task NotifyNotificationUpdatedAsync(Guid userId, UserNotificationDto notification) =>
        SendToUserAsync(userId, client => client.NotificationUpdated(notification));

    public Task NotifyNotificationDeletedAsync(Guid userId, Guid notificationId) =>
        SendToUserAsync(userId, client => client.NotificationDeleted(notificationId));

    public Task NotifyNotificationsClearedAsync(Guid userId) =>
        SendToUserAsync(userId, client => client.NotificationsCleared());

    public async Task NotifyTaskChangedAsync(IEnumerable<Guid> userIds, Guid taskId, string action, Guid actorId)
    {
        var change = new TaskChangedEventDto { TaskId = taskId, Action = action, ActorId = actorId };
        foreach (var userId in DistinctUserIds(userIds))
            await SendToUserAsync(userId, client => client.TaskChanged(change));
    }

    public async Task NotifyChatMessageChangedAsync(IEnumerable<Guid> userIds, ChatMessageChangedEventDto change)
    {
        foreach (var userId in DistinctUserIds(userIds))
            await SendToUserAsync(userId, client => client.ChatMessageChanged(change));
    }

    public async Task NotifyAnnouncementChangedAsync(IEnumerable<Guid> userIds, AnnouncementChangedEventDto change)
    {
        foreach (var userId in DistinctUserIds(userIds))
            await SendToUserAsync(userId, client => client.AnnouncementChanged(change));
    }

    public async Task NotifyPresenceChangedAsync(IReadOnlyCollection<string> onlineLogins)
    {
        try
        {
            await hubContext.Clients.All.PresenceChanged(onlineLogins.ToList());
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Presence dəyişikliyi göndərilə bilmədi.");
        }
    }

    private async Task SendToUserAsync(Guid userId, Func<IRealtimeClient, Task> send)
    {
        if (userId == Guid.Empty) return;

        try
        {
            // Clients.User, hub qoşulmasında istifadə olunan UserIdentifier-ə görə işləyir
            // (JWT-dəki NameIdentifier claim = istifadəçi Guid-i).
            await send(hubContext.Clients.User(userId.ToString()));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "İstifadəçiyə ({UserId}) realtime hadisəsi göndərilə bilmədi.", userId);
        }
    }

    private static IEnumerable<Guid> DistinctUserIds(IEnumerable<Guid> userIds) =>
        userIds.Where(id => id != Guid.Empty).Distinct();
}
