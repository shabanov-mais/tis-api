using TaskApi.Business.Mappers;
using TaskApi.Business.Services.Interfaces;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class RankService : IRankService
{
    private readonly IUserRankRepository _userRankRepository;

    public RankService(IUserRankRepository userRankRepository) =>
        _userRankRepository = userRankRepository;

    public async Task<List<UserRankDto>> GetAllAsync()
    {
        var ranks = await _userRankRepository.GetAllOrderedAsync();
        return ranks.Select(UserRankMapper.ToDto).ToList();
    }
}
