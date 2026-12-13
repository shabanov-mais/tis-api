namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IUserRankRepository
{
    Task<List<UserRank>> GetAllAsync();
    Task<List<UserRank>> GetAllOrderedAsync();
    Task<UserRank?> GetByNameAsync(string name);
}
