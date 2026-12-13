namespace TaskApi.Business.Services.Interfaces;

public interface IRankService
{
    Task<List<UserRankDto>> GetAllAsync();
}
