namespace TaskApi.Domain.Entities;

public class TaskAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TaskId { get; set; }
    public TaskItem Task { get; set; } = null!;
    public Guid AssigneeId { get; set; }
    public AppUser Assignee { get; set; } = null!;
    public Guid? DelegatedById { get; set; }
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Pending;

    public bool IsObserver { get; set; } = false;

    // Yalnız məlumat üçün təyin olunub: icra etmir, status vermir.
    public bool IsInformational { get; set; } = false;

    // Məlumat xarakterli təyinatı təsdiqləyib
    public bool IsInfoAcknowledged { get; set; } = false;

    public DateTime? InfoAcknowledgedAt { get; set; }

    public bool IsSeen { get; set; } = false;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StatusChangedAt { get; set; }
}