using FnBook.API.Authentication;
using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FnBook.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NewsController : ControllerBase
{
    private readonly INewsService _newsService;

    public NewsController(INewsService newsService)
    {
        _newsService = newsService;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<NewsResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await _newsService.GetAllAsync());

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(NewsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var news = await _newsService.GetByIdAsync(id);
        return news is null ? NotFound() : Ok(news);
    }

    [HttpPost]
    [ProducesResponseType(typeof(NewsResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateNewsDto dto)
    {
        var news = await _newsService.CreateAsync(dto, User.ToActor());
        return CreatedAtAction(nameof(GetById), new { id = news.Id }, news);
    }

    [HttpPost("{id:guid}/views")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegisterView(Guid id) =>
        await _newsService.RegisterViewAsync(id, User.ToActor()) is { } views ? Ok(views) : NotFound();

    [HttpPost("{id:guid}/shares")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegisterShare(Guid id) =>
        await _newsService.RegisterShareAsync(id, User.ToActor()) is { } shares ? Ok(shares) : NotFound();

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(NewsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateNewsDto dto)
    {
        var news = await _newsService.UpdateAsync(id, dto, User.ToActor());
        return news is null ? NotFound() : Ok(news);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:guid}/verification")]
    [ProducesResponseType(typeof(NewsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Verify(Guid id, [FromBody] VerifyNewsDto dto)
    {
        var news = await _newsService.VerifyAsync(id, dto, User.ToActor());
        return news is null ? NotFound() : Ok(news);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id) =>
        await _newsService.DeleteAsync(id, User.ToActor()) ? NoContent() : NotFound();
}
