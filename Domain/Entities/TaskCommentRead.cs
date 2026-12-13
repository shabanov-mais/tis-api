namespace TaskApi.Domain.Entities;

public class TaskCommentRead
{
    public Guid CommentId { get; set; }
    public TaskComment Comment { get; set; } = null!;
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public DateTime ReadAt { get; set; } = DateTime.UtcNow;
}
