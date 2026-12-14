namespace TaskApi.Business.Services.Interfaces;

public interface IUserFavoriteService
{
    Task<List<Guid>> GetMineAsync(Guid callerId);
    Task AddAsync(Guid callerId, Guid favoriteUserId);
    Task RemoveAsync(Guid callerId, Guid favoriteUserId);
}
