using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RanksController : ControllerBase
{
    private readonly IRankService _rankService;

    public RanksController(IRankService rankService) =>
        _rankService = rankService;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _rankService.GetAllAsync());
    }
}
