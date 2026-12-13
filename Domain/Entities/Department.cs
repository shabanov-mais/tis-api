using System.ComponentModel.DataAnnotations.Schema;

namespace TaskApi.Domain.Entities;

public class Department
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public Guid InstitutionId { get; set; }

    public string? AdminUsername { get; set; }

    [ForeignKey(nameof(InstitutionId))]
    public Institution? Institution { get; set; }

    public ICollection<AppUser> Users { get; set; } = [];
}
