namespace TaskApi.Presentation.Hubs;

public interface IRealtimeClient
{
    Task NotificationCreated(UserNotificationDto notification);
    Task NotificationUpdated(UserNotificationDto notification);
    Task NotificationDeleted(Guid notificationId);
    Task NotificationsCleared();
    Task TaskChanged(TaskChangedEventDto change);
    Task ChatMessageChanged(ChatMessageChangedEventDto change);
    Task AnnouncementChanged(AnnouncementChangedEventDto change);
    Task PresenceChanged(List<string> onlineLogins);
}
