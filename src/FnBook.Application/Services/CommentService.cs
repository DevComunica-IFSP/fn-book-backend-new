using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Domain.Entities;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;
    private readonly INewsRepository _newsRepository;
    private readonly INotificationService _notificationService;
    private readonly IUserRepository _userRepository;

    public CommentService(
        ICommentRepository commentRepository,
        INewsRepository newsRepository,
        INotificationService notificationService,
        IUserRepository userRepository)
    {
        _userRepository = userRepository;
        _commentRepository = commentRepository;
        _newsRepository = newsRepository;
        _notificationService = notificationService;
    }

    public async Task<IEnumerable<CommentResponseDto>> GetAllAsync()
    {
        var comments = (await _commentRepository.GetAllAsync()).ToList();
        var authors = (await _userRepository.GetByIdsAsync(comments.Select(c => c.UserId))).ToDictionary(u => u.Id);
        return comments.Select(c => c.ToResponseDto(authors.GetValueOrDefault(c.UserId)));
    }

    public async Task<CommentResponseDto?> GetByIdAsync(Guid id)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        return comment is null ? null : await ToResponseDtoAsync(comment);
    }

    public async Task<CommentResponseDto> CreateAsync(CreateCommentDto dto, Actor actor)
    {
        if (await _newsRepository.GetByIdAsync(dto.NewsId) is null)
            throw new ArgumentException("Notícia não encontrada.");

        var parent = dto.ParentCommentId is { } parentId ? await _commentRepository.GetByIdAsync(parentId) : null;
        if (dto.ParentCommentId is not null && parent?.NewsId != dto.NewsId)
            throw new ArgumentException("O comentário respondido não existe nesta notícia.");

        var created = await _commentRepository.CreateAsync(dto.ToEntity(actor.UserId));

        if (parent is not null && parent.UserId != actor.UserId)
            await _notificationService.NotifyAsync(parent.UserId, parent.Id, NotificationTypes.Reply);

        return await ToResponseDtoAsync(created);
    }

    public async Task<CommentResponseDto?> UpdateAsync(Guid id, UpdateCommentDto dto, Actor actor)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        if (comment is null)
            return null;

        actor.EnsureCanManage(comment.UserId);
        comment.ApplyUpdate(dto);
        var updated = await _commentRepository.UpdateAsync(comment);
        return await ToResponseDtoAsync(updated);
    }

    public async Task<bool> DeleteAsync(Guid id, Actor actor)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        if (comment is null)
            return false;

        actor.EnsureCanManage(comment.UserId);
        return await _commentRepository.DeleteAsync(id);
    }

    private async Task<CommentResponseDto> ToResponseDtoAsync(Comment comment) =>
        comment.ToResponseDto(await _userRepository.GetByIdAsync(comment.UserId));
}
