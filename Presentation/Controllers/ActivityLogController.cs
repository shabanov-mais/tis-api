using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ActivityLogController : ControllerBase
    {
        private readonly IActivityLogService _activityLogService;

        public ActivityLogController(IActivityLogService activityLogService) =>
            _activityLogService = activityLogService;

        private Guid CurrentUserId =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _activityLogService.GetAllAsync(CurrentUserId));
        }

        // Audit artıq serverdə mərkəzi middleware ilə avtomatik yazılır.
        // Bu endpoint yalnız geriyə-uyğunluq üçün saxlanılır — client-dən gələn
        // məzmunu jurnala YAZMIR (saxta qeydin qarşısı).
        [HttpPost]
        public IActionResult Add([FromBody] AddActivityLogDto dto)
        {
            return Ok();
        }
    }
}
