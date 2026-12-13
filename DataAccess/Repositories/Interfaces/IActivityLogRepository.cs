namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IActivityLogRepository
{
    Task<List<ActivityLogItem>> GetRecentAsync(int limit = 500, IReadOnlyCollection<string>? userLogins = null);
    Task AddAsync(ActivityLogItem item);
}
