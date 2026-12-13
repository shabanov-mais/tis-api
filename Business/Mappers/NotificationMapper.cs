namespace TaskApi.Business.Mappers;

public static class NotificationMapper
{
    public static UserNotificationDto ToDto(UserNotification notification) => new()
    {
        Id = notification.Id,
        Type = notification.Type,
        Title = notification.Title,
        Message = notification.Message,
        CreatedAt = notification.CreatedAt,
        IsRead = notification.IsRead,
        ReadAt = notification.ReadAt,
        RelatedEntityType = notification.RelatedEntityType,
        RelatedEntityId = notification.RelatedEntityId
    };
}
