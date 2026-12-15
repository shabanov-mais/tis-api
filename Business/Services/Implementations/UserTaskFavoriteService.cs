using TaskApi.Business.Exceptions;
using TaskApi.Business.Services.Interfaces;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class UserTaskFavoriteService : IUserTaskFavoriteService
{
    private readonly IUserRepository _userRepository;
    private readonly ITaskRepository _taskRepository;
    private readonly IUserTaskFavoriteRepository _favoriteRepository;

    public UserTaskFavoriteService(
        IUserRepository userRepository,
        ITaskRepository taskRepository,
        IUserTaskFavoriteRepository favoriteRepository)
    {
        _userRepository = userRepository;
        _taskRepository = taskRepository;
        _favoriteRepository = favoriteRepository;
    }

    public async Task<List<Guid>> GetMineAsync(Guid callerId)
    {
        await GetCallerOrThrowAsync(callerId);
        return await _favoriteRepository.GetTaskIdsAsync(callerId);
    }

    public async Task AddAsync(Guid callerId, Guid taskId)
    {
        var caller = await GetCallerOrThrowAsync(callerId);

        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId);
        if (task is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        if (!await CanAccessTaskAsync(caller, task))
            throw new ServiceException(ServiceErrorKind.Forbidden, "Bu tapşırığı favorit edə bilməzsiniz.");

        if (await _favoriteRepository.ExistsAsync(callerId, taskId))
            return;

        await _favoriteRepository.AddAsync(new UserTaskFavorite
        {
            OwnerUserId = callerId,
            TaskId = taskId
        });
    }

    public async Task RemoveAsync(Guid callerId, Guid taskId)
    {
        await GetCallerOrThrowAsync(callerId);
        await _favoriteRepository.RemoveAsync(callerId, taskId);
    }

    private async Task<AppUser> GetCallerOrThrowAsync(Guid callerId)
    {
        var caller = await _userRepository.GetByIdAsync(callerId);
        if (caller is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);
        return caller;
    }

    private async Task<bool> CanAccessTaskAsync(AppUser caller, TaskItem task)
    {
        if (task.CreatorId == caller.Id)
            return true;

        if (task.Assignments.Any(a => a.AssigneeId == caller.Id))
            return true;

        if (await _taskRepository.IsObserverAsync(task.Id, caller.Id))
            return true;

        if (!UserRoleValues.TryParse(caller.Role, out var callerRole))
            return false;

        if (callerRole == UserRole.SuperAdmin)
            return true;

        var creator = await _userRepository.GetByIdAsync(task.CreatorId);
        if (creator is null)
            return false;

        if (callerRole == UserRole.Admin)
            return caller.InstitutionId.HasValue && creator.InstitutionId == caller.InstitutionId;

        if (callerRole == UserRole.DepartmentAdmin)
            return caller.DepartmentId.HasValue && creator.DepartmentId == caller.DepartmentId;

        return false;
    }
}
