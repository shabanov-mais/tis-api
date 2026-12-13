namespace TaskApi.Business.Dtos.Responses;

public class UserDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? FatherName { get; set; }
    public string? Rank { get; set; }
    public bool? IsMilitaryRank { get; set; }
    public int? RankHierarchyOrder { get; set; }
    public string? Position { get; set; }
    public Guid? InstitutionId { get; set; }
    public Guid? DepartmentId { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
