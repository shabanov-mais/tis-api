namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface INotificationRepository
{
    Task<List<UserNotification>> GetByUserIdAsync(Guid userId, bool unreadOnly);
    Task<int> GetUnreadCountAsync(Guid userId);
    Task<UserNotification?> GetByIdAndUserIdAsync(Guid id, Guid userId);
    Task AddRangeAsync(IEnumerable<UserNotification> notifications);
    Task DeleteAsync(UserNotification notification);
    Task DeleteAllByUserIdAsync(Guid userId);
    Task SaveChangesAsync();
}
