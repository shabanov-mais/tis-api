using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskApi.Business.Mappers;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;
using TaskApi.Business.Exceptions;
using TaskApi.Business.Helpers;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class UserService : IUserService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IUserRepository _userRepository;
    private readonly IUserRankRepository _userRankRepository;
    private readonly AppDbContext _dbContext;

    public UserService(
        UserManager<AppUser> userManager,
        IUserRepository userRepository,
        IUserRankRepository userRankRepository,
        AppDbContext dbContext)
    {
        _userManager = userManager;
        _userRepository = userRepository;
        _userRankRepository = userRankRepository;
        _dbContext = dbContext;
    }

    public async Task<List<UserDto>> GetAllAsync(
        Guid callerId,
        Guid? institutionId,
        Guid? departmentId)
    {
        var caller = await _userManager.FindByIdAsync(callerId.ToString());
        if (caller is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);

        var users = await _userRepository.GetAllAsync(institutionId, departmentId);
        var ranks = await _userRankRepository.GetAllAsync();
        return users.Select(u => UserMapper.ToDto(u, ranks)).ToList();
    }

    public async Task<UserDto> GetByIdAsync(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            throw new ServiceException(ServiceErrorKind.NotFound);
        var ranks = await _userRankRepository.GetAllAsync();
        return UserMapper.ToDto(user, ranks);
    }

    public async Task<UserDto> UpdateAsync(
        Guid id,
        UpdateUserDto dto,
        Guid callerId)
    {
        var caller = await _userManager.FindByIdAsync(callerId.ToString());
        if (caller is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);
        if (!UserRoleValues.TryParse(caller.Role, out var callerRole) ||
            !UserRoleValues.CanManageUsers(callerRole))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        var requestedRank = dto.Rank?.Trim();
        var rank = string.IsNullOrWhiteSpace(requestedRank)
            ? null
            : await _userRankRepository.GetByNameAsync(requestedRank);
        if (!string.IsNullOrWhiteSpace(requestedRank) && rank is null &&
            !string.Equals(requestedRank, user.Rank, StringComparison.Ordinal))
            throw new ServiceException(ServiceErrorKind.BadRequest, message: "Rütbə kataloqda tapılmadı.");

        var newRole = string.IsNullOrWhiteSpace(dto.Role)
            ? user.Role
            : UserRoleValues.TryParse(dto.Role.Trim(), out var parsedNewRole)
                ? UserRoleValues.ToStoredValue(parsedNewRole)
                : dto.Role.Trim();

        if (callerRole != UserRole.SuperAdmin)
        {
            if (callerRole == UserRole.Admin && user.InstitutionId != caller.InstitutionId)
                throw new ServiceException(ServiceErrorKind.Forbidden);
            if (callerRole == UserRole.DepartmentAdmin && user.DepartmentId != caller.DepartmentId)
                throw new ServiceException(ServiceErrorKind.Forbidden);

            if (user.Id == caller.Id)
            {
                if (newRole != caller.Role)
                    throw new ServiceException(ServiceErrorKind.Forbidden);
            }
            else
            {
                if (UserRoleValues.AdministrativeRank(user.Role) >=
                    UserRoleValues.AdministrativeRank(caller.Role))
                    throw new ServiceException(ServiceErrorKind.Forbidden);
                if (UserRoleValues.AdministrativeRank(newRole) >=
                    UserRoleValues.AdministrativeRank(caller.Role))
                    throw new ServiceException(ServiceErrorKind.Forbidden);
            }
        }

        UserMapper.ApplyUpdate(
            user,
            dto,
            newRole,
            rank?.Name ?? requestedRank,
            callerRole == UserRole.SuperAdmin);

        if (!string.IsNullOrWhiteSpace(dto.Username) && dto.Username != user.UserName)
        {
            var existing = await _userManager.FindByNameAsync(dto.Username);
            if (existing is not null)
                throw new ServiceException(ServiceErrorKind.BadRequest, message: "Bu login artıq istifadə olunub.");
            user.UserName = dto.Username;
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            throw new ServiceException(ServiceErrorKind.BadRequest, errors: updateResult.Errors.Select(IdentityErrorLocalizer.Localize).ToList());

        if (!string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passwordResult = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);
            if (!passwordResult.Succeeded)
                throw new ServiceException(ServiceErrorKind.BadRequest, errors: passwordResult.Errors.Select(IdentityErrorLocalizer.Localize).ToList());
        }

        var ranks = await _userRankRepository.GetAllAsync();
        return UserMapper.ToDto(user, ranks);
    }

    public async Task DeleteAsync(Guid id, Guid callerId)
    {
        var caller = await _userManager.FindByIdAsync(callerId.ToString());
        if (caller is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);
        if (!UserRoleValues.TryParse(caller.Role, out var callerRole) ||
            !UserRoleValues.CanManageUsers(callerRole))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        if (id == caller.Id)
            throw new ServiceException(ServiceErrorKind.BadRequest, message: "Özünüzü silə bilməzsiniz.");

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        if (callerRole != UserRole.SuperAdmin)
        {
            if (callerRole == UserRole.Admin && user.InstitutionId != caller.InstitutionId)
                throw new ServiceException(ServiceErrorKind.Forbidden);
            if (callerRole == UserRole.DepartmentAdmin && user.DepartmentId != caller.DepartmentId)
                throw new ServiceException(ServiceErrorKind.Forbidden);
            if (UserRoleValues.AdministrativeRank(user.Role) >=
                UserRoleValues.AdministrativeRank(caller.Role))
                throw new ServiceException(ServiceErrorKind.Forbidden);
        }

        // Yaradıcı olduğu tasklar silinməyə mane olur — əvvəlcə onu bildiririk
        var createdTasksCount = await _dbContext.Tasks.CountAsync(t => t.CreatorId == id);
        if (createdTasksCount > 0)
            throw new ServiceException(ServiceErrorKind.BadRequest,
                message: "Bu istifadəçi task yaradıb, silinə bilməz. Əvvəlcə onun yaratdığı taskları silin.");

        // FK NoAction olan əlaqələri təmizləyirik (assignment-lər, alt tapşırıq
        // təyinatları və oxunma qeydləri), yoxsa DB foreign key xətası verirdi.
        // Şərhlər və bildirişlər DB cascade ilə silinir.
        await _dbContext.TaskCommentReads.Where(r => r.UserId == id).ExecuteDeleteAsync();
        await _dbContext.Set<SubTaskAssignment>().Where(a => a.AssigneeId == id).ExecuteDeleteAsync();
        await _dbContext.TaskAssignments.Where(a => a.AssigneeId == id).ExecuteDeleteAsync();

        IdentityResult result;
        try
        {
            result = await _userManager.DeleteAsync(user);
        }
        catch (DbUpdateException)
        {
            throw new ServiceException(ServiceErrorKind.BadRequest,
                message: "Bu istifadəçi silinə bilmədi: ona aid qeydlər var.");
        }

        if (!result.Succeeded)
            throw new ServiceException(ServiceErrorKind.BadRequest, errors: result.Errors.Select(IdentityErrorLocalizer.Localize).ToList());
    }
}
