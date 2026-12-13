using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class AnnouncementRepository : IAnnouncementRepository
{
    private readonly AppDbContext _context;

    public AnnouncementRepository(AppDbContext context) => _context = context;

    public Task<List<Announcement>> GetAllWithDetailsAsync() =>
        _context.Announcements
            .Include(a => a.Reads)
            .Include(a => a.Creator)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

    public Task<Announcement?> GetByIdWithReadsAsync(Guid id) =>
        _context.Announcements
            .Include(a => a.Reads)
            .FirstOrDefaultAsync(a => a.Id == id);

    public Task<Announcement?> GetByIdWithCreatorAsync(Guid id) =>
        _context.Announcements
            .Include(a => a.Creator)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task AddAsync(Announcement announcement)
    {
        _context.Announcements.Add(announcement);
        await _context.SaveChangesAsync();
    }

    public async Task AddReadAsync(AnnouncementRead read)
    {
        _context.AnnouncementReads.Add(read);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Announcement announcement)
    {
        _context.Announcements.Remove(announcement);
        await _context.SaveChangesAsync();
    }
}
