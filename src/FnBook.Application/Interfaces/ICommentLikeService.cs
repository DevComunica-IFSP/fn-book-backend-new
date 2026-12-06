using FnBook.Application.DTOs;
using FnBook.Application.Security;

namespace FnBook.Application.Interfaces;

public interface ICommentLikeService
{
    Task<IEnumerable<CommentLikeResponseDto>> GetByCommentIdAsync(Guid commentId);
    Task<CommentLikeResponseDto?> CreateAsync(CreateCommentLikeDto dto, Actor actor);
    Task<bool> DeleteAsync(Guid userId, Guid commentId, Actor actor);
}
