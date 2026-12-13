namespace TaskApi.Business.Mappers;

public static class UserMapper
{
    public static UserDto ToDto(AppUser user, IReadOnlyCollection<UserRank> ranks)
    {
        var rank = ranks.FirstOrDefault(r => string.Equals(
            r.Name, user.Rank?.Trim(), StringComparison.OrdinalIgnoreCase));
        return ToDto(user, rank);
    }

    public static UserDto ToDto(AppUser user, UserRank? rank) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Username = user.UserName ?? string.Empty,
        Role = UserRoleValues.ToApiValue(user.Role),
        Department = user.Department,
        FatherName = user.FatherName,
        Rank = user.Rank,
        IsMilitaryRank = rank?.IsMilitary,
        RankHierarchyOrder = rank?.HierarchyOrder,
        Position = user.Position,
        InstitutionId = user.InstitutionId,
        DepartmentId = user.DepartmentId,
        LastLoginAt = user.LastLoginAt
    };

    public static AppUser ToAppUser(
        RegisterDto dto,
        string storedRole,
        string? rankName,
        Guid? institutionId,
        Guid? departmentId) => new()
    {
        FullName = dto.FullName,
        Department = dto.Department,
        UserName = dto.Username,
        Role = storedRole,
        FatherName = dto.FatherName?.Trim(),
        Rank = rankName,
        Position = dto.Position?.Trim(),
        InstitutionId = institutionId,
        DepartmentId = departmentId
    };

    public static void ApplyUpdate(
        AppUser user,
        UpdateUserDto dto,
        string newRole,
        string? rankName,
        bool canChangeOrganizationScope)
    {
        user.FullName = dto.FullName;
        user.Role = newRole;
        user.FatherName = dto.FatherName;
        user.Rank = rankName;
        user.Position = dto.Position;
        if (canChangeOrganizationScope)
        {
            if (dto.InstitutionId.HasValue) user.InstitutionId = dto.InstitutionId;
            if (dto.DepartmentId.HasValue) user.DepartmentId = dto.DepartmentId;
        }
    }
}
