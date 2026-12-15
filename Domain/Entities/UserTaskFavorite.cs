namespace TaskApi.Domain.Entities;

public class UserTaskFavorite
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerUserId { get; set; }
    public AppUser OwnerUser { get; set; } = null!;
    public Guid TaskId { get; set; }
    public TaskItem Task { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
