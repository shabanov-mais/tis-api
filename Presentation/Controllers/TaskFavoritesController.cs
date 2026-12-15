using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers;

[ApiController]
[Route("api/task-favorites")]
[Authorize]
public class TaskFavoritesController : ControllerBase
{
    private readonly IUserTaskFavoriteService _favoriteService;

    public TaskFavoritesController(IUserTaskFavoriteService favoriteService) =>
        _favoriteService = favoriteService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetMine()
    {
        return Ok(await _favoriteService.GetMineAsync(CurrentUserId));
    }

    [HttpPost("{taskId}")]
    public async Task<IActionResult> Add(Guid taskId)
    {
        await _favoriteService.AddAsync(CurrentUserId, taskId);
        return NoContent();
    }

    [HttpDelete("{taskId}")]
    public async Task<IActionResult> Remove(Guid taskId)
    {
        await _favoriteService.RemoveAsync(CurrentUserId, taskId);
        return NoContent();
    }
}
