using TaskApi.Business.Mappers;
using TaskApi.DataAccess.Repositories.Interfaces;
using TaskApi.Business.Exceptions;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUserRankRepository _userRankRepository;
    private readonly INotificationService _notificationService;
    private readonly IRealtimeNotifier _realtimeNotifier;
    private readonly IChatService _chatService;
    private readonly IChatRepository _chatRepository;
    private readonly IUserTaskFavoriteRepository _taskFavoriteRepository;

    public TaskService(
        ITaskRepository taskRepository,
        IUserRepository userRepository,
        IUserRankRepository userRankRepository,
        INotificationService notificationService,
        IRealtimeNotifier realtimeNotifier,
        IChatService chatService,
        IChatRepository chatRepository,
        IUserTaskFavoriteRepository taskFavoriteRepository)
    {
        _taskRepository = taskRepository;
        _userRepository = userRepository;
        _userRankRepository = userRankRepository;
        _notificationService = notificationService;
        _realtimeNotifier = realtimeNotifier;
        _chatService = chatService;
        _chatRepository = chatRepository;
        _taskFavoriteRepository = taskFavoriteRepository;
    }

    /// <summary>
    /// Task dəyişikliyini taskın iştirakçılarına (yaradıcı + icraçılar) push edir.
    /// Recipient-lər DB-dən təzə oxunur; silinmiş/yeni icraçılar kimi
    /// naviqasiya kolleksiyasında görünməyən istifadəçilər <paramref name="extraRecipientIds"/>
    /// ilə verilir.
    /// </summary>
    private async Task SendAssignmentSideEffectsAsync(
        TaskItem task,
        Guid requesterId,
        IEnumerable<Guid> assigneeIds)
    {
        var requester = await _userRepository.GetByIdAsync(requesterId);
        if (requester is null) return;

        // Müəssisə rəhbərindən (Admin, məs. Namiq Kərimov) gələn tasklar
        // icraçılar üçün avtomatik favorit olur (yaradanın özünə yox).
        // Tapşırıq Admin-dən başlayıbsa və ya zəncirdə Admin göndərişi
        // varsa, sonrakı bütün yönləndirmələrdə də yeni icraçılar üçün
        // favorit olur — yalnız birbaşa təyinatla məhdudlaşmır.
        var creator = task.CreatorId == requesterId
            ? requester
            : await _userRepository.GetByIdAsync(task.CreatorId);
        var delegatorIds = task.Assignments
            .Select(a => a.DelegatedById)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        var delegators = delegatorIds.Count > 0
            ? await _userRepository.GetByIdsAsync(delegatorIds)
            : new Dictionary<Guid, AppUser>();
        var isFromInstitutionHead =
            UserRoleValues.Is(requester.Role, UserRole.Admin) ||
            (creator is not null && UserRoleValues.Is(creator.Role, UserRole.Admin)) ||
            delegators.Values.Any(u => UserRoleValues.Is(u.Role, UserRole.Admin));

        if (isFromInstitutionHead)
        {
            foreach (var favoriteOwnerId in assigneeIds.Distinct().Where(id => id != requesterId && id != task.CreatorId))
            {
                if (!await _taskFavoriteRepository.ExistsAsync(favoriteOwnerId, task.Id))
                {
                    await _taskFavoriteRepository.AddAsync(new UserTaskFavorite
                    {
                        OwnerUserId = favoriteOwnerId,
                        TaskId = task.Id
                    });
                }
            }
        }

        var targets = await _userRepository.GetByIdsAsync(assigneeIds.Distinct());
        foreach (var (targetId, target) in targets)
        {
            if (targetId == requesterId) continue;

            // "[task:<guid>]" marker-i mətnə yazılmır (istifadəçiyə görünürdü);
            // təkrar göndərməmək üçün yoxlama eyni sistem mətninə görədir —
            // köhnə marker-li mesajlar da StartsWith ilə tutulur.
            var text = $"📌 Sizə tapşırıq təyin edildi: {task.Title}";
            var conversation = await _chatRepository.GetConversationMessagesAsync(requester.UserName ?? string.Empty, target.UserName ?? string.Empty);
            if (conversation.Any(m => m.SenderLogin == requester.UserName &&
                                      m.ReceiverLogin == target.UserName &&
                                      m.Text != null &&
                                      m.Text.StartsWith(text, StringComparison.Ordinal)))
            {
                continue;
            }

            await _chatService.SendAsync(new SendChatMessageDto
            {
                ReceiverLogin = target.UserName ?? string.Empty,
                ReceiverName = target.FullName,
                Text = text
            }, requester.UserName ?? string.Empty);
        }
    }

    private async Task NotifyTaskChangedAsync(
        Guid taskId,
        Guid actorId,
        string action,
        IEnumerable<Guid>? extraRecipientIds = null)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId);
        var recipientIds = new HashSet<Guid>();
        if (task is not null)
        {
            recipientIds.Add(task.CreatorId);
            foreach (var assignment in task.Assignments)
                recipientIds.Add(assignment.AssigneeId);
        }

        if (extraRecipientIds is not null)
        {
            foreach (var recipientId in extraRecipientIds)
                recipientIds.Add(recipientId);
        }

        if (recipientIds.Count > 0)
            await _realtimeNotifier.NotifyTaskChangedAsync(recipientIds, taskId, action, actorId);
    }

    public async Task<TaskResponseDto> CreateTaskAsync(CreateTaskDto dto, Guid creatorId)
    {
        var assigneeIds = dto.AssigneeIds.Distinct().ToList();
        if (assigneeIds.Count > 0)
            await ValidateDelegationTargetsAsync(creatorId, assigneeIds);

        var task = TaskMapper.ToTaskItem(dto, creatorId);

        if (assigneeIds.Count > 0)
        {
            var assignedAt = DateTime.UtcNow;
            task.Assignments = assigneeIds
                .Select(id => TaskMapper.ToTaskAssignment(id, creatorId, assignedAt))
                .ToList();
        }

        if (dto.Files.Any())
        {
            task.Files = dto.Files
                .Select(f => TaskMapper.ToTaskFile(f))
                .ToList();
        }

        await _taskRepository.AddAsync(task);
        await _notificationService.AddAsync(
            assigneeIds,
            creatorId,
            NotificationType.TaskAssigned,
            "Yeni tapşırıq",
            $"Sizə yeni tapşırıq təyin edildi: {task.Title}",
            "task",
            task.Id);
        await NotifyTaskChangedAsync(task.Id, creatorId, "created", assigneeIds);
        await SendAssignmentSideEffectsAsync(task, creatorId, assigneeIds);

        return await LoadTaskResponseDtoAsync(task.Id);
    }

    public async Task<List<TaskResponseDto>> GetMyTasksAsync(Guid userId)
    {
        var taskIds = await _taskRepository.GetCreatedTaskIdsAsync(userId);
        return await LoadTaskResponseDtosAsync(taskIds);
    }

    public async Task<List<TaskResponseDto>> GetAssignedToMeAsync(Guid userId)
    {
        var taskIds = await _taskRepository.GetAssignedTaskIdsAsync(userId);
        return await LoadTaskResponseDtosAsync(taskIds);
    }

    public async Task<List<TaskResponseDto>> GetAllTasksAsync()
    {
        var taskIds = await _taskRepository.GetAllTaskIdsAsync();
        return await LoadTaskResponseDtosAsync(taskIds);
    }

    public async Task<List<TaskResponseDto>> GetAllTasksForAdminAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null ||
            !UserRoleValues.TryParse(user.Role, out var userRole) ||
            !UserRoleValues.CanManageUsers(userRole))
            throw new ServiceException(ServiceErrorKind.Forbidden);

        return await GetAllTasksAsync();
    }

    public async Task<List<TaskResponseDto>> GetTasksInScopeAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
            throw new ServiceException(ServiceErrorKind.Unauthorized);

        UserRoleValues.TryParse(user.Role, out var userRole);
        if (userRole == UserRole.SuperAdmin)
            return await GetAllTasksAsync();
        if (userRole == UserRole.DepartmentAdmin)
            return await GetTasksScopedAsync(user.DepartmentId, null);
        if (userRole == UserRole.Admin)
            return await GetTasksScopedAsync(null, user.InstitutionId);

        var myTasks = await GetMyTasksAsync(userId);
        var assignedTasks = await GetAssignedToMeAsync(userId);
        var allTasks = myTasks
            .Concat(assignedTasks)
            .GroupBy(task => task.Id)
            .Select(group => group.First())
            .ToList();
        return allTasks;
    }

    public async Task<TaskResponseDto> GetByIdAsync(Guid taskId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        bool isCreator = task.CreatorId == requesterId;
        bool isAssignee = task.Assignments.Any(a => a.AssigneeId == requesterId);

        if (!isCreator && !isAssignee)
            throw new UnauthorizedAccessException("Bu tapşırığa giriş icazəniz yoxdur.");

        return await LoadTaskResponseDtoAsync(taskId);
    }

    public async Task<TaskResponseDto> UpdateTaskAsync(Guid taskId, UpdateTaskDto dto, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        bool isCreator = task.CreatorId == requesterId;
        bool isObserver = await _taskRepository.IsObserverAsync(taskId, requesterId);

        if (!isCreator && !isObserver)
            throw new UnauthorizedAccessException("Yalnız yaradıcı və ya nəzarətçi redaktə edə bilər.");

        // Qeydi yalnız tapşırığın yaradıcısı redaktə edə bilər;
        // digər istifadəçilər (nəzarətçi və icraçılar daxil) yalnız görə bilər.
        if (!isCreator && !string.Equals(dto.Note ?? string.Empty, task.Note ?? string.Empty, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Qeydi yalnız tapşırığın yaradıcısı redaktə edə bilər.");

        TaskMapper.ApplyUpdate(task, dto);

        var existingAssignments = await _taskRepository.GetAssignmentsByTaskIdAsync(taskId);

        var existingMap = existingAssignments.ToDictionary(a => a.AssigneeId);
        var newIds = dto.Assignees.Select(a => a.Id).ToHashSet();
        var newAssigneeIds = dto.Assignees
            .Where(a => !existingMap.ContainsKey(a.Id))
            .Select(a => a.Id)
            .Distinct()
            .ToList();

        if (newAssigneeIds.Count > 0)
            await ValidateDelegationTargetsAsync(requesterId, newAssigneeIds);

        if (newAssigneeIds.Count > 0 && task.CompletionApprovalStatus == TaskCompletionApprovalStatus.Approved)
        {
            ResetTaskCompletionApproval(task);
            ReopenCompletedAssignments(existingAssignments);
        }

        var assignedAt = DateTime.UtcNow;

        // Remove assignees no longer in the list
        _taskRepository.RemoveAssignments(
            existingAssignments.Where(a => !newIds.Contains(a.AssigneeId)));

        foreach (var item in dto.Assignees)
        {
            // Məlumat xarakterli təyinat nəzarətçiliklə birləşə bilməz
            bool isInformational = item.IsInformational;
            bool assigneeIsObserver = !isInformational && item.IsObserver;

            if (existingMap.TryGetValue(item.Id, out var existing))
            {
                // Update observer/informational flags, preserve status
                existing.IsObserver = assigneeIsObserver;
                existing.IsInformational = isInformational;

                // Məlumat xarakterlidirsə icra statusu saxlanmır
                if (isInformational) existing.Status = TaskItemStatus.Pending;

                // Rol məlumatdan çıxarılıbsa qəbul qeydi də silinir
                if (!isInformational)
                {
                    existing.IsInfoAcknowledged = false;
                    existing.InfoAcknowledgedAt = null;
                }
            }
            else
            {
                // New assignee
                _taskRepository.AddAssignment(
                    TaskMapper.ToTaskAssignment(item, taskId, requesterId, assignedAt));
            }
        }

        var existingFiles = await _taskRepository.GetFilesByTaskIdAsync(taskId);
        _taskRepository.RemoveFiles(existingFiles);
        if (dto.Files.Any())
        {
            _taskRepository.AddFiles(dto.Files.Select(f => TaskMapper.ToTaskFile(f, taskId)));
        }

        await _taskRepository.SaveChangesAsync();
        await _notificationService.AddAsync(
            newAssigneeIds,
            requesterId,
            NotificationType.TaskAssigned,
            "Yeni tapşırıq",
            $"Sizə tapşırıq təyin edildi: {task.Title}",
            "task",
            task.Id);
        await NotifyTaskChangedAsync(taskId, requesterId, newAssigneeIds.Count > 0 ? "assigned" : "updated", existingAssignments.Select(a => a.AssigneeId));
        await SendAssignmentSideEffectsAsync(task, requesterId, newAssigneeIds);

        return await LoadTaskResponseDtoAsync(taskId);
    }

    public async Task<TaskResponseDto> DelegateTaskAsync(Guid taskId, List<Guid> assigneeIds, List<Guid> observerIds, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        bool canDelegate = task.CreatorId == requesterId ||
            task.Assignments.Any(a => a.AssigneeId == requesterId && !a.IsInformational);
        if (!canDelegate)
            throw new UnauthorizedAccessException("Yalnız tapşırıq yaradıcısı və ya icraçısı tapşırığı yönləndirə bilər.");

        var existingAssigneeIds = task.Assignments.Select(a => a.AssigneeId).ToHashSet();
        var newAssigneeIds = assigneeIds
            .Distinct()
            .Where(id => !existingAssigneeIds.Contains(id))
            .ToList();
        if (newAssigneeIds.Count == 0)
            throw new ArgumentException("Yeni icraçı seçilməyib.");

        var newObserverIds = (observerIds ?? [])
            .Distinct()
            .Where(id => !existingAssigneeIds.Contains(id) && !newAssigneeIds.Contains(id))
            .ToList();

        await ValidateDelegationTargetsAsync(
            requesterId,
            newAssigneeIds.Concat(newObserverIds).Distinct().ToList());

        if (task.CompletionApprovalStatus == TaskCompletionApprovalStatus.Approved)
        {
            ResetTaskCompletionApproval(task);
            // Yönləndirənin öz statusu dəyişmir — yalnız digərləri yenidən açılır
            ReopenCompletedAssignments(task.Assignments.Where(a => a.AssigneeId != requesterId));
        }

        var assignedAt = DateTime.UtcNow;
        // Yönləndirilən icraçı hələ icraya götürməyib: status Pending
        // ("gözləyir") qalır, "İcraya götür"ü özü klikləyir.
        var newAssignments = newAssigneeIds.Select(id =>
            TaskMapper.ToTaskAssignment(id, requesterId, assignedAt, taskId)).ToList();
        _taskRepository.AddAssignments(newAssignments);

        // Nəzarətçilər icra etmir — yalnız izləyir
        var newObserverAssignments = newObserverIds.Select(id =>
        {
            var assignment = TaskMapper.ToTaskAssignment(id, requesterId, assignedAt, taskId);
            assignment.IsObserver = true;
            return assignment;
        }).ToList();
        _taskRepository.AddAssignments(newObserverAssignments);

        var recipients = await _userRepository.GetByIdsAsync(
            newAssigneeIds.Concat(newObserverIds).ToList());
        var recipientNames = newAssigneeIds
            .Where(recipients.ContainsKey)
            .Select(id => ToDative(recipients[id].FullName))
            .ToList();
        var forwardedTo = recipientNames.Count > 0
            ? string.Join(", ", recipientNames)
            : "yeni icraçılara";
        var observerNames = newObserverIds
            .Where(recipients.ContainsKey)
            .Select(id => recipients[id].FullName)
            .ToList();
        var supervising = observerNames.Count > 0
            ? $"; nəzarətçi: {string.Join(", ", observerNames)}"
            : string.Empty;
        _taskRepository.AddComment(new TaskComment
        {
            TaskId = taskId,
            AuthorId = requesterId,
            Text = $"🔁 Tapşırıq {forwardedTo} yönləndirildi{supervising}"
        });

        foreach (var a in task.Assignments.Where(a => a.AssigneeId != requesterId))
            a.IsSeen = false;

        if (task.CreatorId != requesterId)
            task.CreatorHasNewMessage = true;

        await _taskRepository.SaveChangesAsync();
        await _notificationService.AddAsync(
            newAssigneeIds,
            requesterId,
            NotificationType.TaskAssigned,
            "Yeni tapşırıq",
            $"Sizə tapşırıq yönləndirildi: {task.Title}",
            "task",
            taskId);
        if (newObserverIds.Count > 0)
        {
            await _notificationService.AddAsync(
                newObserverIds,
                requesterId,
                NotificationType.TaskAssigned,
                "Nəzarətçi təyini",
                $"Tapşırığa nəzarətçi təyin olundunuz: {task.Title}",
                "task",
                taskId);
        }
        await NotifyTaskChangedAsync(taskId, requesterId, "delegated", newAssigneeIds.Concat(newObserverIds));
        await SendAssignmentSideEffectsAsync(task, requesterId, newAssigneeIds.Concat(newObserverIds));

        return await LoadTaskResponseDtoAsync(taskId);
    }

    public async Task<TaskResponseDto> WithdrawDelegationAsync(Guid taskId, Guid? targetUserId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        // Geri yalnız sorğuçunun özünün ən son yönləndirməsi götürülə bilər
        var myDelegations = task.Assignments
            .Where(a => a.DelegatedById == requesterId)
            .ToList();
        if (myDelegations.Count == 0)
            throw new UnauthorizedAccessException("Yalnız öz yönləndirmənizi geri götürə bilərsiniz.");

        List<TaskAssignment> targets;
        if (targetUserId.HasValue)
        {
            // Tək şəxs geri götürülür — sonrakı addımlar (onun öz yönləndirmələri) buna mane olmur
            targets = myDelegations
                .Where(a => a.AssigneeId == targetUserId.Value)
                .ToList();
            if (targets.Count == 0)
                throw new InvalidOperationException("Bu şəxsə yönləndirmə tapılmadı.");

            var latestForUser = targets.Max(a => a.AssignedAt);
            targets = targets.Where(a => a.AssignedAt == latestForUser).ToList();
        }
        else
        {
            var delegatedAt = myDelegations.Max(a => a.AssignedAt);
            if (task.Assignments.Any(a => a.AssignedAt > delegatedAt))
                throw new InvalidOperationException("Yalnız ən son yönləndirməni geri götürə bilərsiniz; tapşırıq artıq başqasına yönləndirilib.");

            targets = myDelegations
                .Where(a => a.AssignedAt == delegatedAt)
                .ToList();
        }

        var targetIds = targets.Select(a => a.AssigneeId).Distinct().ToList();
        var recipients = await _userRepository.GetByIdsAsync(targetIds);
        var targetNames = targetIds
            .Where(recipients.ContainsKey)
            .Select(id => recipients[id].FullName)
            .ToList();

        _taskRepository.RemoveAssignments(targets);
        _taskRepository.AddComment(new TaskComment
        {
            TaskId = taskId,
            AuthorId = requesterId,
            Text = $"↩️ Yönləndirmə geri götürüldü ({string.Join(", ", targetNames)})"
        });

        foreach (var a in task.Assignments.Where(a => a.AssigneeId != requesterId && !targets.Contains(a)))
            a.IsSeen = false;

        if (task.CreatorId != requesterId)
            task.CreatorHasNewMessage = true;

        await _taskRepository.SaveChangesAsync();
        await _notificationService.AddAsync(
            targetIds,
            requesterId,
            NotificationType.TaskAssigned,
            "Yönləndirmə geri götürüldü",
            $"Tapşırığın yönləndirilməsi geri götürüldü: {task.Title}",
            "task",
            taskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "delegationWithdrawn", targetIds);

        return await LoadTaskResponseDtoAsync(taskId);
    }

    public async Task<TaskResponseDto> ToggleObserverAsync(Guid taskId, Guid targetUserId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        bool isParticipant = task.CreatorId == requesterId ||
            task.Assignments.Any(a => a.AssigneeId == requesterId);
        if (!isParticipant)
            throw new UnauthorizedAccessException("Bu tapşırığın iştirakçısı deyilsiniz.");

        var assignment = task.Assignments.FirstOrDefault(a => a.AssigneeId == targetUserId)
            ?? throw new KeyNotFoundException("İcraçı tapılmadı.");

        assignment.IsObserver = !assignment.IsObserver;
        await _taskRepository.SaveChangesAsync();
        await NotifyTaskChangedAsync(taskId, requesterId, "observerChanged", [targetUserId]);

        return await LoadTaskResponseDtoAsync(taskId);
    }

    private async Task ValidateDelegationTargetsAsync(Guid assignerId, IReadOnlyCollection<Guid> targetIds)
    {
        var assigner = await _userRepository.GetByIdAsync(assignerId)
            ?? throw new KeyNotFoundException("Tapşırığı yönləndirən istifadəçi tapılmadı.");
        var targets = await _userRepository.GetByIdsAsync(targetIds);
        if (targets.Count != targetIds.Distinct().Count())
            throw new KeyNotFoundException("Təyin edilən istifadəçilərdən biri tapılmadı.");

        var ranksByName = (await _userRankRepository.GetAllAsync())
            .ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var targetId in targetIds.Distinct())
        {
            if (!CanDelegateTo(assigner, targets[targetId], ranksByName))
                throw new UnauthorizedAccessException(
                    $"Bu tapşırığı {targets[targetId].FullName} istifadəçisinə yönləndirmək icazəniz yoxdur.");
        }
    }

    private static bool CanDelegateTo(
        AppUser assigner, AppUser target, IReadOnlyDictionary<string, UserRank> ranksByName)
    {
        if (assigner.Id == target.Id || UserRoleValues.Is(assigner.Role, UserRole.SuperAdmin))
            return true;

        var assignerRoleRank = UserRoleValues.AdministrativeRank(assigner.Role);
        var targetRoleRank = UserRoleValues.AdministrativeRank(target.Role);
        if (assignerRoleRank > targetRoleRank)
        {
            if (UserRoleValues.Is(assigner.Role, UserRole.Admin))
                return assigner.InstitutionId.HasValue && assigner.InstitutionId == target.InstitutionId;

            if (UserRoleValues.Is(assigner.Role, UserRole.DepartmentAdmin))
                return IsSameDepartment(assigner, target);
        }

        // Military superiority within the same department: an Employee whose
        // military rank outranks another Employee's in the same department can
        // delegate a task to them (e.g. Mayor -> Əsgər). A civilian/no rank
        // counts as the lowest, so any military rank outranks it.
        if (UserRoleValues.Is(assigner.Role, UserRole.Employee) &&
            UserRoleValues.Is(target.Role, UserRole.Employee) &&
            IsSameDepartment(assigner, target))
        {
            var assignerOrder = MilitaryRankOrder(assigner, ranksByName);
            var targetOrder = MilitaryRankOrder(target, ranksByName);
            return assignerOrder.HasValue && (!targetOrder.HasValue || assignerOrder.Value > targetOrder.Value);
        }

        // Ordinary employees cannot reassign tasks based only on rank.
        // Delegation authority belongs to institution/department administrators.
        return false;
    }

    private static string ToDative(string fullName)
    {
        var name = fullName.Trim();
        if (name.Length == 0)
            return name;

        const string vowels = "aeəıioöuüAEƏIİOÖUÜ";
        var lastVowel = name.LastOrDefault(c => vowels.Contains(c));
        var suffix = "aıouAIOU".Contains(lastVowel) ? "a" : "ə";
        return vowels.Contains(name[^1]) ? $"{name}y{suffix}" : $"{name}{suffix}";
    }

    private static int? MilitaryRankOrder(
        AppUser user, IReadOnlyDictionary<string, UserRank> ranksByName)
    {
        if (string.IsNullOrWhiteSpace(user.Rank) ||
            !ranksByName.TryGetValue(user.Rank.Trim(), out var rank) ||
            !rank.IsMilitary)
            return null;

        return rank.HierarchyOrder;
    }

    private static bool IsSameDepartment(AppUser first, AppUser second) =>
        first.InstitutionId.HasValue &&
        first.InstitutionId == second.InstitutionId &&
        first.DepartmentId.HasValue &&
        first.DepartmentId == second.DepartmentId;

    public async Task UpdateStatusAsync(Guid taskId, Guid userId, TaskItemStatus status)
    {
        var assignment = await _taskRepository.GetAssignmentAsync(taskId, userId)
            ?? throw new KeyNotFoundException("Tapşırıq tapılmadı və ya sizə verilməyib.");

        if (assignment.IsInformational)
            throw new UnauthorizedAccessException(
                "Bu tapşırıq sizə yalnız məlumat üçün göndərilib, icra statusu dəyişə bilməzsiniz.");

        if (assignment.IsObserver)
            throw new UnauthorizedAccessException(
                "Nəzarətçi tapşırığın icra statusunu dəyişə bilməz.");

        TaskItem? notifyTask = null;
        if (assignment.Status != status)
        {
            assignment.StatusChangedAt = DateTime.UtcNow;
            notifyTask = await _taskRepository.GetByIdAsync(taskId)
                ?? throw new KeyNotFoundException("Tapşırıq tapılmadı.");

            if (status == TaskItemStatus.Completed && assignment.Status == TaskItemStatus.Pending)
                throw new InvalidOperationException("Tapşırığı yalnız icraya götürdükdən sonra tamamlaya bilərsiniz.");

            // Tamamlanmanı təhvil verən öz icrasını geri götürə bilməz
            // (əvvəlcə tamamlanmanı geri götürməlidir); digər icraçı
            // öz statusunu geri götürə bilər.
            if (status == TaskItemStatus.Pending &&
                ((notifyTask.CompletionApprovalStatus == TaskCompletionApprovalStatus.AwaitingApproval &&
                  notifyTask.CompletionSubmittedById == userId) ||
                 (notifyTask.CompletionApprovalStatus == TaskCompletionApprovalStatus.Approved && notifyTask.IsCompleted)))
                throw new InvalidOperationException("Təsdiq gözləyən və ya təsdiqlənmiş tapşırığın statusu geri götürülə bilməz; əvvəlcə tamamlanmanı geri götürün.");

            if (status == TaskItemStatus.InProgress &&
                assignment.Status == TaskItemStatus.Completed &&
                notifyTask.CompletionApprovalStatus == TaskCompletionApprovalStatus.AwaitingApproval)
                throw new InvalidOperationException("Əvvəlcə tamamlanma təsdiqini geri götürün.");
        }

        assignment.Status = status;
        await _taskRepository.SaveChangesAsync();

        if (notifyTask is not null)
        {
            var actor = await _userRepository.GetByIdAsync(userId);
            var statusLabel = status switch
            {
                TaskItemStatus.Pending => "Baxılmayıb",
                TaskItemStatus.InProgress => "İcradadır",
                TaskItemStatus.Completed => "Tamamlanıb",
                TaskItemStatus.Rejected => "Rədd edilib",
                _ => status.ToString(),
            };
            await _notificationService.AddAsync(
                [notifyTask.CreatorId],
                userId,
                NotificationType.TaskStatus,
                "Tapşırıq statusu dəyişdi",
                $"{actor?.FullName ?? "İstifadəçi"} statusu {statusLabel} etdi : {notifyTask.Title}",
                "task",
                taskId);
            await NotifyTaskChangedAsync(taskId, userId, "updated");
        }
    }

    public async Task AcknowledgeInfoAsync(Guid taskId, Guid userId)
    {
        var assignment = await _taskRepository.GetAssignmentAsync(taskId, userId)
            ?? throw new KeyNotFoundException("Tapşırıq tapılmadı və ya sizə verilməyib.");

        if (!assignment.IsInformational)
            throw new UnauthorizedAccessException(
                "Bu tapşırıq sizə məlumat xarakterli göndərilməyib.");

        if (assignment.IsInfoAcknowledged) return;

        assignment.IsInfoAcknowledged = true;
        assignment.InfoAcknowledgedAt = DateTime.UtcNow;
        await _taskRepository.SaveChangesAsync();
        await NotifyTaskChangedAsync(taskId, userId, "infoAcknowledged");
    }

    public async Task CompleteTaskAsync(Guid taskId, Guid requesterId, bool value = true)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        // Müəssisə rəhbəri (Admin rolu) tapşırığı dərhal tamamlayır.
        // Tapşırığı yaradan da öz tapşırığını Admin kimi, icraçının
        // tamamlanmanı təsdiqə göndərməsini gözləmədən birbaşa
        // təsdiqləyib tamamlaya bilər.
        var requester = await _userRepository.GetByIdAsync(requesterId);
        var isDirectCompleter = requester is not null &&
            UserRoleValues.Is(requester.Role, UserRole.Admin);

        if (!isDirectCompleter && task.CreatorId != requesterId)
            throw new UnauthorizedAccessException("Yalnız yaradıcı tamamlaya bilər.");

        var changed = task.IsCompleted != value;
        task.IsCompleted = value;
        task.CompletedAt = value ? DateTime.UtcNow : null;
        if (value)
        {
            task.CompletionApprovalStatus = TaskCompletionApprovalStatus.Approved;
            task.CompletionSubmittedById = requesterId;
            task.CompletionSubmittedAt = task.CompletedAt;
            task.CompletionReviewedById = requesterId;
            task.CompletionReviewedAt = task.CompletedAt;
        }
        else
        {
            if (task.CompletionApprovalStatus != TaskCompletionApprovalStatus.NotSubmitted)
                ResetTaskCompletionApproval(task);
            ReopenCompletedAssignments(task.Assignments);
        }

        await _taskRepository.SaveChangesAsync();

        if (changed && value)
        {
            await _notificationService.AddAsync(
                task.Assignments.Select(a => a.AssigneeId),
                requesterId,
                NotificationType.TaskStatus,
                "Tapşırıq tamamlandı",
                $"Tapşırıq tamamlandı: {task.Title}",
                "task",
                taskId);
            await NotifyTaskChangedAsync(taskId, requesterId, value ? "completed" : "reopened");
        }
    }

    public async Task<TaskResponseDto> SubmitTaskCompletionAsync(Guid taskId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Tapşırıq tapılmadı.");
        if (!task.Assignments.Any(a => a.AssigneeId == requesterId && !a.IsInformational && !a.IsObserver))
            throw new UnauthorizedAccessException("Tapşırığı yalnız təyin olunmuş icraçı təsdiqə göndərə bilər.");
        if (task.CompletionApprovalStatus == TaskCompletionApprovalStatus.Approved && task.IsCompleted)
            throw new InvalidOperationException("Tapşırıq artıq təsdiqlənib və tamamlanıb.");

        // Artıq təsdiq gözləyirsə, başqa icraçı (məs. yönləndirən) tamamlamanı
        // göndərəndə göndəriş ona ötürülür (aşağıda SubmittedBy yenilənir).

        var requesterAssignment = task.Assignments.First(a => a.AssigneeId == requesterId && !a.IsInformational && !a.IsObserver);
        // Qeyd: frontend tamamlamada əvvəlcə statusu Completed edir, sonra
        // submit-completion çağırır — ona görə Completed burada artıq icraya
        // götürülmüş sayılır. Pending/Rejected hələ icraya götürmədiyini bildirir.
        if (requesterAssignment.Status == TaskItemStatus.Pending ||
            requesterAssignment.Status == TaskItemStatus.Rejected)
            throw new InvalidOperationException("Tapşırığı yalnız icraya götürdükdən sonra tamamlaya bilərsiniz.");

        if (task.CompletionApprovalStatus == TaskCompletionApprovalStatus.Approved)
            ResetTaskCompletionApproval(task);

        task.CompletionApprovalStatus = TaskCompletionApprovalStatus.AwaitingApproval;
        task.CompletionSubmittedById = requesterId;
        task.CompletionSubmittedAt = DateTime.UtcNow;
        task.CompletionReviewedById = null;
        task.CompletionReviewedAt = null;
        await _taskRepository.SaveChangesAsync();

        // Bildiriş yaradıcıya və təhvil verənin birbaşa göndərəninə gedir —
        // hər ikisi tamamlanmaya rəy verə bilər.
        var notifyIds = new[] { (Guid?)task.CreatorId, requesterAssignment.DelegatedById }
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        await _notificationService.AddAsync(
            notifyIds,
            requesterId,
            NotificationType.TaskCompletionApprovalRequested,
            "Tapşırıq təsdiq gözləyir",
            $"İcraçı tapşırığın tamamlanmasını təsdiqə göndərdi : {task.Title}",
            "task",
            taskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "completionSubmitted");

        return await LoadTaskResponseDtoAsync(taskId);
    }

    public async Task<TaskResponseDto> WithdrawTaskCompletionAsync(Guid taskId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Tapşırıq tapılmadı.");

        var assignment = task.Assignments.FirstOrDefault(a => a.AssigneeId == requesterId && !a.IsInformational && !a.IsObserver);
        if (assignment is null)
            throw new UnauthorizedAccessException("Tapşırığı yalnız təyin olunmuş icraçı geri götürə bilər.");
        if (task.CompletionSubmittedById != requesterId)
            throw new UnauthorizedAccessException("Tamamlamanı yalnız onu göndərmiş icraçı geri götürə bilər.");
        if (task.CompletionApprovalStatus != TaskCompletionApprovalStatus.AwaitingApproval)
            throw new InvalidOperationException("Yalnız rəhbər tərəfindən baxılmamış tamamlanma geri götürülə bilər.");

        ResetTaskCompletionApproval(task);
        assignment.Status = TaskItemStatus.InProgress;
        assignment.StatusChangedAt = DateTime.UtcNow;
        await _taskRepository.SaveChangesAsync();

        await _notificationService.AddAsync(
            [task.CreatorId],
            requesterId,
            NotificationType.TaskCompletionWithdrawn,
            "Tamamlanma geri götürüldü",
            $"İcraçı tapşırığın tamamlanmasını geri götürdü: {task.Title}",
            "task",
            taskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "completionWithdrawn");

        return await LoadTaskResponseDtoAsync(taskId);
    }

    public async Task<TaskResponseDto> ReviewTaskCompletionAsync(Guid taskId, Guid requesterId, bool approve)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Tapşırıq tapılmadı.");
        var submittedAssignment = task.CompletionSubmittedById.HasValue
            ? task.Assignments.FirstOrDefault(a =>
                a.AssigneeId == task.CompletionSubmittedById.Value &&
                !a.IsInformational && !a.IsObserver)
            : null;
        // Rəy verə bilənlər: yaradan və tamamlanmanı təhvil verənin
        // birbaşa göndərəni (məs. tapşırığı təhvil verənə Karimov veribsə,
        // Karimov da rəy verə bilər).
        var isCreator = task.CreatorId == requesterId;
        var isSubmitterDelegator = submittedAssignment?.DelegatedById == requesterId;
        if (!isCreator && !isSubmitterDelegator)
            throw new UnauthorizedAccessException("Tapşırığı yalnız yaradan və ya tamamlanmanı təhvil verənin göndərəni təsdiqləyə və ya geri qaytara bilər.");
        if (task.CompletionApprovalStatus != TaskCompletionApprovalStatus.AwaitingApproval)
            throw new InvalidOperationException("Yalnız təsdiq gözləyən tapşırığa baxıla bilər.");

        task.CompletionReviewedById = requesterId;
        task.CompletionReviewedAt = DateTime.UtcNow;
        task.CompletionApprovalStatus = approve ? TaskCompletionApprovalStatus.Approved : TaskCompletionApprovalStatus.Returned;
        task.IsCompleted = approve;
        task.CompletedAt = approve ? DateTime.UtcNow : null;

        if (submittedAssignment is not null)
        {
            submittedAssignment.Status = approve
                ? TaskItemStatus.Completed
                : TaskItemStatus.InProgress;
            submittedAssignment.StatusChangedAt = DateTime.UtcNow;
        }

        var recipientIds = task.CompletionSubmittedById.HasValue
            ? new[] { task.CompletionSubmittedById.Value }
            : task.Assignments.Where(a => !a.IsInformational).Select(a => a.AssigneeId);
        await _taskRepository.SaveChangesAsync();

        await _notificationService.AddAsync(
            recipientIds,
            requesterId,
            approve ? NotificationType.TaskCompletionApproved : NotificationType.TaskCompletionReturned,
            approve ? "Tapşırıq təsdiqləndi" : "Tapşırıq düzəliş üçün qaytarıldı",
            approve ? $"Rəhbər tapşırığı təsdiqlədi: {task.Title}" : $"Rəhbər tapşırığı düzəliş üçün qaytardı: {task.Title}",
            "task",
            taskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "completionReviewed");

        return await LoadTaskResponseDtoAsync(taskId);
    }

    private static void ResetTaskCompletionApproval(TaskItem task)
    {
        task.IsCompleted = false;
        task.CompletedAt = null;
        task.CompletionApprovalStatus = TaskCompletionApprovalStatus.NotSubmitted;
        task.CompletionSubmittedById = null;
        task.CompletionSubmittedAt = null;
        task.CompletionReviewedById = null;
        task.CompletionReviewedAt = null;
    }

    private static void ReopenCompletedAssignments(IEnumerable<TaskAssignment> assignments)
    {
        var reopenedAt = DateTime.UtcNow;
        foreach (var assignment in assignments.Where(a => a.Status == TaskItemStatus.Completed))
        {
            assignment.Status = TaskItemStatus.InProgress;
            assignment.StatusChangedAt = reopenedAt;
        }
    }

    public async Task<CommentDto> AddCommentAsync(Guid taskId, Guid authorId, AddCommentDto dto)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        bool isCreator = task.CreatorId == authorId;
        bool isAssignee = task.Assignments.Any(a => a.AssigneeId == authorId);

        if (!isCreator && !isAssignee)
            throw new UnauthorizedAccessException("Bu tapşırığa giriş icazəniz yoxdur.");

        if (dto.FileName is not null &&
            (dto.FileSize <= 0 || dto.FileSize > 5 * 1024 * 1024 ||
             string.IsNullOrWhiteSpace(dto.ContentType) ||
             string.IsNullOrWhiteSpace(dto.Base64Data)))
            throw new ArgumentException("Fayl məlumatları yanlışdır və ya fayl 5MB limitini keçir.");

        var author = await _userRepository.GetByIdAsync(authorId)
            ?? throw new KeyNotFoundException("İstifadəçi tapılmadı.");

        TaskComment? repliedComment = null;
        if (dto.ReplyToCommentId.HasValue)
        {
            repliedComment = await _taskRepository.GetCommentWithAuthorAsync(taskId, dto.ReplyToCommentId.Value);
            if (repliedComment is null)
                throw new ArgumentException("Cavab verilən mesaj bu tapşırıqda tapılmadı.");
            if (repliedComment.IsDeleted)
                throw new ArgumentException("Silinmiş mesaja cavab vermək mümkün deyil.");
        }

        var comment = TaskMapper.ToComment(dto, taskId, authorId, repliedComment);

        _taskRepository.AddComment(comment);

        // Mesaj göndərən xaricindəki bütün iştirakçıların oxunmamış bildirişini yandır
        foreach (var a in task.Assignments.Where(a => a.AssigneeId != authorId))
            a.IsSeen = false;

        // Creator başqası tərəfindən mesaj göndərilərsə creator-a da bildiriş
        if (task.CreatorId != authorId)
            task.CreatorHasNewMessage = true;

        await _taskRepository.SaveChangesAsync();

        await _notificationService.AddAsync(
            task.Assignments.Select(a => a.AssigneeId).Append(task.CreatorId),
            authorId,
            NotificationType.TaskComment,
            "Tapşırığa yeni şərh",
            $"{author.FullName} şərh yazdı : {task.Title}",
            "task",
            taskId);
        await NotifyTaskChangedAsync(taskId, authorId, "commentAdded");

        return TaskMapper.ToCommentDto(comment, author);
    }

    public async Task DeleteCommentAsync(Guid taskId, Guid commentId, Guid requesterId)
    {
        var comment = await _taskRepository.GetCommentAsync(taskId, commentId)
            ?? throw new KeyNotFoundException("Mesaj tapılmadı.");

        if (comment.AuthorId != requesterId)
            throw new UnauthorizedAccessException("Yalnız mesajın müəllifi onu silə bilər.");

        if (comment.IsDeleted)
            return;

        comment.IsDeleted = true;
        comment.DeletedAt = DateTime.UtcNow;
        comment.Text = string.Empty;
        comment.FileName = null;
        comment.FileSize = 0;
        comment.ContentType = null;
        comment.Base64Data = null;

        await _taskRepository.SaveChangesAsync();
        await NotifyTaskChangedAsync(taskId, requesterId, "commentDeleted");
    }

    public async Task<List<TaskResponseDto>> GetTasksScopedAsync(Guid? departmentId, Guid? institutionId)
    {
        List<Guid> userIds;
        if (departmentId.HasValue)
            userIds = await _userRepository.GetIdsByDepartmentAsync(departmentId.Value);
        else if (institutionId.HasValue)
            userIds = await _userRepository.GetIdsByInstitutionAsync(institutionId);
        else
            return [];

        var taskIds = await _taskRepository.GetScopedTaskIdsAsync(userIds);
        return await LoadTaskResponseDtosAsync(taskIds);
    }

    public async Task DeleteAsync(Guid taskId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithDeleteDetailsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        if (task.CreatorId != requesterId)
            throw new UnauthorizedAccessException("Yalnız yaradıcı silə bilər.");

        var recipientIds = task.Assignments
            .Select(a => a.AssigneeId)
            .Append(task.CreatorId)
            .Distinct()
            .ToList();

        _taskRepository.RemoveAssignments(task.Assignments);
        _taskRepository.RemoveSubTasks(task.SubTasks);
        _taskRepository.RemoveTask(task);
        await _taskRepository.SaveChangesAsync();
        await _realtimeNotifier.NotifyTaskChangedAsync(recipientIds, taskId, "deleted", requesterId);
    }

    public async Task MarkAsReadAsync(Guid taskId, Guid userId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        var assignment = task.Assignments.FirstOrDefault(a => a.AssigneeId == userId);
        if (task.CreatorId != userId && assignment is null)
            throw new UnauthorizedAccessException("Bu tapşırığa giriş icazəniz yoxdur.");

        if (assignment != null && !assignment.IsSeen)
            assignment.IsSeen = true;

        if (task.CreatorId == userId && task.CreatorHasNewMessage)
            task.CreatorHasNewMessage = false;

        var commentIds = await _taskRepository.GetActiveCommentIdsAsync(taskId);
        var alreadyReadIds = await _taskRepository.GetReadCommentIdsAsync(userId, commentIds);
        var alreadyReadIdSet = alreadyReadIds.ToHashSet();
        var newlyRead = commentIds
            .Where(commentId => !alreadyReadIdSet.Contains(commentId))
            .Select(commentId => TaskMapper.ToTaskCommentRead(commentId, userId, DateTime.UtcNow));
        _taskRepository.AddCommentReads(newlyRead);

        await _taskRepository.SaveChangesAsync();
        await NotifyTaskChangedAsync(taskId, userId, "read");
    }

    public async Task<SubTaskDto> AddSubTaskAsync(Guid taskId, Guid requesterId, string title)
    {
        var task = await _taskRepository.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        if (task.CreatorId != requesterId)
            throw new UnauthorizedAccessException("Yalnız yaradıcı alt tapşırıq əlavə edə bilər.");

        var subTask = TaskMapper.ToSubTask(taskId, title);
        _taskRepository.AddSubTask(subTask);
        await _taskRepository.SaveChangesAsync();
        await NotifyTaskChangedAsync(taskId, requesterId, "subtaskChanged");

        return TaskMapper.ToSubTaskDto(subTask);
    }

    public async Task<SubTaskDto> UpdateSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId, string title)
    {
        var task = await _taskRepository.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        if (task.CreatorId != requesterId)
            throw new UnauthorizedAccessException("Yalnız alt tapşırığı yaradan şəxs title-ni dəyişə bilər.");

        var subTask = await _taskRepository.GetSubTaskAsync(taskId, subTaskId)
            ?? throw new KeyNotFoundException("Alt tapşırıq tapılmadı.");

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Alt tapşırıq title-i boş ola bilməz.");

        subTask.Title = title.Trim();
        await _taskRepository.SaveChangesAsync();
        await NotifyTaskChangedAsync(taskId, requesterId, "subtaskChanged");

        return TaskMapper.ToSubTaskDto(subTask);
    }

    public async Task<SubTaskDto> AssignSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId, List<Guid> assigneeIds)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        if (task.CreatorId != requesterId)
            throw new UnauthorizedAccessException("Yalnız tapşırıq yaradıcısı alt tapşırıq icraçısını təyin edə bilər.");

        var subTask = await _taskRepository.GetSubTaskForAssignAsync(taskId, subTaskId)
            ?? throw new KeyNotFoundException("Alt tapşırıq tapılmadı.");

        var selectedIds = assigneeIds.Distinct().ToList();
        var newAssigneeIds = selectedIds
            .Except(subTask.AssigneeAssignments.Select(a => a.AssigneeId))
            .ToList();
        var eligibleIds = task.Assignments
            .Where(a => !a.IsInformational)
            .Select(a => a.AssigneeId)
            .ToHashSet();
        if (selectedIds.Any(id => !eligibleIds.Contains(id)))
            throw new UnauthorizedAccessException("İcraçı əsas tapşırığın təyinatlı icraçılarından olmalıdır.");

        _taskRepository.RemoveSubTaskAssignments(subTask.AssigneeAssignments);
        subTask.AssigneeAssignments = selectedIds
            .Select(id => TaskMapper.ToSubTaskAssignment(subTaskId, id))
            .ToList();
        subTask.AssigneeId = selectedIds.Count > 0 ? selectedIds[0] : null;
        await _taskRepository.SaveChangesAsync();
        await _taskRepository.LoadSubTaskAssigneeAsync(subTask);

        await _notificationService.AddAsync(
            newAssigneeIds,
            requesterId,
            NotificationType.SubtaskAssigned,
            "Alt tapşırıq təyin edildi",
            $"Sizə alt tapşırıq təyin edildi: {subTask.Title}",
            "subtask",
            subTaskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "subtaskChanged", selectedIds);

        var assignees = await _userRepository.GetByIdsAsync(selectedIds);
        var assigneeDtos = selectedIds
            .Where(assignees.ContainsKey)
            .Select(id => TaskMapper.ToSubTaskAssigneeDto(id, assignees[id]))
            .ToList();

        return TaskMapper.ToSubTaskDto(subTask, assigneeDtos);
    }

    public async Task<SubTaskDto> SubmitSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        var subTask = await _taskRepository.GetSubTaskWithDetailsAsync(taskId, subTaskId)
            ?? throw new KeyNotFoundException("Alt tapşırıq tapılmadı.");

        bool isAssignedExecutor = subTask.AssigneeAssignments.Any(a => a.AssigneeId == requesterId) &&
            task.Assignments.Any(a => a.AssigneeId == requesterId && !a.IsInformational);
        if (!isAssignedExecutor)
            throw new UnauthorizedAccessException("Alt tapşırığı yalnız təyin olunmuş icraçı təsdiqə göndərə bilər.");
        if (subTask.ApprovalStatus is SubTaskApprovalStatus.AwaitingApproval or SubTaskApprovalStatus.Approved)
            throw new InvalidOperationException("Alt tapşırıq artıq təsdiq gözləyir və ya təsdiqlənib.");

        subTask.ApprovalStatus = SubTaskApprovalStatus.AwaitingApproval;
        subTask.SubmittedById = requesterId;
        subTask.SubmittedAt = DateTime.UtcNow;
        subTask.ReviewedById = null;
        subTask.ReviewedAt = null;
        var reviewerId = GetSubTaskReviewerId(task);
        await _taskRepository.SaveChangesAsync();

        await _notificationService.AddAsync(
            [reviewerId],
            requesterId,
            NotificationType.SubtaskApprovalRequested,
            "Alt tapşırıq təsdiq gözləyir",
            $"İcraçı alt tapşırığın tamamlanmasını təsdiqə göndərdi: {subTask.Title}",
            "subtask",
            subTaskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "subtaskChanged");

        return TaskMapper.ToSubTaskDto(subTask, reviewerId);
    }

    public async Task<SubTaskDto> ReviewSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId, bool approve)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        var subTask = await _taskRepository.GetSubTaskForReviewAsync(taskId, subTaskId)
            ?? throw new KeyNotFoundException("Alt tapşırıq tapılmadı.");

        var reviewerId = GetSubTaskReviewerId(task);
        if (reviewerId != requesterId)
            throw new UnauthorizedAccessException("Alt tapşırığı yalnız icraçının birbaşa rəhbəri təsdiqləyə və ya geri qaytara bilər.");

        // Status məhdudiyyəti yoxdur: yaradan alt tapşırığı istənilən
        // statusda təsdiqləyə, düzəlişə qaytara və ya təsdiqini geri
        // götürə bilər.
        var wasAwaitingApproval = subTask.ApprovalStatus == SubTaskApprovalStatus.AwaitingApproval;
        var wasApproved = subTask.ApprovalStatus == SubTaskApprovalStatus.Approved;
        var isWithdrawApproval = !approve && wasApproved;
        var submittedById = subTask.SubmittedById;
        var notifySubmittedById = wasAwaitingApproval || wasApproved ? submittedById : null;

        subTask.ReviewedById = requesterId;
        subTask.ReviewedAt = DateTime.UtcNow;
        if (approve)
        {
            subTask.ApprovalStatus = SubTaskApprovalStatus.Approved;
            subTask.IsCompleted = true;
            // Tamamlayan yalnız baxılan təsdiqə göndərişin icraçısıdır;
            // birbaşa təsdiqdə (göndəriş baxılmırsa) heç kim tamamlayan
            // olmur və köhnə göndərən adı da təmizlənir.
            subTask.CompletedById = wasAwaitingApproval ? submittedById : null;
            if (!wasAwaitingApproval)
            {
                subTask.SubmittedById = null;
                subTask.SubmittedAt = null;
            }
        }
        else
        {
            subTask.ApprovalStatus = SubTaskApprovalStatus.Returned;
            subTask.IsCompleted = false;
            subTask.CompletedById = null;
            subTask.SubmittedById = null;
            subTask.SubmittedAt = null;
        }

        IEnumerable<Guid> recipients = notifySubmittedById.HasValue
            ? new[] { notifySubmittedById.Value }
            : subTask.AssigneeAssignments.Select(a => a.AssigneeId);
        await _taskRepository.SaveChangesAsync();
        await _taskRepository.LoadSubTaskCompletedByAsync(subTask);

        await _notificationService.AddAsync(
            recipients,
            requesterId,
            approve ? NotificationType.SubtaskApproved : NotificationType.SubtaskReturned,
            isWithdrawApproval
                ? "Alt tapşırıq təsdiqi geri götürüldü"
                : approve ? "Alt tapşırıq təsdiqləndi" : "Alt tapşırıq düzəliş üçün qaytarıldı",
            approve
                ? $"Rəhbər alt tapşırığı təsdiqlədi: {subTask.Title}"
                : isWithdrawApproval
                    ? $"Rəhbər alt tapşırığın təsdiqini geri götürdü: {subTask.Title}"
                    : $"Rəhbər alt tapşırığı düzəliş üçün geri qaytardı: {subTask.Title}",
            "subtask",
            subTaskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "subtaskChanged");

        return TaskMapper.ToSubTaskDto(subTask, reviewerId);
    }

    private static Guid GetSubTaskReviewerId(TaskItem task) => task.CreatorId;

    public async Task<SubTaskDto> WithdrawSubTaskSubmissionAsync(Guid taskId, Guid subTaskId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdWithAssignmentsAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        var subTask = await _taskRepository.GetSubTaskWithDetailsAsync(taskId, subTaskId)
            ?? throw new KeyNotFoundException("Alt tapşırıq tapılmadı.");

        bool isAssignedExecutor = subTask.AssigneeAssignments.Any(a => a.AssigneeId == requesterId) &&
            task.Assignments.Any(a => a.AssigneeId == requesterId && !a.IsInformational);
        if (!isAssignedExecutor || subTask.SubmittedById != requesterId)
            throw new UnauthorizedAccessException("Təsdiqi yalnız onu göndərmiş icraçı geri götürə bilər.");
        if (subTask.ApprovalStatus != SubTaskApprovalStatus.AwaitingApproval)
            throw new InvalidOperationException("Yalnız rəhbər tərəfindən baxılmamış təsdiq geri götürülə bilər.");

        subTask.ApprovalStatus = SubTaskApprovalStatus.NotSubmitted;
        subTask.SubmittedById = null;
        subTask.SubmittedAt = null;
        subTask.ReviewedById = null;
        subTask.ReviewedAt = null;
        subTask.IsCompleted = false;
        subTask.CompletedById = null;

        await _taskRepository.SaveChangesAsync();
        await _notificationService.AddAsync(
            [task.CreatorId],
            requesterId,
            NotificationType.SubtaskSubmissionWithdrawn,
            "Alt tapşırıq təsdiqi geri götürüldü",
            $"İcraçı alt tapşırığın təsdiqə göndərilməsini geri götürdü: {subTask.Title}",
            "subtask",
            subTaskId);
        await NotifyTaskChangedAsync(taskId, requesterId, "subtaskChanged");

        return TaskMapper.ToSubTaskDto(subTask);
    }

    public async Task DeleteSubTaskAsync(Guid taskId, Guid subTaskId, Guid requesterId)
    {
        var task = await _taskRepository.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException("Task tapılmadı.");

        if (task.CreatorId != requesterId)
            throw new UnauthorizedAccessException("Yalnız yaradıcı alt tapşırığı silə bilər.");

        var subTask = await _taskRepository.GetSubTaskAsync(taskId, subTaskId)
            ?? throw new KeyNotFoundException("Alt tapşırıq tapılmadı.");

        _taskRepository.RemoveSubTask(subTask);
        await _taskRepository.SaveChangesAsync();
        await NotifyTaskChangedAsync(taskId, requesterId, "subtaskChanged");
    }

    private async Task<List<TaskResponseDto>> LoadTaskResponseDtosAsync(IReadOnlyCollection<Guid> taskIds)
    {
        var result = new List<TaskResponseDto>(taskIds.Count);
        foreach (var id in taskIds)
            result.Add(await LoadTaskResponseDtoAsync(id));

        return result;
    }

    private async Task<TaskResponseDto> LoadTaskResponseDtoAsync(Guid taskId)
    {
        var task = await _taskRepository.GetByIdWithFullDetailsAsync(taskId);

        // Cari icraçılar bütün icra təyinatlarıdır (nəzarətçi/məlumat
        // xarakterli çıxılmaqla). Yönləndirmə heç kimin statusunu
        // dəyişmir: yönləndirən də, yönləndirilən də öz statusu ilə
        // qalır (yeni icraçı Pending — "İcraya götür" aktiv).
        var currentAssignments = task.Assignments
            .Where(a => !a.IsInformational && !a.IsObserver)
            .ToList();

        var routingActorIds = task.Assignments
            .Select(a => a.DelegatedById ?? task.CreatorId)
            .Where(id => id != task.CreatorId)
            .Distinct()
            .ToList();
        var routingActors = await _userRepository.GetByIdsAsync(routingActorIds);
        var allRanks = await _userRankRepository.GetAllAsync();
        var canonicalRanks = allRanks
            .ToDictionary(rank => rank.Name.Trim(), rank => rank.Name, StringComparer.OrdinalIgnoreCase);
        var rankOrders = allRanks
            .GroupBy(rank => rank.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().HierarchyOrder, StringComparer.OrdinalIgnoreCase);

        AppUser? GetRoutingActor(Guid userId) =>
            userId == task.CreatorId
                ? task.Creator
                : routingActors.TryGetValue(userId, out var actor) ? actor : null;

        string? GetCanonicalRank(AppUser? user) =>
            user?.Rank is { } rankName && canonicalRanks.TryGetValue(rankName.Trim(), out var canonicalRank)
                ? canonicalRank
                : null;

        var dto = TaskMapper.ToDto(task, currentAssignments, GetCanonicalRank, GetRoutingActor);

        // Routing tarixçəsində recipient-lər rütbə üzrə yuxarıdan aşağıya
        // (HierarchyOrder azalan), eyni rütbədə əlifba üzrə.
        foreach (var step in dto.RoutingHistory)
        {
            foreach (var recipient in step.Recipients)
            {
                recipient.RankHierarchyOrder =
                    recipient.Rank is { } rankName && rankOrders.TryGetValue(rankName.Trim(), out var order)
                        ? order
                        : null;
            }

            step.Recipients = step.Recipients
                .OrderByDescending(r => r.RankHierarchyOrder ?? -1)
                .ThenBy(r => r.FullName)
                .ToList();
        }

        // İcraçı siyahıları da əlavə ardıcıllığına deyil, rütbəyə görədir:
        // nəzarətçi/məlumat qrupları saxlanılır, qrup daxili HierarchyOrder azalan.
        foreach (var assignee in dto.Assignees.Concat(dto.CurrentAssignees))
        {
            assignee.RankHierarchyOrder =
                assignee.Rank is { } assigneeRank && rankOrders.TryGetValue(assigneeRank.Trim(), out var assigneeOrder)
                    ? assigneeOrder
                    : null;
        }

        dto.Assignees = dto.Assignees
            .OrderByDescending(a => a.IsObserver)
            .ThenBy(a => a.IsInformational)
            .ThenByDescending(a => a.RankHierarchyOrder ?? -1)
            .ThenBy(a => a.FullName)
            .ToList();
        dto.CurrentAssignees = dto.CurrentAssignees
            .OrderByDescending(a => a.IsObserver)
            .ThenBy(a => a.IsInformational)
            .ThenByDescending(a => a.RankHierarchyOrder ?? -1)
            .ThenBy(a => a.FullName)
            .ToList();

        return dto;
    }
}
