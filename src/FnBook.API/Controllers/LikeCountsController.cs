using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FnBook.API.Controllers;

[ApiController]
[Route("api/like-counts")]
[AllowAnonymous]
public class LikeCountsController(ILikeCountService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(LikeCountsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get([FromQuery] Guid[] newsIds, [FromQuery] Guid[] commentIds) =>
        Ok(await service.GetAsync(newsIds, commentIds));
}
