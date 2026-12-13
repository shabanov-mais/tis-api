using System.ComponentModel.DataAnnotations;

namespace TaskApi.Business.Dtos.Requests;

public class UpdateUserDto
{
    [Required, MinLength(2)]
    public string FullName { get; set; } = string.Empty;

    public string Role { get; set; } = nameof(UserRole.Employee);
    public string? Username { get; set; }
    public string? NewPassword { get; set; }
    public string? FatherName { get; set; }
    public string? Rank { get; set; }
    public string? Position { get; set; }
    public Guid? InstitutionId { get; set; }
    public Guid? DepartmentId { get; set; }
}
