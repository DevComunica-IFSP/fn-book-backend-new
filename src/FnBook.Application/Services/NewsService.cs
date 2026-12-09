using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Application.Validation;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class NewsService : INewsService
{
    private readonly INewsRepository _newsRepository;

    public NewsService(INewsRepository newsRepository)
    {
        _newsRepository = newsRepository;
    }

    public async Task<IEnumerable<NewsResponseDto>> GetAllAsync()
    {
        var news = await _newsRepository.GetAllAsync();
        return news.Select(n => n.ToResponseDto());
    }

    public async Task<NewsResponseDto?> GetByIdAsync(Guid id)
    {
        var news = await _newsRepository.GetByIdAsync(id);
        return news?.ToResponseDto();
    }

    public async Task<NewsResponseDto> CreateAsync(CreateNewsDto dto, Actor actor)
    {
        DtoValidator.Validate(dto);
        var created = await _newsRepository.CreateAsync(dto.ToEntity(actor.UserId));
        return created.ToResponseDto();
    }

    public async Task<NewsResponseDto?> UpdateAsync(Guid id, UpdateNewsDto dto, Actor actor)
    {
        DtoValidator.Validate(dto);
        var news = await _newsRepository.GetByIdAsync(id);
        if (news is null)
            return null;

        actor.EnsureCanManage(news.CreatedBy);

        if (news.Title != dto.Title || news.Text != dto.Text)
            news.ClearVerification();

        news.ApplyUpdate(dto);
        var updated = await _newsRepository.UpdateAsync(news);
        return updated.ToResponseDto();
    }

    public async Task<NewsResponseDto?> VerifyAsync(Guid id, VerifyNewsDto dto, Actor actor)
    {
        if (!actor.IsAdmin)
            throw new ForbiddenAccessException();

        DtoValidator.Validate(dto);
        var news = await _newsRepository.GetByIdAsync(id);
        if (news is null)
            return null;

        news.Verify(dto.FinalTruth!.Value, actor.UserId, DateTime.UtcNow);
        var updated = await _newsRepository.UpdateAsync(news);
        return updated.ToResponseDto();
    }

    public Task<int?> RegisterViewAsync(Guid id, Actor actor) => _newsRepository.RegisterViewAsync(id, actor.UserId);

    public Task<int?> RegisterShareAsync(Guid id, Actor actor) => _newsRepository.RegisterShareAsync(id, actor.UserId);

    public async Task<bool> DeleteAsync(Guid id, Actor actor)
    {
        var news = await _newsRepository.GetByIdAsync(id);
        if (news is null)
            return false;

        actor.EnsureCanManage(news.CreatedBy);
        return await _newsRepository.DeleteAsync(id);
    }
}
