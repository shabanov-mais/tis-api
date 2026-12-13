using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class InstitutionRepository : IInstitutionRepository
{
    private readonly AppDbContext _context;

    public InstitutionRepository(AppDbContext context) => _context = context;

    public Task<List<Institution>> GetAllWithDetailsAsync() =>
        _context.Institutions
            .Include(m => m.Users)
            .Include(m => m.Departments)
            .ToListAsync();

    public async Task<Institution?> GetByIdAsync(Guid id) =>
        await _context.Institutions.FindAsync(id);

    public Task<Institution?> GetByIdWithDetailsAsync(Guid id) =>
        _context.Institutions
            .Include(m => m.Users)
            .Include(m => m.Departments)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task AddAsync(Institution institution)
    {
        _context.Institutions.Add(institution);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Institution institution)
    {
        _context.Institutions.Remove(institution);
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
