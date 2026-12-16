using TaskApi.Business.Mappers;
using TaskApi.DataAccess.Repositories.Interfaces;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public NotificationService(
        INotificationRepository notificationRepository,
        IRealtimeNotifier realtimeNotifier)
    {
        _notificationRepository = notificationRepository;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<List<UserNotificationDto>> GetMineAsync(Guid userId, bool unreadOnly)
    {
        var notifications = await _notificationRepository.GetByUserIdAsync(userId, unreadOnly);
        return notifications.Select(NotificationMapper.ToDto).ToList();
    }

    public Task<int> GetUnreadCountAsync(Guid userId) =>
        _notificationRepository.GetUnreadCountAsync(userId);

    public Task<UserNotificationDto?> MarkReadAsync(Guid id, Guid userId) =>
        UpdateReadStateAsync(id, userId, isRead: true);

    public Task<UserNotificationDto?> MarkUnreadAsync(Guid id, Guid userId) =>
        UpdateReadStateAsync(id, userId, isRead: false);

    public async Task<bool> DeleteAsync(Guid id, Guid userId)
    {
        var notification = await _notificationRepository.GetByIdAndUserIdAsync(id, userId);
        if (notification is null)
            return false;

        await _notificationRepository.DeleteAsync(notification);
        await _realtimeNotifier.NotifyNotificationDeletedAsync(userId, id);
        return true;
    }

    public async Task ClearAllAsync(Guid userId)
    {
        await _notificationRepository.DeleteAllByUserIdAsync(userId);
        await _realtimeNotifier.NotifyNotificationsClearedAsync(userId);
    }

    public async Task AddAsync(
        IEnumerable<Guid> userIds,
        Guid actorId,
        NotificationType type,
        string title,
        string message,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null)
    {
        var notifications = userIds
            .Where(id => id != actorId)
            .Distinct()
            .Select(userId => new UserNotification
            {
                UserId = userId,
                Type = type.ToStorageValue(),
                Title = title,
                Message = message,
                RelatedEntityType = relatedEntityType,
                RelatedEntityId = relatedEntityId
            })
            .ToList();

        if (notifications.Count > 0)
        {
            await _notificationRepository.AddRangeAsync(notifications);
            // Push yalnız DB-yə yazıldıqdan sonra göndərilir.
            foreach (var notification in notifications)
                await _realtimeNotifier.NotifyNotificationCreatedAsync(
                    notification.UserId,
                    NotificationMapper.ToDto(notification));
        }
    }

    private async Task<UserNotificationDto?> UpdateReadStateAsync(Guid id, Guid userId, bool isRead)
    {
        var notification = await _notificationRepository.GetByIdAndUserIdAsync(id, userId);
        if (notification is null)
            return null;

        notification.IsRead = isRead;
        notification.ReadAt = isRead ? DateTime.UtcNow : null;
        await _notificationRepository.SaveChangesAsync();
        var dto = NotificationMapper.ToDto(notification);
        await _realtimeNotifier.NotifyNotificationUpdatedAsync(userId, dto);
        return dto;
    }
}
