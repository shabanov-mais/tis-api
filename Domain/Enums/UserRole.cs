namespace TaskApi.Domain.Enums;

public enum UserRole
{
    Employee,
    Deputy,
    DepartmentAdmin,
    Admin,
    SuperAdmin
}

public static class UserRoleValues
{
    public static bool TryParse(string? value, out UserRole role)
    {
        switch (value)
        {
            case "İşçi":
            case nameof(UserRole.Employee):
                role = UserRole.Employee;
                return true;
            case "Müavin":
            case nameof(UserRole.Deputy):
                role = UserRole.Deputy;
                return true;
            case "BolmeAdmin":
            case nameof(UserRole.DepartmentAdmin):
                role = UserRole.DepartmentAdmin;
                return true;
            case nameof(UserRole.Admin):
                role = UserRole.Admin;
                return true;
            case nameof(UserRole.SuperAdmin):
                role = UserRole.SuperAdmin;
                return true;
            default:
                role = default;
                return false;
        }
    }

    // DB-də ingilis dəyərləri saxlanılır (role.ToString()).
    // TryParse köhnə azərbaycanca dəyərləri ("İşçi"/"Müavin"/"BolmeAdmin") də qəbul edir —
    // bu, köhnə sətirlərlə və geri qaytarma (rollback) ilə uyğunluq üçündür.
    public static string ToStoredValue(UserRole role) => role.ToString();

    public static string ToApiValue(string? value) =>
        TryParse(value, out var role) ? role.ToString() : value ?? string.Empty;

    public static bool Is(string? value, UserRole role) =>
        TryParse(value, out var parsed) && parsed == role;

    public static bool CanManageUsers(UserRole role) =>
        role is UserRole.Admin or UserRole.DepartmentAdmin or UserRole.SuperAdmin;

    public static int AdministrativeRank(string? value)
    {
        if (!TryParse(value, out var role))
            return 0;

        return role switch
        {
            UserRole.SuperAdmin => 3,
            UserRole.Admin => 2,
            UserRole.DepartmentAdmin => 1,
            _ => 0
        };
    }
}
