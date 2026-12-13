using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class NoteRepository : INoteRepository
{
    private readonly AppDbContext _context;

    public NoteRepository(AppDbContext context) => _context = context;

    public Task<List<Note>> GetByUserLoginAsync(string userLogin) =>
        _context.Notes
            .Where(n => n.UserLogin == userLogin)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

    public async Task<Note?> GetByIdAsync(Guid id) =>
        await _context.Notes.FindAsync(id);

    public async Task AddAsync(Note note)
    {
        _context.Notes.Add(note);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Note note)
    {
        _context.Notes.Remove(note);
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
