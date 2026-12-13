using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers
{
    [ApiController]
    [Route("api/institutions")]
    [Authorize]
    public class InstitutionsController : ControllerBase
    {
        private readonly IInstitutionService _institutionService;

        public InstitutionsController(IInstitutionService institutionService) =>
            _institutionService = institutionService;

        private Guid CurrentUserId =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _institutionService.GetAllAsync(CurrentUserId));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            return Ok(await _institutionService.GetByIdAsync(id, CurrentUserId));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateInstitutionDto dto)
        {
            return Ok(await _institutionService.CreateAsync(dto, CurrentUserId));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateInstitutionDto dto)
        {
            return Ok(await _institutionService.UpdateAsync(id, dto, CurrentUserId));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _institutionService.DeleteAsync(id, CurrentUserId);
            return NoContent();
        }
    }
}
