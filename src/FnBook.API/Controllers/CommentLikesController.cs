using FnBook.API.Authentication;
using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FnBook.API.Controllers;

[ApiController]
[Route("api/comment-likes")]
[Authorize]
public class CommentLikesController : ControllerBase
{
    private readonly ICommentLikeService _commentLikeService;

    public CommentLikesController(ICommentLikeService commentLikeService)
    {
        _commentLikeService = commentLikeService;
    }

    [HttpGet("by-comment/{commentId:guid}")]
    [HttpGet("comentario/{commentId:guid}")]
    [ProducesResponseType(typeof(IEnumerable<CommentLikeResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByComment(Guid commentId) =>
        Ok(await _commentLikeService.GetByCommentIdAsync(commentId));

    [HttpPost]
    [ProducesResponseType(typeof(CommentLikeResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateCommentLikeDto dto)
    {
        var like = await _commentLikeService.CreateAsync(dto, User.ToActor());
        if (like is null)
            return Conflict(new { error = "Usuário já curtiu esse comentário" });

        return CreatedAtAction(nameof(GetByComment), new { commentId = like.CommentId }, like);
    }

    [HttpDelete("{commentId:guid}/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid commentId, Guid userId) =>
        await _commentLikeService.DeleteAsync(userId, commentId, User.ToActor()) ? NoContent() : NotFound();
}
