using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class UserRankRepository : IUserRankRepository
{
    private readonly AppDbContext _context;

    public UserRankRepository(AppDbContext context) => _context = context;

    public Task<List<UserRank>> GetAllAsync() =>
        _context.UserRanks
            .AsNoTracking()
            .ToListAsync();

    public Task<List<UserRank>> GetAllOrderedAsync() =>
        _context.UserRanks
            .AsNoTracking()
            .OrderBy(r => r.IsMilitary ? 0 : 1)
            .ThenBy(r => r.HierarchyOrder)
            .ThenBy(r => r.Name)
            .ToListAsync();

    public async Task<UserRank?> GetByNameAsync(string name)
    {
        // SQLite lower() folds ASCII only, so EF-translated Name.ToLower() never
        // matches .NET-lowered "əsgər"/"çavuş" (Ə/Ç stay uppercase in SQLite).
        // The rank catalog is tiny (~20 rows), so compare in memory instead.
        var ranks = await _context.UserRanks
            .AsNoTracking()
            .ToListAsync();
        return ranks.FirstOrDefault(r =>
            string.Equals(r.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
