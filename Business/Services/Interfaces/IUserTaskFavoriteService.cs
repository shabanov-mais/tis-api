namespace TaskApi.Business.Services.Interfaces;

public interface IUserTaskFavoriteService
{
    Task<List<Guid>> GetMineAsync(Guid callerId);
    Task AddAsync(Guid callerId, Guid taskId);
    Task RemoveAsync(Guid callerId, Guid taskId);
}
