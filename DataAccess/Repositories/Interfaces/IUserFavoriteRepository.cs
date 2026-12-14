namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IUserFavoriteRepository
{
    Task<List<Guid>> GetFavoriteUserIdsAsync(Guid ownerUserId);
    Task<bool> ExistsAsync(Guid ownerUserId, Guid favoriteUserId);
    Task AddAsync(UserFavorite favorite);
    Task RemoveAsync(Guid ownerUserId, Guid favoriteUserId);
}
