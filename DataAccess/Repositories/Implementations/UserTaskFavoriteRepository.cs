using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class UserTaskFavoriteRepository : IUserTaskFavoriteRepository
{
    private readonly AppDbContext _context;

    public UserTaskFavoriteRepository(AppDbContext context) => _context = context;

    public async Task<List<Guid>> GetTaskIdsAsync(Guid ownerUserId) =>
        await _context.UserTaskFavorites
            .AsNoTracking()
            .Where(f => f.OwnerUserId == ownerUserId)
            .OrderBy(f => f.CreatedAt)
            .Select(f => f.TaskId)
            .ToListAsync();

    public Task<bool> ExistsAsync(Guid ownerUserId, Guid taskId) =>
        _context.UserTaskFavorites
            .AsNoTracking()
            .AnyAsync(f => f.OwnerUserId == ownerUserId && f.TaskId == taskId);

    public async Task AddAsync(UserTaskFavorite favorite)
    {
        _context.UserTaskFavorites.Add(favorite);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveAsync(Guid ownerUserId, Guid taskId)
    {
        var favorite = await _context.UserTaskFavorites
            .FirstOrDefaultAsync(f => f.OwnerUserId == ownerUserId && f.TaskId == taskId);
        if (favorite is null)
            return;

        _context.UserTaskFavorites.Remove(favorite);
        await _context.SaveChangesAsync();
    }
}
