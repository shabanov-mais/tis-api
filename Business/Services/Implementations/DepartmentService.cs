using Microsoft.AspNetCore.Identity;
using TaskApi.Business.Mappers;
using TaskApi.DataAccess.Repositories.Interfaces;
using TaskApi.Business.Exceptions;
using TaskApi.Business.Helpers;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IInstitutionRepository _institutionRepository;
    private readonly UserManager<AppUser> _userManager;

    public DepartmentService(
        IDepartmentRepository departmentRepository,
        IInstitutionRepository institutionRepository,
        UserManager<AppUser> userManager)
    {
        _departmentRepository = departmentRepository;
        _institutionRepository = institutionRepository;
        _userManager = userManager;
    }

    public async Task<List<DepartmentDto>> GetAllAsync(
        Guid callerId,
        Guid? institutionId)
    {
        var user = await GetUserAsync(callerId);
        if (user is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);

        List<Department> departments;
        if (UserRoleValues.Is(user.Role, UserRole.SuperAdmin))
            departments = await _departmentRepository.GetAllWithDetailsAsync(institutionId);
        else if (UserRoleValues.Is(user.Role, UserRole.Admin))
            departments = await _departmentRepository.GetByInstitutionIdWithDetailsAsync(user.InstitutionId);
        else if (UserRoleValues.Is(user.Role, UserRole.DepartmentAdmin))
            departments = await _departmentRepository.GetByDepartmentIdWithDetailsAsync(user.DepartmentId);
        else
            departments = await _departmentRepository.GetAllWithDetailsAsync();

        return departments.Select(DepartmentMapper.ToDto).ToList();
    }

    public async Task<DepartmentDto> CreateAsync(
        CreateDepartmentDto dto,
        Guid callerId)
    {
        if (!await CanManageInstitutionAsync(callerId, dto.InstitutionId))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        var institution = await _institutionRepository.GetByIdAsync(dto.InstitutionId);
        if (institution is null)
            throw new ServiceException(ServiceErrorKind.BadRequest, message: "Müəssisə tapılmadı.");

        if (!string.IsNullOrWhiteSpace(dto.AdminUsername) &&
            await _userManager.FindByNameAsync(dto.AdminUsername) is not null)
            throw new ServiceException(ServiceErrorKind.BadRequest, message: "Bu login artıq istifadə olunub.");

        var department = DepartmentMapper.ToEntity(dto);

        await _departmentRepository.AddAsync(department);

        if (!string.IsNullOrWhiteSpace(dto.AdminUsername) &&
            !string.IsNullOrWhiteSpace(dto.AdminFullName) &&
            !string.IsNullOrWhiteSpace(dto.AdminPassword))
        {
            var adminUser = DepartmentMapper.ToAdminUser(dto, department.Id);

            var result = await _userManager.CreateAsync(adminUser, dto.AdminPassword);
            if (!result.Succeeded)
            {
                await _departmentRepository.DeleteAsync(department);
                throw new ServiceException(ServiceErrorKind.BadRequest, errors: result.Errors.Select(IdentityErrorLocalizer.Localize).ToList());
            }
        }

        return DepartmentMapper.ToDto(department, institution.Name, 0);
    }

    public async Task<DepartmentDto> UpdateAsync(
        Guid id,
        UpdateDepartmentDto dto,
        Guid callerId)
    {
        var department = await _departmentRepository.GetByIdAsync(id);
        if (department is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        if (!await CanManageInstitutionAsync(callerId, department.InstitutionId))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        DepartmentMapper.ApplyUpdate(department, dto);

        await _departmentRepository.SaveChangesAsync();
        return DepartmentMapper.ToDto(department);
    }

    public async Task DeleteAsync(Guid id, Guid callerId)
    {
        var department = await _departmentRepository.GetByIdWithUsersAsync(id);
        if (department is null)
            throw new ServiceException(ServiceErrorKind.NotFound);

        if (!await CanManageInstitutionAsync(callerId, department.InstitutionId))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        foreach (var user in department.Users.ToList())
            await _userManager.DeleteAsync(user);

        await _departmentRepository.DeleteAsync(department);
    }

    private Task<AppUser?> GetUserAsync(Guid userId) =>
        _userManager.FindByIdAsync(userId.ToString());

    private async Task<bool> CanManageInstitutionAsync(Guid userId, Guid institutionId)
    {
        var user = await GetUserAsync(userId);
        if (user is null)
            return false;
        if (UserRoleValues.Is(user.Role, UserRole.SuperAdmin))
            return true;
        return UserRoleValues.Is(user.Role, UserRole.Admin) && user.InstitutionId == institutionId;
    }
}
