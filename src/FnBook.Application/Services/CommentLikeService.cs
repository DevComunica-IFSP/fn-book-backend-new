using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class CommentLikeService : ICommentLikeService
{
    private readonly ICommentLikeRepository _commentLikeRepository;

    public CommentLikeService(ICommentLikeRepository commentLikeRepository)
    {
        _commentLikeRepository = commentLikeRepository;
    }

    public async Task<IEnumerable<CommentLikeResponseDto>> GetByCommentIdAsync(Guid commentId)
    {
        var likes = await _commentLikeRepository.GetByCommentIdAsync(commentId);
        return likes.Select(l => l.ToResponseDto());
    }

    public async Task<CommentLikeResponseDto?> CreateAsync(CreateCommentLikeDto dto, Actor actor)
    {
        if (await _commentLikeRepository.ExistsAsync(actor.UserId, dto.CommentId))
            return null;

        var created = await _commentLikeRepository.CreateAsync(dto.ToEntity(actor.UserId));
        return created.ToResponseDto();
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid commentId, Actor actor)
    {
        actor.EnsureIsOwner(userId);
        return await _commentLikeRepository.DeleteAsync(userId, commentId);
    }
}
