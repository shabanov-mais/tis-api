using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context) => _context = context;

    public Task<AppUser?> GetByIdAsync(Guid id) =>
        _context.Users.FirstOrDefaultAsync(u => u.Id == id);

    public Task<List<AppUser>> GetAllAsync(Guid? institutionId = null, Guid? departmentId = null)
    {
        IQueryable<AppUser> query = _context.Users;
        if (institutionId.HasValue)
            query = query.Where(u => u.InstitutionId == institutionId);
        if (departmentId.HasValue)
            query = query.Where(u => u.DepartmentId == departmentId);

        return query.ToListAsync();
    }

    public async Task<Dictionary<Guid, AppUser>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
            return new Dictionary<Guid, AppUser>();

        return await _context.Users
            .Where(u => idList.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id);
    }

    public Task<List<Guid>> GetIdsByDepartmentAsync(Guid departmentId) =>
        _context.Users
            .Where(u => u.DepartmentId == departmentId)
            .Select(u => u.Id)
            .ToListAsync();

    public Task<List<Guid>> GetIdsByInstitutionAsync(Guid? institutionId)
    {
        IQueryable<AppUser> query = _context.Users;
        if (institutionId.HasValue)
            query = query.Where(u => u.InstitutionId == institutionId);

        return query.Select(u => u.Id).ToListAsync();
    }

    public Task<List<string>> GetLoginsByInstitutionAsync(Guid? institutionId) =>
        _context.Users
            .Where(u => u.InstitutionId == institutionId)
            .Select(u => u.UserName!)
            .ToListAsync();

    public Task<List<string>> GetLoginsByDepartmentAsync(Guid? departmentId) =>
        _context.Users
            .Where(u => u.DepartmentId == departmentId)
            .Select(u => u.UserName!)
            .ToListAsync();

    public Task<List<string>> FilterLoginsByInstitutionAsync(Guid? institutionId, IEnumerable<string> logins)
    {
        var loginList = logins.ToList();
        if (loginList.Count == 0)
            return Task.FromResult(new List<string>());

        return _context.Users
            .Where(u => u.InstitutionId == institutionId
                        && u.UserName != null
                        && loginList.Contains(u.UserName))
            .Select(u => u.UserName!)
            .ToListAsync();
    }

    public Task<List<Guid>> GetIdsByLoginsAsync(IEnumerable<string> logins)
    {
        var loginList = logins.ToList();
        if (loginList.Count == 0)
            return Task.FromResult(new List<Guid>());

        return _context.Users
            .Where(u => u.UserName != null && loginList.Contains(u.UserName))
            .Select(u => u.Id)
            .ToListAsync();
    }
}
