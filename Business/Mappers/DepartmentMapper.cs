namespace TaskApi.Business.Mappers;

public static class DepartmentMapper
{
    public static DepartmentDto ToDto(Department department) =>
        ToDto(department, department.Institution?.Name, department.Users.Count);

    public static DepartmentDto ToDto(
        Department department,
        string? institutionName,
        int userCount) => new()
    {
        Id = department.Id,
        Name = department.Name,
        InstitutionId = department.InstitutionId,
        InstitutionName = institutionName,
        AdminUsername = department.AdminUsername,
        UserCount = userCount
    };

    public static Department ToEntity(CreateDepartmentDto dto) => new()
    {
        Name = dto.Name.Trim(),
        InstitutionId = dto.InstitutionId,
        AdminUsername = dto.AdminUsername?.Trim()
    };

    public static AppUser ToAdminUser(CreateDepartmentDto dto, Guid departmentId) => new()
    {
        UserName = dto.AdminUsername!.Trim(),
        FullName = dto.AdminFullName!.Trim(),
        Role = UserRoleValues.ToStoredValue(UserRole.DepartmentAdmin),
        InstitutionId = dto.InstitutionId,
        DepartmentId = departmentId
    };

    public static void ApplyUpdate(Department department, UpdateDepartmentDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Name))
            department.Name = dto.Name.Trim();
    }
}
