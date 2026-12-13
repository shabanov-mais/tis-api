using Microsoft.EntityFrameworkCore;
using TaskApi.DataAccess;
using TaskApi.DataAccess.Repositories.Interfaces;

namespace TaskApi.DataAccess.Repositories.Implementations;

public class TaskRepository : ITaskRepository
{
    private readonly AppDbContext _context;

    public TaskRepository(AppDbContext context) => _context = context;

    public Task<List<Guid>> GetCreatedTaskIdsAsync(Guid creatorId) =>
        _context.Tasks
            .Where(t => t.CreatorId == creatorId)
            .Select(t => t.Id)
            .ToListAsync();

    public Task<List<Guid>> GetAssignedTaskIdsAsync(Guid assigneeId) =>
        _context.TaskAssignments
            .Where(a => a.AssigneeId == assigneeId)
            .Select(a => a.TaskId)
            .Distinct()
            .ToListAsync();

    public Task<List<Guid>> GetAllTaskIdsAsync() =>
        _context.Tasks
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => t.Id)
            .ToListAsync();

    public Task<List<Guid>> GetScopedTaskIdsAsync(IReadOnlyCollection<Guid> userIds) =>
        _context.Tasks
            .Where(t => userIds.Contains(t.CreatorId) || t.Assignments.Any(a => userIds.Contains(a.AssigneeId)))
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => t.Id)
            .Distinct()
            .ToListAsync();

    public Task<TaskItem?> GetByIdAsync(Guid taskId) =>
        _context.Tasks.FirstOrDefaultAsync(t => t.Id == taskId);

    public Task<TaskItem?> GetByIdWithAssignmentsAsync(Guid taskId) =>
        _context.Tasks
            .Include(t => t.Assignments)
            .FirstOrDefaultAsync(t => t.Id == taskId);

    public Task<TaskItem?> GetByIdWithDeleteDetailsAsync(Guid taskId) =>
        _context.Tasks
            .Include(t => t.Assignments)
            .Include(t => t.SubTasks)
            .FirstOrDefaultAsync(t => t.Id == taskId);

    public Task<TaskItem> GetByIdWithFullDetailsAsync(Guid taskId) =>
        _context.Tasks
            .Include(t => t.Creator)
            .Include(t => t.Assignments)
                .ThenInclude(a => a.Assignee)
            .Include(t => t.Comments)
                .ThenInclude(c => c.Author)
            .Include(t => t.Comments)
                .ThenInclude(c => c.ReadReceipts)
                    .ThenInclude(r => r.User)
            .Include(t => t.Files)
            .Include(t => t.SubTasks)
                .ThenInclude(s => s.Assignee)
            .Include(t => t.SubTasks)
                .ThenInclude(s => s.AssigneeAssignments)
                    .ThenInclude(a => a.Assignee)
            .Include(t => t.SubTasks)
                .ThenInclude(s => s.CompletedBy)
            .FirstAsync(t => t.Id == taskId);

    public Task<bool> IsObserverAsync(Guid taskId, Guid userId) =>
        _context.TaskAssignments.AnyAsync(a => a.TaskId == taskId && a.AssigneeId == userId && a.IsObserver);

    public Task<List<TaskAssignment>> GetAssignmentsByTaskIdAsync(Guid taskId) =>
        _context.TaskAssignments
            .Where(a => a.TaskId == taskId)
            .ToListAsync();

    public Task<TaskAssignment?> GetAssignmentAsync(Guid taskId, Guid assigneeId) =>
        _context.TaskAssignments.FirstOrDefaultAsync(a => a.TaskId == taskId && a.AssigneeId == assigneeId);

    public Task<List<TaskFile>> GetFilesByTaskIdAsync(Guid taskId) =>
        _context.TaskFiles
            .Where(f => f.TaskId == taskId)
            .ToListAsync();

    public Task<TaskComment?> GetCommentWithAuthorAsync(Guid taskId, Guid commentId) =>
        _context.TaskComments
            .Include(c => c.Author)
            .FirstOrDefaultAsync(c => c.Id == commentId && c.TaskId == taskId);

    public Task<TaskComment?> GetCommentAsync(Guid taskId, Guid commentId) =>
        _context.TaskComments.FirstOrDefaultAsync(c => c.Id == commentId && c.TaskId == taskId);

    public Task<List<Guid>> GetActiveCommentIdsAsync(Guid taskId) =>
        _context.TaskComments
            .Where(c => c.TaskId == taskId && !c.IsDeleted)
            .Select(c => c.Id)
            .ToListAsync();

    public Task<List<Guid>> GetReadCommentIdsAsync(Guid userId, IReadOnlyCollection<Guid> commentIds)
    {
        if (commentIds.Count == 0)
            return Task.FromResult(new List<Guid>());

        return _context.TaskCommentReads
            .Where(r => r.UserId == userId && commentIds.Contains(r.CommentId))
            .Select(r => r.CommentId)
            .ToListAsync();
    }

    public Task<SubTask?> GetSubTaskAsync(Guid taskId, Guid subTaskId) =>
        _context.SubTasks.FirstOrDefaultAsync(s => s.Id == subTaskId && s.TaskId == taskId);

    public Task<SubTask?> GetSubTaskForAssignAsync(Guid taskId, Guid subTaskId) =>
        _context.SubTasks
            .Include(s => s.Assignee)
            .Include(s => s.AssigneeAssignments)
            .FirstOrDefaultAsync(s => s.Id == subTaskId && s.TaskId == taskId);

    public Task<SubTask?> GetSubTaskForReviewAsync(Guid taskId, Guid subTaskId) =>
        _context.SubTasks
            .Include(s => s.Assignee)
            .Include(s => s.AssigneeAssignments)
                .ThenInclude(a => a.Assignee)
            .FirstOrDefaultAsync(s => s.Id == subTaskId && s.TaskId == taskId);

    public Task<SubTask?> GetSubTaskWithDetailsAsync(Guid taskId, Guid subTaskId) =>
        _context.SubTasks
            .Include(s => s.Assignee)
            .Include(s => s.AssigneeAssignments)
                .ThenInclude(a => a.Assignee)
            .Include(s => s.CompletedBy)
            .FirstOrDefaultAsync(s => s.Id == subTaskId && s.TaskId == taskId);

    public async Task AddAsync(TaskItem task)
    {
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();
    }

    public void AddAssignment(TaskAssignment assignment) =>
        _context.TaskAssignments.Add(assignment);

    public void AddAssignments(IEnumerable<TaskAssignment> assignments) =>
        _context.TaskAssignments.AddRange(assignments);

    public void RemoveAssignments(IEnumerable<TaskAssignment> assignments) =>
        _context.TaskAssignments.RemoveRange(assignments);

    public void AddFiles(IEnumerable<TaskFile> files) =>
        _context.TaskFiles.AddRange(files);

    public void RemoveFiles(IEnumerable<TaskFile> files) =>
        _context.TaskFiles.RemoveRange(files);

    public void AddComment(TaskComment comment) =>
        _context.TaskComments.Add(comment);

    public void AddCommentReads(IEnumerable<TaskCommentRead> reads) =>
        _context.TaskCommentReads.AddRange(reads);

    public void AddSubTask(SubTask subTask) =>
        _context.SubTasks.Add(subTask);

    public void RemoveSubTask(SubTask subTask) =>
        _context.SubTasks.Remove(subTask);

    public void RemoveSubTasks(IEnumerable<SubTask> subTasks) =>
        _context.SubTasks.RemoveRange(subTasks);

    public void RemoveSubTaskAssignments(IEnumerable<SubTaskAssignment> assignments) =>
        _context.Set<SubTaskAssignment>().RemoveRange(assignments);

    public void RemoveTask(TaskItem task) =>
        _context.Tasks.Remove(task);

    public Task LoadSubTaskAssigneeAsync(SubTask subTask) =>
        _context.Entry(subTask).Reference(s => s.Assignee).LoadAsync();

    public Task LoadSubTaskCompletedByAsync(SubTask subTask) =>
        _context.Entry(subTask).Reference(s => s.CompletedBy).LoadAsync();

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
