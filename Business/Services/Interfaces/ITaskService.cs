namespace TaskApi.Business.Services.Interfaces;

public interface ITaskService
{
    Task<TaskResponseDto> CreateTaskAsync(CreateTaskDto dto, Guid creatorId);
    Task<List<TaskResponseDto>> GetMyTasksAsync(Guid userId);
    Task<List<TaskResponseDto>> GetAssignedToMeAsync(Guid userId);
    Task<List<TaskResponseDto>> GetAllTasksAsync();
    Task<List<TaskResponseDto>> GetAllTasksForAdminAsync(Guid userId);
    Task<List<TaskResponseDto>> GetTasksInScopeAsync(Guid userId);
    Task<TaskResponseDto> GetByIdAsync(Guid taskId, Guid requesterId);
    Task<TaskResponseDto> UpdateTaskAsync(Guid taskId, UpdateTaskDto dto, Guid requesterId);
    Task<TaskResponseDto> DelegateTaskAsync(Guid taskId, List<Guid> assigneeIds, List<Guid> observerIds, Guid requesterId);
    Task<TaskResponseDto> WithdrawDelegationAsync(Guid taskId, Guid? targetUserId, Guid requesterId);
    Task<TaskResponseDto> ToggleObserverAsync(Guid taskId, Guid targetUserId, Guid requesterId);
    Task UpdateStatusAsync(Guid taskId, Guid userId, TaskItemStatus status);
    Task AcknowledgeInfoAsync(Guid taskId, Guid userId);
    Task CompleteTaskAsync(Guid taskId, Guid requesterId, bool value = true);
    Task<TaskResponseDto> SubmitTaskCompletionAsync(Guid taskId, Guid requesterId);
    Task<TaskResponseDto> WithdrawTaskCompletionAsync(Guid taskId, Guid requesterId);
    Task<TaskResponseDto> ReviewTaskCompletionAsync(Guid taskId, Guid requesterId, bool approve);
    Task<CommentDto> AddCommentAsync(Guid taskId, Guid authorId, AddCommentDto dto);
    Task DeleteCommentAsync(Guid taskId, Guid commentId, Guid requesterId);
    Task DeleteAsync(Guid taskId, Guid requesterId);
    Task<List<TaskResponseDto>> GetTasksScopedAsync(Guid? departmentId, Guid? institutionId);
    Task MarkAsReadAsync(Guid taskId, Guid userId);
    Task<SubTaskDto> AddSubTaskAsync(Guid taskId, Guid requesterId, string title);
    Task<SubTaskDto> UpdateSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId, string title);
    Task<SubTaskDto> AssignSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId, List<Guid> assigneeIds);
    Task<SubTaskDto> SubmitSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId);
    Task<SubTaskDto> WithdrawSubTaskSubmissionAsync(Guid taskId, Guid subTaskId, Guid requesterId);
    Task<SubTaskDto> ReviewSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId, bool approve);
    Task DeleteSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId);
}
