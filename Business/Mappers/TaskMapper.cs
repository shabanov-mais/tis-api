namespace TaskApi.Business.Mappers;

public static class TaskMapper
{
    public static TaskItem ToTaskItem(CreateTaskDto dto, Guid creatorId) => new()
    {
        Title = dto.Title,
        Description = dto.Description,
        Priority = dto.Priority,
        Deadline = dto.Deadline,
        Note = dto.Note,
        CreatorId = creatorId
    };

    public static void ApplyUpdate(TaskItem task, UpdateTaskDto dto)
    {
        task.Title = dto.Title;
        task.Note = dto.Note;
        task.Deadline = dto.Deadline;
        if (dto.Priority.HasValue) task.Priority = dto.Priority.Value;
    }

    public static TaskAssignment ToTaskAssignment(
        Guid assigneeId,
        Guid delegatedById,
        DateTime assignedAt,
        Guid? taskId = null) => new()
    {
        TaskId = taskId ?? Guid.Empty,
        AssigneeId = assigneeId,
        DelegatedById = delegatedById,
        AssignedAt = assignedAt
    };

    public static TaskAssignment ToTaskAssignment(
        AssigneeUpdateDto item,
        Guid taskId,
        Guid requesterId,
        DateTime assignedAt)
    {
        var isInformational = item.IsInformational;
        return new TaskAssignment
        {
            AssigneeId = item.Id,
            TaskId = taskId,
            DelegatedById = requesterId,
            IsObserver = !isInformational && item.IsObserver,
            IsInformational = isInformational,
            AssignedAt = assignedAt
        };
    }

    public static TaskFile ToTaskFile(CreateTaskFileDto dto, Guid? taskId = null) => new()
    {
        FileName = dto.FileName,
        FileSize = dto.FileSize,
        ContentType = dto.ContentType,
        Base64Data = dto.Base64Data,
        TaskId = taskId ?? Guid.Empty
    };

    public static TaskFileDto ToTaskFileDto(TaskFile file) => new()
    {
        Id = file.Id,
        FileName = file.FileName,
        FileSize = file.FileSize,
        ContentType = file.ContentType,
        Base64Data = file.Base64Data
    };

    public static TaskComment ToComment(
        AddCommentDto dto,
        Guid taskId,
        Guid authorId,
        TaskComment? repliedComment) => new()
    {
        TaskId = taskId,
        AuthorId = authorId,
        Text = dto.Text,
        ReplyToCommentId = repliedComment?.Id,
        ReplyToAuthorName = repliedComment?.Author.FullName,
        ReplyToText = repliedComment?.Text,
        FileName = dto.FileName,
        FileSize = dto.FileSize,
        ContentType = dto.ContentType,
        Base64Data = dto.Base64Data
    };

    public static CommentDto ToCommentDto(TaskComment comment) =>
        ToCommentDto(comment, comment.Author, comment.ReadReceipts
            .Where(r => r.UserId != comment.AuthorId)
            .Select(r => r.User.FullName)
            .Distinct()
            .ToList());

    public static CommentDto ToCommentDto(TaskComment comment, AppUser author) =>
        ToCommentDto(comment, author, []);

    private static CommentDto ToCommentDto(
        TaskComment comment,
        AppUser author,
        List<string> readBy) => new()
    {
        Id = comment.Id,
        AuthorName = author.FullName,
        AuthorLogin = author.UserName ?? string.Empty,
        Text = comment.Text,
        FileName = comment.FileName,
        FileSize = comment.FileSize,
        ContentType = comment.ContentType,
        Base64Data = comment.Base64Data,
        ReplyToCommentId = comment.ReplyToCommentId,
        ReplyToAuthorName = comment.ReplyToAuthorName,
        ReplyToText = comment.ReplyToText,
        IsDeleted = comment.IsDeleted,
        ReadBy = readBy,
        CreatedAt = comment.CreatedAt
    };

    public static TaskCommentRead ToTaskCommentRead(
        Guid commentId,
        Guid userId,
        DateTime readAt) => new()
    {
        CommentId = commentId,
        UserId = userId,
        ReadAt = readAt
    };

    public static SubTask ToSubTask(Guid taskId, string title) => new()
    {
        TaskId = taskId,
        Title = title
    };

    public static SubTaskAssignment ToSubTaskAssignment(Guid subTaskId, Guid assigneeId) => new()
    {
        SubTaskId = subTaskId,
        AssigneeId = assigneeId
    };

    public static SubTaskAssigneeDto ToSubTaskAssigneeDto(SubTaskAssignment assignment) => new()
    {
        UserId = assignment.AssigneeId,
        FullName = assignment.Assignee.FullName,
        Login = assignment.Assignee.UserName ?? string.Empty
    };

    public static SubTaskAssigneeDto ToSubTaskAssigneeDto(Guid userId, AppUser user) => new()
    {
        UserId = userId,
        FullName = user.FullName,
        Login = user.UserName ?? string.Empty
    };

    public static SubTaskDto ToSubTaskDto(SubTask subTask, Guid? reviewerId = null) =>
        ToSubTaskDto(subTask, subTask.AssigneeAssignments
            .Select(ToSubTaskAssigneeDto)
            .ToList(), reviewerId);

    public static SubTaskDto ToSubTaskDto(
        SubTask subTask,
        IReadOnlyList<SubTaskAssigneeDto> assignees,
        Guid? reviewerId = null) => new()
    {
        Id = subTask.Id,
        Title = subTask.Title,
        IsCompleted = subTask.IsCompleted,
        ApprovalStatus = subTask.ApprovalStatus.ToString(),
        CreatedAt = subTask.CreatedAt,
        AssigneeId = subTask.AssigneeId,
        AssigneeName = subTask.Assignee?.FullName,
        AssigneeLogin = subTask.Assignee?.UserName,
        ReviewerId = reviewerId,
        Assignees = assignees.ToList(),
        SubmittedById = subTask.SubmittedById,
        SubmittedAt = subTask.SubmittedAt,
        ReviewedById = subTask.ReviewedById,
        ReviewedAt = subTask.ReviewedAt,
        CompletedById = subTask.CompletedById,
        CompletedByName = subTask.CompletedBy?.FullName,
        CompletedByLogin = subTask.CompletedBy?.UserName
    };

    public static AssigneeDto ToAssigneeDto(
        TaskAssignment assignment,
        Func<AppUser?, string?> getCanonicalRank) => new()
    {
        UserId = assignment.AssigneeId,
        FullName = assignment.Assignee.FullName,
        Login = assignment.Assignee.UserName ?? string.Empty,
        Position = assignment.Assignee.Position,
        Rank = getCanonicalRank(assignment.Assignee),
        DelegatedById = assignment.DelegatedById,
        Status = assignment.Status.ToString(),
        IsObserver = assignment.IsObserver,
        IsInformational = assignment.IsInformational,
        IsInfoAcknowledged = assignment.IsInfoAcknowledged,
        InfoAcknowledgedAt = assignment.InfoAcknowledgedAt
    };

    public static TaskRoutingRecipientDto ToRoutingRecipientDto(
        TaskAssignment assignment,
        Func<AppUser?, string?> getCanonicalRank) => new()
    {
        UserId = assignment.AssigneeId,
        FullName = assignment.Assignee.FullName,
        Login = assignment.Assignee.UserName ?? string.Empty,
        Position = assignment.Assignee.Position,
        Rank = getCanonicalRank(assignment.Assignee),
        IsInformationOnly = assignment.IsInformational
    };

    public static TaskResponseDto ToDto(
        TaskItem task,
        IReadOnlyCollection<TaskAssignment> currentAssignments,
        Func<AppUser?, string?> getCanonicalRank,
        Func<Guid, AppUser?> getRoutingActor)
    {
        string? GetRoutingActorName(Guid userId) => getRoutingActor(userId)?.FullName;
        string? GetRoutingActorLogin(Guid userId) => getRoutingActor(userId)?.UserName;

        return new TaskResponseDto
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Priority = task.Priority.ToString(),
            Deadline = task.Deadline,
            Note = task.Note,
            CreatedAt = task.CreatedAt,
            IsSelfAssigned = task.IsSelfAssigned,
            IsCompleted = task.IsCompleted,
            CompletedAt = task.CompletedAt,
            CompletionApprovalStatus = task.CompletionApprovalStatus.ToString(),
            CompletionSubmittedById = task.CompletionSubmittedById,
            CompletionSubmittedAt = task.CompletionSubmittedAt,
            CompletionReviewerId = task.CreatorId,
            CompletionReviewedById = task.CompletionReviewedById,
            CompletionReviewedAt = task.CompletionReviewedAt,
            CreatorName = task.Creator.FullName,
            CreatorLogin = task.Creator.UserName ?? string.Empty,
            UnreadByLogins = task.Assignments
                .Where(a => !a.IsSeen)
                .Select(a => a.Assignee.UserName ?? string.Empty)
                .Concat(task.CreatorHasNewMessage
                    ? new[] { task.Creator.UserName ?? string.Empty }
                    : Array.Empty<string>())
                .ToList(),
            Assignees = task.Assignments
                .OrderByDescending(a => a.IsObserver)
                .ThenBy(a => a.IsInformational)
                .Select(a => ToAssigneeDto(a, getCanonicalRank))
                .ToList(),
            CurrentAssignees = currentAssignments
                .Select(a => ToAssigneeDto(a, getCanonicalRank))
                .ToList(),
            // Addımlar göndərənə görə qruplaşdırılır (batch vaxtına görə yox):
            // çıxarılıb yenidən əlavə olunan icraçı köhnə addımda qalır,
            // sıralama əlavə ardıcıllığına deyil, rütbəyə görə olur.
            RoutingHistory = task.Assignments
                .GroupBy(a => a.DelegatedById ?? task.CreatorId)
                .OrderBy(group => group.Min(a => a.AssignedAt))
                .ThenBy(group => group.Key)
                .Select(group => new TaskRoutingStepDto
                {
                    FromUserId = group.Key,
                    FromName = GetRoutingActorName(group.Key),
                    FromLogin = GetRoutingActorLogin(group.Key),
                    FromPosition = getRoutingActor(group.Key)?.Position,
                    FromRank = getCanonicalRank(getRoutingActor(group.Key)),
                    FromRole = getRoutingActor(group.Key)?.Role,
                    AssignedAt = group.Min(a => a.AssignedAt),
                    Recipients = group
                        .OrderBy(a => a.Assignee.FullName)
                        .ThenBy(a => a.AssigneeId)
                        .Select(a => ToRoutingRecipientDto(a, getCanonicalRank))
                        .ToList()
                })
                .ToList(),
            Comments = task.Comments
                .OrderBy(c => c.CreatedAt)
                .Select(ToCommentDto)
                .ToList(),
            SubTasks = task.SubTasks
                .OrderBy(s => s.CreatedAt)
                .Select(s => ToSubTaskDto(s, task.CreatorId))
                .ToList(),
            Files = task.Files
                .Select(ToTaskFileDto)
                .ToList()
        };
    }
}
