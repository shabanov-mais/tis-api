using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AnnouncementsController : ControllerBase
    {
        private readonly IAnnouncementService _announcementService;

        public AnnouncementsController(IAnnouncementService announcementService) =>
            _announcementService = announcementService;

        private Guid CurrentUserId =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string CurrentUserLogin =>
            User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

        [HttpGet]
        public async Task<IActionResult> GetMine()
        {
            return Ok(await _announcementService.GetMineAsync(CurrentUserId, CurrentUserLogin));
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _announcementService.GetAllAsync(CurrentUserId));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAnnouncementDto dto)
        {
            return Ok(await _announcementService.CreateAsync(dto, CurrentUserId));
        }

        [HttpPost("{id}/read")]
        public async Task<IActionResult> MarkRead(Guid id)
        {
            await _announcementService.MarkReadAsync(id, CurrentUserLogin);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _announcementService.DeleteAsync(id, CurrentUserId);
            return NoContent();
        }

    }
}
