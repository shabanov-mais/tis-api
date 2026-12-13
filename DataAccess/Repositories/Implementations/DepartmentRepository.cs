using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly AppDbContext _context;

    public DepartmentRepository(AppDbContext context) => _context = context;

    public Task<List<Department>> GetAllWithDetailsAsync(Guid? institutionId = null)
    {
        IQueryable<Department> query = _context.Departments
            .Include(b => b.Institution)
            .Include(b => b.Users);

        if (institutionId.HasValue)
            query = query.Where(b => b.InstitutionId == institutionId.Value);

        return query.ToListAsync();
    }

    public Task<List<Department>> GetByInstitutionIdWithDetailsAsync(Guid? institutionId) =>
        _context.Departments
            .Include(b => b.Institution)
            .Include(b => b.Users)
            .Where(b => b.InstitutionId == institutionId)
            .ToListAsync();

    public Task<List<Department>> GetByDepartmentIdWithDetailsAsync(Guid? departmentId) =>
        _context.Departments
            .Include(b => b.Institution)
            .Include(b => b.Users)
            .Where(b => b.Id == departmentId)
            .ToListAsync();

    public async Task<Department?> GetByIdAsync(Guid id) =>
        await _context.Departments.FindAsync(id);

    public Task<Department?> GetByIdWithUsersAsync(Guid id) =>
        _context.Departments
            .Include(b => b.Users)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task AddAsync(Department department)
    {
        _context.Departments.Add(department);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Department department)
    {
        _context.Departments.Remove(department);
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
