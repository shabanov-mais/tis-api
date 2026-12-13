using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService) =>
        _notificationService = notificationService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetMine([FromQuery] bool unreadOnly = false)
    {
        return Ok(await _notificationService.GetMineAsync(CurrentUserId, unreadOnly));
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var count = await _notificationService.GetUnreadCountAsync(CurrentUserId);
        return Ok(new { count });
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        var notification = await _notificationService.MarkReadAsync(id, CurrentUserId);
        return notification is null ? NotFound() : Ok(notification);
    }

    [HttpPatch("{id:guid}/unread")]
    public async Task<IActionResult> MarkUnread(Guid id)
    {
        var notification = await _notificationService.MarkUnreadAsync(id, CurrentUserId);
        return notification is null ? NotFound() : Ok(notification);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return await _notificationService.DeleteAsync(id, CurrentUserId)
            ? NoContent()
            : NotFound();
    }

    [HttpDelete("clear-all")]
    public async Task<IActionResult> ClearAll()
    {
        await _notificationService.ClearAllAsync(CurrentUserId);
        return NoContent();
    }
}
