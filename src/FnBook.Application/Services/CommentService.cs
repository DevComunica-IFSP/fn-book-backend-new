using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;

    public CommentService(ICommentRepository commentRepository)
    {
        _commentRepository = commentRepository;
    }

    public async Task<IEnumerable<CommentResponseDto>> GetAllAsync()
    {
        var comments = await _commentRepository.GetAllAsync();
        return comments.Select(c => c.ToResponseDto());
    }

    public async Task<CommentResponseDto?> GetByIdAsync(Guid id)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        return comment?.ToResponseDto();
    }

    public async Task<CommentResponseDto> CreateAsync(CreateCommentDto dto, Actor actor)
    {
        var created = await _commentRepository.CreateAsync(dto.ToEntity(actor.UserId));
        return created.ToResponseDto();
    }

    public async Task<CommentResponseDto?> UpdateAsync(Guid id, UpdateCommentDto dto, Actor actor)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        if (comment is null)
            return null;

        actor.EnsureCanManage(comment.UserId);
        comment.ApplyUpdate(dto);
        var updated = await _commentRepository.UpdateAsync(comment);
        return updated.ToResponseDto();
    }

    public async Task<bool> DeleteAsync(Guid id, Actor actor)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        if (comment is null)
            return false;

        actor.EnsureCanManage(comment.UserId);
        return await _commentRepository.DeleteAsync(id);
    }
}
