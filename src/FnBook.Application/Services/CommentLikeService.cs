using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Domain.Entities;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class CommentLikeService : ICommentLikeService
{
    private readonly ICommentLikeRepository _commentLikeRepository;
    private readonly ICommentRepository _commentRepository;
    private readonly INotificationService _notificationService;

    public CommentLikeService(
        ICommentLikeRepository commentLikeRepository,
        ICommentRepository commentRepository,
        INotificationService notificationService)
    {
        _commentLikeRepository = commentLikeRepository;
        _commentRepository = commentRepository;
        _notificationService = notificationService;
    }

    public async Task<IEnumerable<CommentLikeResponseDto>> GetByCommentIdAsync(Guid commentId)
    {
        var likes = await _commentLikeRepository.GetByCommentIdAsync(commentId);
        return likes.Select(l => l.ToResponseDto());
    }

    public async Task<CommentLikeResponseDto?> CreateAsync(CreateCommentLikeDto dto, Actor actor)
    {
        var comment = await _commentRepository.GetByIdAsync(dto.CommentId)
            ?? throw new ArgumentException("Comentário não encontrado.");

        if (await _commentLikeRepository.ExistsAsync(actor.UserId, dto.CommentId))
            return null;

        var created = await _commentLikeRepository.CreateAsync(dto.ToEntity(actor.UserId));

        if (comment.UserId != actor.UserId)
            await _notificationService.NotifyAsync(comment.UserId, comment.Id, NotificationTypes.Like);

        return created.ToResponseDto();
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid commentId, Actor actor)
    {
        actor.EnsureIsOwner(userId);
        return await _commentLikeRepository.DeleteAsync(userId, commentId);
    }
}
