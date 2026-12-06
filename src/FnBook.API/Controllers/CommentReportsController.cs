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
public class CommentReportsController(ICommentReportService service) : ControllerBase
{
    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CommentReportResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await service.GetAllAsync());

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CommentReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var entity = await service.GetByIdAsync(id);
        return entity is null ? NotFound() : Ok(entity);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("by-comment/{commentId:guid}")]
    [ProducesResponseType(typeof(IEnumerable<CommentReportResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByCommentId(Guid commentId) =>
        Ok(await service.GetByCommentIdAsync(commentId));

    [HttpPost]
    [ProducesResponseType(typeof(CommentReportResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCommentReportDto dto)
    {
        var entity = await service.CreateAsync(dto, User.ToActor());
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CommentReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCommentReportDto dto)
    {
        var entity = await service.UpdateAsync(id, dto);
        return entity is null ? NotFound() : Ok(entity);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id) =>
        await service.DeleteAsync(id) ? NoContent() : NotFound();
}
