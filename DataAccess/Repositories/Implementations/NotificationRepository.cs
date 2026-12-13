using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _context;

    public NotificationRepository(AppDbContext context) => _context = context;

    public Task<List<UserNotification>> GetByUserIdAsync(Guid userId, bool unreadOnly)
    {
        var query = _context.UserNotifications.Where(n => n.UserId == userId);
        if (unreadOnly)
            query = query.Where(n => !n.IsRead);

        return query
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }

    public Task<int> GetUnreadCountAsync(Guid userId) =>
        _context.UserNotifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public Task<UserNotification?> GetByIdAndUserIdAsync(Guid id, Guid userId) =>
        _context.UserNotifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

    public async Task AddRangeAsync(IEnumerable<UserNotification> notifications)
    {
        _context.UserNotifications.AddRange(notifications);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(UserNotification notification)
    {
        _context.UserNotifications.Remove(notification);
        await _context.SaveChangesAsync();
    }

    public Task DeleteAllByUserIdAsync(Guid userId) =>
        _context.UserNotifications
            .Where(n => n.UserId == userId)
            .ExecuteDeleteAsync();

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
