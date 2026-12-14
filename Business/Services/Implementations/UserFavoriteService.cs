using Microsoft.AspNetCore.Identity;
using TaskApi.Business.Exceptions;
using TaskApi.Business.Services.Interfaces;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class UserFavoriteService : IUserFavoriteService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IUserFavoriteRepository _favoriteRepository;

    public UserFavoriteService(
        UserManager<AppUser> userManager,
        IUserFavoriteRepository favoriteRepository)
    {
        _userManager = userManager;
        _favoriteRepository = favoriteRepository;
    }

    public async Task<List<Guid>> GetMineAsync(Guid callerId)
    {
        await GetCallerOrThrowAsync(callerId);
        return await _favoriteRepository.GetFavoriteUserIdsAsync(callerId);
    }

    public async Task AddAsync(Guid callerId, Guid favoriteUserId)
    {
        var caller = await GetCallerOrThrowAsync(callerId);

        if (favoriteUserId == callerId)
            throw new ServiceException(ServiceErrorKind.BadRequest, "Özünüzü favoritlərə əlavə edə bilməzsiniz.");

        var target = await _userManager.FindByIdAsync(favoriteUserId.ToString());
        if (target is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        // Müəssisə sərhədi: yalnız öz müəssisəsinin istifadəçisini favorit etmək olar.
        // InstitutionId-si olmayan çağıran (məs. SuperAdmin) üçün məhdudiyyət yoxdur.
        if (caller.InstitutionId is not null && target.InstitutionId != caller.InstitutionId)
            throw new ServiceException(ServiceErrorKind.Forbidden, "Yalnız öz müəssisənizin istifadəçisini favorit edə bilərsiniz.");

        if (await _favoriteRepository.ExistsAsync(callerId, favoriteUserId))
            return;

        await _favoriteRepository.AddAsync(new UserFavorite
        {
            OwnerUserId = callerId,
            FavoriteUserId = favoriteUserId
        });
    }

    public async Task RemoveAsync(Guid callerId, Guid favoriteUserId)
    {
        await GetCallerOrThrowAsync(callerId);
        await _favoriteRepository.RemoveAsync(callerId, favoriteUserId);
    }

    private async Task<AppUser> GetCallerOrThrowAsync(Guid callerId)
    {
        var caller = await _userManager.FindByIdAsync(callerId.ToString());
        if (caller is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);
        return caller;
    }
}
