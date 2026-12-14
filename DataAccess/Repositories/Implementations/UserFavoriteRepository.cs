using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class UserFavoriteRepository : IUserFavoriteRepository
{
    private readonly AppDbContext _context;

    public UserFavoriteRepository(AppDbContext context) => _context = context;

    public async Task<List<Guid>> GetFavoriteUserIdsAsync(Guid ownerUserId) =>
        await _context.UserFavorites
            .AsNoTracking()
            .Where(f => f.OwnerUserId == ownerUserId)
            .OrderBy(f => f.CreatedAt)
            .Select(f => f.FavoriteUserId)
            .ToListAsync();

    public Task<bool> ExistsAsync(Guid ownerUserId, Guid favoriteUserId) =>
        _context.UserFavorites
            .AsNoTracking()
            .AnyAsync(f => f.OwnerUserId == ownerUserId && f.FavoriteUserId == favoriteUserId);

    public async Task AddAsync(UserFavorite favorite)
    {
        _context.UserFavorites.Add(favorite);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveAsync(Guid ownerUserId, Guid favoriteUserId)
    {
        var favorite = await _context.UserFavorites
            .FirstOrDefaultAsync(f => f.OwnerUserId == ownerUserId && f.FavoriteUserId == favoriteUserId);
        if (favorite is null)
            return;

        _context.UserFavorites.Remove(favorite);
        await _context.SaveChangesAsync();
    }
}
