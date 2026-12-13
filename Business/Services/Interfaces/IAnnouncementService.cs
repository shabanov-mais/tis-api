namespace TaskApi.Business.Services.Interfaces;

public interface IAnnouncementService
{
    Task<List<AnnouncementDto>> GetMineAsync(
        Guid userId,
        string userLogin);
    Task<List<AnnouncementDto>> GetAllAsync(Guid userId);
    Task<AnnouncementDto> CreateAsync(
        CreateAnnouncementDto dto,
        Guid userId);
    Task MarkReadAsync(Guid id, string userLogin);
    Task DeleteAsync(Guid id, Guid userId);
}
