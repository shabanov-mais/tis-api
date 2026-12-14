using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly IUserFavoriteService _favoriteService;

    public FavoritesController(IUserFavoriteService favoriteService) =>
        _favoriteService = favoriteService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetMine()
    {
        return Ok(await _favoriteService.GetMineAsync(CurrentUserId));
    }

    [HttpPost("{userId}")]
    public async Task<IActionResult> Add(Guid userId)
    {
        await _favoriteService.AddAsync(CurrentUserId, userId);
        return NoContent();
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> Remove(Guid userId)
    {
        await _favoriteService.RemoveAsync(CurrentUserId, userId);
        return NoContent();
    }
}
