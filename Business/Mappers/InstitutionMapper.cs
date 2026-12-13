namespace TaskApi.Business.Mappers;

public static class InstitutionMapper
{
    public static InstitutionDto ToDto(Institution institution) =>
        ToDto(institution, institution.Users.Count, institution.Departments.Count);

    public static InstitutionDto ToDto(
        Institution institution,
        int userCount,
        int departmentCount) => new()
    {
        Id = institution.Id,
        Name = institution.Name,
        AdminUsername = institution.AdminUsername,
        CreatedAt = institution.CreatedAt,
        UserCount = userCount,
        DepartmentCount = departmentCount,
        Logo = institution.Logo
    };

    public static object ToSummary(Institution institution) =>
        new { institution.Id, institution.Name, institution.Logo };

    public static Institution ToEntity(CreateInstitutionDto dto) => new()
    {
        Name = dto.Name.Trim(),
        AdminUsername = dto.AdminUsername.Trim(),
        CreatedAt = DateTime.UtcNow,
        Logo = dto.Logo
    };

    public static AppUser ToAdminUser(CreateInstitutionDto dto, Guid institutionId) => new()
    {
        UserName = dto.AdminUsername.Trim(),
        FullName = dto.AdminFullName.Trim(),
        Role = UserRoleValues.ToStoredValue(UserRole.Admin),
        InstitutionId = institutionId
    };

    public static void ApplyUpdate(Institution institution, UpdateInstitutionDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Name))
            institution.Name = dto.Name.Trim();
        if (dto.Logo is not null)
            institution.Logo = dto.Logo == "" ? null : dto.Logo;
    }
}
