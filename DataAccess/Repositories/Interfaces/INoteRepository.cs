namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface INoteRepository
{
    Task<List<Note>> GetByUserLoginAsync(string userLogin);
    Task<Note?> GetByIdAsync(Guid id);
    Task AddAsync(Note note);
    Task DeleteAsync(Note note);
    Task SaveChangesAsync();
}
