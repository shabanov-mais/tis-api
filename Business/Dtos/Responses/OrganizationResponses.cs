namespace TaskApi.Business.Dtos.Responses;

public class InstitutionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AdminUsername { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int UserCount { get; set; }
    public int DepartmentCount { get; set; }
    public string? Logo { get; set; }
}

public class DepartmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid InstitutionId { get; set; }
    public string? InstitutionName { get; set; }
    public string? AdminUsername { get; set; }
    public int UserCount { get; set; }
}
