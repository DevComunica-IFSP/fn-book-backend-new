namespace FnBook.Application.DTOs;

public record LikeCountsDto
{
    public int[] NewsCounts { get; init; } = [];
    public int[] CommentCounts { get; init; } = [];
}
