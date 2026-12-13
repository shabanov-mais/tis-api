namespace TaskApi.Domain.Entities;

public class Institution
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string AdminUsername { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? Logo { get; set; }

    public ICollection<AppUser> Users { get; set; } = [];
    public ICollection<Department> Departments { get; set; } = [];
}
