namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface ITaskRepository
{
    Task<List<Guid>> GetCreatedTaskIdsAsync(Guid creatorId);
    Task<List<Guid>> GetAssignedTaskIdsAsync(Guid assigneeId);
    Task<List<Guid>> GetAllTaskIdsAsync();
    Task<List<Guid>> GetScopedTaskIdsAsync(IReadOnlyCollection<Guid> userIds);
    Task<TaskItem?> GetByIdAsync(Guid taskId);
    Task<TaskItem?> GetByIdWithAssignmentsAsync(Guid taskId);
    Task<TaskItem?> GetByIdWithDeleteDetailsAsync(Guid taskId);
    Task<TaskItem> GetByIdWithFullDetailsAsync(Guid taskId);
    Task<bool> IsObserverAsync(Guid taskId, Guid userId);
    Task<List<TaskAssignment>> GetAssignmentsByTaskIdAsync(Guid taskId);
    Task<TaskAssignment?> GetAssignmentAsync(Guid taskId, Guid assigneeId);
    Task<List<TaskFile>> GetFilesByTaskIdAsync(Guid taskId);
    Task<TaskComment?> GetCommentWithAuthorAsync(Guid taskId, Guid commentId);
    Task<TaskComment?> GetCommentAsync(Guid taskId, Guid commentId);
    Task<List<Guid>> GetActiveCommentIdsAsync(Guid taskId);
    Task<List<Guid>> GetReadCommentIdsAsync(Guid userId, IReadOnlyCollection<Guid> commentIds);
    Task<SubTask?> GetSubTaskAsync(Guid taskId, Guid subTaskId);
    Task<SubTask?> GetSubTaskForAssignAsync(Guid taskId, Guid subTaskId);
    Task<SubTask?> GetSubTaskForReviewAsync(Guid taskId, Guid subTaskId);
    Task<SubTask?> GetSubTaskWithDetailsAsync(Guid taskId, Guid subTaskId);
    Task AddAsync(TaskItem task);
    void AddAssignment(TaskAssignment assignment);
    void AddAssignments(IEnumerable<TaskAssignment> assignments);
    void RemoveAssignments(IEnumerable<TaskAssignment> assignments);
    void AddFiles(IEnumerable<TaskFile> files);
    void RemoveFiles(IEnumerable<TaskFile> files);
    void AddComment(TaskComment comment);
    void AddCommentReads(IEnumerable<TaskCommentRead> reads);
    void AddSubTask(SubTask subTask);
    void RemoveSubTask(SubTask subTask);
    void RemoveSubTasks(IEnumerable<SubTask> subTasks);
    void RemoveSubTaskAssignments(IEnumerable<SubTaskAssignment> assignments);
    void RemoveTask(TaskItem task);
    Task LoadSubTaskAssigneeAsync(SubTask subTask);
    Task LoadSubTaskCompletedByAsync(SubTask subTask);
    Task SaveChangesAsync();
}
