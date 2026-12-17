using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService) => _taskService = taskService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTaskDto dto)
    {
        var result = await _taskService.CreateTaskAsync(dto, CurrentUserId);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMine()
        => Ok(await _taskService.GetMyTasksAsync(CurrentUserId));

    [HttpGet("assigned")]
    public async Task<IActionResult> GetAssignedToMe()
        => Ok(await _taskService.GetAssignedToMeAsync(CurrentUserId));

    [HttpGet("all")]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _taskService.GetAllTasksForAdminAsync(CurrentUserId));
    }

    [HttpGet("scope")]
    public async Task<IActionResult> GetInScope()
    {
        return Ok(await _taskService.GetTasksInScopeAsync(CurrentUserId));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
        => Ok(await _taskService.GetByIdAsync(id, CurrentUserId));

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskDto dto)
    {
        var result = await _taskService.UpdateTaskAsync(id, dto, CurrentUserId);
        return Ok(result);
    }

    [HttpPost("{id}/delegate")]
    public async Task<IActionResult> Delegate(Guid id, [FromBody] DelegateTaskDto dto)
    {
        var result = await _taskService.DelegateTaskAsync(id, dto.AssigneeIds, dto.ObserverIds, CurrentUserId);
        return Ok(result);
    }

    [HttpPost("{id}/delegate/withdraw")]
    public async Task<IActionResult> WithdrawDelegation(Guid id, [FromBody] WithdrawDelegationDto? dto)
    {
        var result = await _taskService.WithdrawDelegationAsync(id, dto?.UserId, CurrentUserId);
        return Ok(result);
    }

    [HttpPost("{id}/assignees/{userId}/toggle-observer")]
    public async Task<IActionResult> ToggleObserver(Guid id, Guid userId)
    {
        var result = await _taskService.ToggleObserverAsync(id, userId, CurrentUserId);
        return Ok(result);
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] TaskItemStatus status)
    {
        await _taskService.UpdateStatusAsync(id, CurrentUserId, status);
        return NoContent();
    }

    [HttpPatch("{id}/acknowledge-info")]
    public async Task<IActionResult> AcknowledgeInfo(Guid id)
    {
        await _taskService.AcknowledgeInfoAsync(id, CurrentUserId);
        return NoContent();
    }

    [HttpPatch("{id}/complete")]
    public async Task<IActionResult> Complete(Guid id, [FromBody] bool value = true)
    {
        await _taskService.CompleteTaskAsync(id, CurrentUserId, value);
        return NoContent();
    }

    [HttpPost("{id}/submit-completion")]
    public async Task<IActionResult> SubmitCompletion(Guid id)
        => Ok(await _taskService.SubmitTaskCompletionAsync(id, CurrentUserId));

    [HttpPost("{id}/withdraw-completion")]
    public async Task<IActionResult> WithdrawCompletion(Guid id)
        => Ok(await _taskService.WithdrawTaskCompletionAsync(id, CurrentUserId));

    [HttpPatch("{id}/completion-review")]
    public async Task<IActionResult> ReviewCompletion(Guid id, [FromBody] ReviewSubTaskDto dto)
        => Ok(await _taskService.ReviewTaskCompletionAsync(id, CurrentUserId, dto.Approve));

    [HttpPost("{id}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        await _taskService.MarkAsReadAsync(id, CurrentUserId);
        return NoContent();
    }

    [HttpPost("{id}/comments")]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddCommentDto dto)
    {
        var comment = await _taskService.AddCommentAsync(id, CurrentUserId, dto);
        return Ok(comment);
    }

    [HttpDelete("{id}/comments/{commentId}")]
    public async Task<IActionResult> DeleteComment(Guid id, Guid commentId)
    {
        await _taskService.DeleteCommentAsync(id, commentId, CurrentUserId);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _taskService.DeleteAsync(id, CurrentUserId);
        return NoContent();
    }

    [HttpPost("{id}/subtasks")]
    public async Task<IActionResult> AddSubTask(Guid id, [FromBody] string title)
    {
        var result = await _taskService.AddSubTaskAsync(id, CurrentUserId, title);
        return Ok(result);
    }

    [HttpPatch("{id}/subtasks/{subTaskId}")]
    public async Task<IActionResult> UpdateSubTask(Guid id, Guid subTaskId, [FromBody] string title)
    {
        var result = await _taskService.UpdateSubTaskAsync(id, subTaskId, CurrentUserId, title);
        return Ok(result);
    }

    [HttpPatch("{id}/subtasks/{subTaskId}/assign")]
    public async Task<IActionResult> AssignSubTask(Guid id, Guid subTaskId, [FromBody] AssignSubTaskDto dto)
    {
        var result = await _taskService.AssignSubTaskAsync(id, subTaskId, CurrentUserId, dto.AssigneeIds);
        return Ok(result);
    }

    [HttpPatch("{id}/subtasks/{subTaskId}/toggle")]
    public async Task<IActionResult> ToggleSubTask(Guid id, Guid subTaskId)
    {
        var result = await _taskService.SubmitSubTaskAsync(id, subTaskId, CurrentUserId);
        return Ok(result);
    }

    [HttpPost("{id}/subtasks/{subTaskId}/submit")]
    public async Task<IActionResult> SubmitSubTask(Guid id, Guid subTaskId)
    {
        var result = await _taskService.SubmitSubTaskAsync(id, subTaskId, CurrentUserId);
        return Ok(result);
    }

    [HttpPatch("{id}/subtasks/{subTaskId}/withdraw")]
    public async Task<IActionResult> WithdrawSubTaskSubmission(Guid id, Guid subTaskId)
    {
        var result = await _taskService.WithdrawSubTaskSubmissionAsync(id, subTaskId, CurrentUserId);
        return Ok(result);
    }

    [HttpPatch("{id}/subtasks/{subTaskId}/review")]
    public async Task<IActionResult> ReviewSubTask(Guid id, Guid subTaskId, [FromBody] ReviewSubTaskDto dto)
    {
        var result = await _taskService.ReviewSubTaskAsync(id, subTaskId, CurrentUserId, dto.Approve);
        return Ok(result);
    }

    [HttpDelete("{id}/subtasks/{subTaskId}")]
    public async Task<IActionResult> DeleteSubTask(Guid id, Guid subTaskId)
    {
        await _taskService.DeleteSubTaskAsync(id, subTaskId, CurrentUserId);
        return NoContent();
    }
}
