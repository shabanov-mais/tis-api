namespace TaskApi.Domain.Enums;

public enum NotificationType
{
    TaskAssigned,
    TaskStatus,
    TaskComment,
    SubtaskAssigned,
    SubtaskApprovalRequested,
    SubtaskApproved,
    SubtaskReturned,
    SubtaskSubmissionWithdrawn,
    Announcement,
    ChatMessage,
    TaskCompletionApprovalRequested,
    TaskCompletionApproved,
    TaskCompletionReturned,
    TaskCompletionWithdrawn
}

public static class NotificationTypeValues
{
    public static string ToStorageValue(this NotificationType type) => type switch
    {
        NotificationType.TaskAssigned => "task_assigned",
        NotificationType.TaskStatus => "task_status",
        NotificationType.TaskComment => "task_comment",
        NotificationType.SubtaskAssigned => "subtask_assigned",
        NotificationType.SubtaskApprovalRequested => "subtask_approval_requested",
        NotificationType.SubtaskApproved => "subtask_approved",
        NotificationType.SubtaskReturned => "subtask_returned",
        NotificationType.SubtaskSubmissionWithdrawn => "subtask_submission_withdrawn",
        NotificationType.Announcement => "announcement",
        NotificationType.ChatMessage => "chat_message",
        NotificationType.TaskCompletionApprovalRequested => "task_completion_approval_requested",
        NotificationType.TaskCompletionApproved => "task_completion_approved",
        NotificationType.TaskCompletionReturned => "task_completion_returned",
        NotificationType.TaskCompletionWithdrawn => "task_completion_withdrawn",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}
