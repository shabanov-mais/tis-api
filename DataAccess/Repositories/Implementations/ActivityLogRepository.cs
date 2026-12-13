using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class ActivityLogRepository : IActivityLogRepository
{
    private readonly AppDbContext _context;

    public ActivityLogRepository(AppDbContext context) => _context = context;

    public async Task<List<ActivityLogItem>> GetRecentAsync(
        int limit = 500,
        IReadOnlyCollection<string>? userLogins = null)
    {
        IQueryable<ActivityLogItem> query = _context.ActivityLogs
            .OrderByDescending(log => log.CreatedAt);

        if (userLogins is not null)
            query = query.Where(log => userLogins.Contains(log.UserLogin));

        return await query.Take(limit).ToListAsync();
    }

    public async Task AddAsync(ActivityLogItem item)
    {
        _context.ActivityLogs.Add(item);
        await _context.SaveChangesAsync();
    }
}
