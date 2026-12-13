using TaskApi.Business.Exceptions;
using TaskApi.Business.Mappers;
using TaskApi.Business.Services.Interfaces;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class ActivityLogService : IActivityLogService
{
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly IUserRepository _userRepository;

    public ActivityLogService(
        IActivityLogRepository activityLogRepository,
        IUserRepository userRepository)
    {
        _activityLogRepository = activityLogRepository;
        _userRepository = userRepository;
    }

    public async Task<List<ActivityLogDto>> GetAllAsync(Guid callerId)
    {
        var user = await _userRepository.GetByIdAsync(callerId);
        if (user is null ||
            !UserRoleValues.TryParse(user.Role, out var userRole) ||
            !UserRoleValues.CanManageUsers(userRole))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        IReadOnlyCollection<string>? scopeLogins = null;
        if (userRole != UserRole.SuperAdmin)
        {
            scopeLogins = userRole == UserRole.Admin
                ? await _userRepository.GetLoginsByInstitutionAsync(user.InstitutionId)
                : await _userRepository.GetLoginsByDepartmentAsync(user.DepartmentId);
        }

        var logs = await _activityLogRepository.GetRecentAsync(500, scopeLogins);
        return logs.Select(ActivityLogMapper.ToDto).ToList();
    }

    public Task AddAsync(string type, string fullName, string userLogin, string description) =>
        _activityLogRepository.AddAsync(ActivityLogMapper.ToEntity(type, fullName, userLogin, description));
}
