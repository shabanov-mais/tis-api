namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IAnnouncementRepository
{
    Task<List<Announcement>> GetAllWithDetailsAsync();
    Task<Announcement?> GetByIdWithReadsAsync(Guid id);
    Task<Announcement?> GetByIdWithCreatorAsync(Guid id);
    Task AddAsync(Announcement announcement);
    Task AddReadAsync(AnnouncementRead read);
    Task DeleteAsync(Announcement announcement);
}
