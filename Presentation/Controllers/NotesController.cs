using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotesController : ControllerBase
    {
        private readonly INoteService _noteService;

        public NotesController(INoteService noteService) => _noteService = noteService;

        private string CurrentLogin =>
            User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _noteService.GetAllAsync(CurrentLogin));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SaveNoteDto dto)
        {
            return Ok(await _noteService.CreateAsync(dto, CurrentLogin));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveNoteDto dto)
        {
            return Ok(await _noteService.UpdateAsync(id, dto, CurrentLogin));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _noteService.DeleteAsync(id, CurrentLogin);
            return NoContent();
        }

    }
}
