using FnBook.Application.DTOs;
using FnBook.Domain.Entities;

namespace FnBook.Application.Mappings;

public static class CommentMapping
{
    public static CommentResponseDto ToResponseDto(this Comment comment, User? author) => new()
    {
        Id = comment.Id,
        UserId = comment.UserId,
        NewsId = comment.NewsId,
        ParentCommentId = comment.ParentCommentId,
        Text = comment.Text,
        Date = comment.Date,
        Author = author is null ? null : new CommentAuthorDto(author.Id, author.Name, author.ProfilePicture)
    };

    public static Comment ToEntity(this CreateCommentDto dto, Guid authorId) => new()
    {
        Id = Guid.NewGuid(),
        UserId = authorId,
        NewsId = dto.NewsId,
        ParentCommentId = dto.ParentCommentId,
        Text = dto.Text,
        Date = DateTime.UtcNow
    };

    public static void ApplyUpdate(this Comment comment, UpdateCommentDto dto)
    {
        comment.Text = dto.Text;
    }
}
