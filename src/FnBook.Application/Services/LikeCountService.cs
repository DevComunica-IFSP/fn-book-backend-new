using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class LikeCountService(INewsLikeRepository newsLikes, ICommentLikeRepository commentLikes) : ILikeCountService
{
    public const int MaxIds = 150;

    public async Task<LikeCountsDto> GetAsync(IReadOnlyList<Guid> newsIds, IReadOnlyList<Guid> commentIds)
    {
        if (newsIds.Count + commentIds.Count > MaxIds)
            throw new ArgumentException($"Envie no máximo {MaxIds} IDs por consulta.");

        var news = newsIds.Count == 0 ? [] : await newsLikes.CountByNewsIdsAsync(newsIds.Distinct().ToArray());
        var comments = commentIds.Count == 0 ? [] : await commentLikes.CountByCommentIdsAsync(commentIds.Distinct().ToArray());

        return new LikeCountsDto
        {
            NewsCounts = newsIds.Select(id => news.GetValueOrDefault(id)).ToArray(),
            CommentCounts = commentIds.Select(id => comments.GetValueOrDefault(id)).ToArray()
        };
    }
}
