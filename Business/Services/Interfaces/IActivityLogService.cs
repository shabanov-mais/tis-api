namespace TaskApi.Business.Services.Interfaces;

public interface IActivityLogService
{
    Task<List<ActivityLogDto>> GetAllAsync(Guid callerId);
    Task AddAsync(string type, string fullName, string userLogin, string description);
}
