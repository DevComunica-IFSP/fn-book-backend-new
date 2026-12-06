using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class NewsLikeService : INewsLikeService
{
    private readonly INewsLikeRepository _newsLikeRepository;

    public NewsLikeService(INewsLikeRepository newsLikeRepository)
    {
        _newsLikeRepository = newsLikeRepository;
    }

    public async Task<IEnumerable<NewsLikeResponseDto>> GetByNewsIdAsync(Guid newsId)
    {
        var likes = await _newsLikeRepository.GetByNewsIdAsync(newsId);
        return likes.Select(l => l.ToResponseDto());
    }

    public async Task<NewsLikeResponseDto?> CreateAsync(CreateNewsLikeDto dto, Actor actor)
    {
        if (await _newsLikeRepository.ExistsAsync(actor.UserId, dto.NewsId))
            return null;

        var created = await _newsLikeRepository.CreateAsync(dto.ToEntity(actor.UserId));
        return created.ToResponseDto();
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid newsId, Actor actor)
    {
        actor.EnsureIsOwner(userId);
        return await _newsLikeRepository.DeleteAsync(userId, newsId);
    }
}
