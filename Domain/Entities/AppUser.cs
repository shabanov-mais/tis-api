using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace TaskApi.Domain.Entities;

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string Role { get; set; } = UserRoleValues.ToStoredValue(UserRole.Employee);

    public string? FatherName { get; set; }

    public string? Rank { get; set; }

    public string? Position { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public Guid? InstitutionId { get; set; }

    public Guid? DepartmentId { get; set; }

    [ForeignKey(nameof(InstitutionId))]
    public Institution? Institution { get; set; }

    [ForeignKey(nameof(DepartmentId))]
    public Department? DepartmentEntity { get; set; }

    public ICollection<TaskItem> CreatedTasks { get; set; } = [];
    public ICollection<TaskAssignment> Assignments { get; set; } = [];
}
