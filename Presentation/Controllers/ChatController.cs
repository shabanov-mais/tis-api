using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;

        public ChatController(IChatService chatService) => _chatService = chatService;

        private string CurrentLogin =>
            User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

        [HttpGet("messages")]
        public async Task<IActionResult> GetMessages([FromQuery] string with)
        {
            return Ok(await _chatService.GetMessagesAsync(CurrentLogin, with));
        }

        [HttpPost("messages")]
        public async Task<IActionResult> Send([FromBody] SendChatMessageDto dto)
        {
            return Ok(await _chatService.SendAsync(dto, CurrentLogin));
        }

        [HttpPatch("messages/read")]
        public async Task<IActionResult> MarkRead([FromQuery] string from)
        {
            await _chatService.MarkReadAsync(CurrentLogin, from);
            return NoContent();
        }

        [HttpDelete("messages/{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _chatService.DeleteAsync(id, CurrentLogin);
            return NoContent();
        }

        [HttpPatch("messages/{id}")]
        public async Task<IActionResult> Edit(Guid id, [FromBody] EditChatMessageDto dto)
        {
            await _chatService.EditAsync(id, dto, CurrentLogin);
            return NoContent();
        }

        [HttpGet("unread")]
        public async Task<IActionResult> GetUnread([FromQuery] string? from)
        {
            var count = await _chatService.GetUnreadCountAsync(CurrentLogin, from);
            return Ok(new { count });
        }

        [HttpPost("heartbeat")]
        public IActionResult Heartbeat()
        {
            _chatService.Heartbeat(CurrentLogin);
            return NoContent();
        }

        [HttpGet("online")]
        public IActionResult GetOnline()
        {
            return Ok(_chatService.GetOnlineLogins());
        }

        [HttpGet("conversations")]
        public async Task<IActionResult> GetConversations()
        {
            return Ok(await _chatService.GetConversationsAsync(CurrentLogin));
        }

    }
}
