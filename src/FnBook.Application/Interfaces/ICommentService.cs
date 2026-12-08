using FnBook.Application.DTOs;
using FnBook.Application.Security;

namespace FnBook.Application.Interfaces;

public interface ICommentService
{
    Task<IEnumerable<CommentResponseDto>> GetAllAsync();
    Task<CommentResponseDto?> GetByIdAsync(Guid id);
    Task<CommentResponseDto> CreateAsync(CreateCommentDto dto, Actor actor);
    Task<CommentResponseDto?> UpdateAsync(Guid id, UpdateCommentDto dto, Actor actor);
    Task<bool> DeleteAsync(Guid id, Actor actor);
}
