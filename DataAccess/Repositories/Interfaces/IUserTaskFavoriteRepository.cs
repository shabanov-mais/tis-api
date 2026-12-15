namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IUserTaskFavoriteRepository
{
    Task<List<Guid>> GetTaskIdsAsync(Guid ownerUserId);
    Task<bool> ExistsAsync(Guid ownerUserId, Guid taskId);
    Task AddAsync(UserTaskFavorite favorite);
    Task RemoveAsync(Guid ownerUserId, Guid taskId);
}
