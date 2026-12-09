using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.DTOs;

public record CreateCommentDto
{
    public Guid NewsId { get; init; }
    public Guid? ParentCommentId { get; init; }
    [Required]
    public string Text { get; init; } = string.Empty;
}

public record UpdateCommentDto
{
    [Required]
    public string Text { get; init; } = string.Empty;
}

public record CommentResponseDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public Guid NewsId { get; init; }
    public Guid? ParentCommentId { get; init; }
    public string Text { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public CommentAuthorDto? Author { get; init; }
}

public record CommentAuthorDto(Guid Id, string Name, string? ProfilePicture);
