namespace TaskApi.Business.Dtos.Responses;

public class TaskResponseDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Priority { get; set; } = string.Empty;
    public DateTime? Deadline { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsSelfAssigned { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string CompletionApprovalStatus { get; set; } =
        nameof(TaskCompletionApprovalStatus.NotSubmitted);
    public Guid? CompletionSubmittedById { get; set; }
    public DateTime? CompletionSubmittedAt { get; set; }
    public Guid? CompletionReviewerId { get; set; }
    public Guid? CompletionReviewedById { get; set; }
    public DateTime? CompletionReviewedAt { get; set; }
    public string CreatorName { get; set; } = string.Empty;
    public string CreatorLogin { get; set; } = string.Empty;
    public List<string> UnreadByLogins { get; set; } = [];
    public List<AssigneeDto> Assignees { get; set; } = [];
    public List<AssigneeDto> CurrentAssignees { get; set; } = [];
    public List<TaskRoutingStepDto> RoutingHistory { get; set; } = [];
    public List<CommentDto> Comments { get; set; } = [];
    public List<TaskFileDto> Files { get; set; } = [];
    public List<SubTaskDto> SubTasks { get; set; } = [];
}

public class TaskRoutingStepDto
{
    public Guid FromUserId { get; set; }
    public string? FromName { get; set; }
    public string? FromLogin { get; set; }
    public string? FromPosition { get; set; }
    public string? FromRank { get; set; }
    public string? FromRole { get; set; }
    public DateTime AssignedAt { get; set; }
    public List<TaskRoutingRecipientDto> Recipients { get; set; } = [];
}

public class TaskRoutingRecipientDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string? Position { get; set; }
    public string? Rank { get; set; }
    public int? RankHierarchyOrder { get; set; }
    public bool IsInformationOnly { get; set; }
}

public class AssigneeDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string? Position { get; set; }
    public string? Rank { get; set; }
    public int? RankHierarchyOrder { get; set; }
    public Guid? DelegatedById { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsObserver { get; set; }
    public bool IsInformational { get; set; }
    public bool IsInfoAcknowledged { get; set; }
    public DateTime? InfoAcknowledgedAt { get; set; }
}

public class CommentDto
{
    public Guid Id { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorLogin { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public long FileSize { get; set; }
    public string? ContentType { get; set; }
    public string? Base64Data { get; set; }
    public Guid? ReplyToCommentId { get; set; }
    public string? ReplyToAuthorName { get; set; }
    public string? ReplyToText { get; set; }
    public bool IsDeleted { get; set; }
    public List<string> ReadBy { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}

public class SubTaskDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public string ApprovalStatus { get; set; } = nameof(SubTaskApprovalStatus.NotSubmitted);
    public DateTime CreatedAt { get; set; }
    public Guid? AssigneeId { get; set; }
    public string? AssigneeName { get; set; }
    public string? AssigneeLogin { get; set; }
    public List<SubTaskAssigneeDto> Assignees { get; set; } = [];
    public Guid? ReviewerId { get; set; }
    public Guid? SubmittedById { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public Guid? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? CompletedById { get; set; }
    public string? CompletedByName { get; set; }
    public string? CompletedByLogin { get; set; }
}

public class SubTaskAssigneeDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
}

public class TaskFileDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public string Base64Data { get; set; } = string.Empty;
}
