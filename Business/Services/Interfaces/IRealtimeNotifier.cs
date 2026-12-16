namespace TaskApi.Business.Services.Interfaces;

public interface IRealtimeNotifier
{
    Task NotifyNotificationCreatedAsync(Guid userId, UserNotificationDto notification);
    Task NotifyNotificationUpdatedAsync(Guid userId, UserNotificationDto notification);
    Task NotifyNotificationDeletedAsync(Guid userId, Guid notificationId);
    Task NotifyNotificationsClearedAsync(Guid userId);
    Task NotifyTaskChangedAsync(IEnumerable<Guid> userIds, Guid taskId, string action, Guid actorId);
    Task NotifyChatMessageChangedAsync(IEnumerable<Guid> userIds, ChatMessageChangedEventDto change);
    Task NotifyAnnouncementChangedAsync(IEnumerable<Guid> userIds, AnnouncementChangedEventDto change);
    Task NotifyPresenceChangedAsync(IReadOnlyCollection<string> onlineLogins);
}
