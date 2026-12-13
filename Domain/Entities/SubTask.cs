namespace TaskApi.Domain.Entities;

public class SubTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TaskId { get; set; }
    public TaskItem Task { get; set; } = null!;
    public Guid? AssigneeId { get; set; }
    public AppUser? Assignee { get; set; }
    public ICollection<SubTaskAssignment> AssigneeAssignments { get; set; } = [];
    public Guid? CompletedById { get; set; }
    public AppUser? CompletedBy { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; } = false;
    public SubTaskApprovalStatus ApprovalStatus { get; set; } = SubTaskApprovalStatus.NotSubmitted;
    public Guid? SubmittedById { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public Guid? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SubTaskAssignment
{
    public Guid SubTaskId { get; set; }
    public SubTask SubTask { get; set; } = null!;
    public Guid AssigneeId { get; set; }
    public AppUser Assignee { get; set; } = null!;
}
