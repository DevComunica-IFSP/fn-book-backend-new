using System.Linq.Expressions;
using FnBook.Domain.Entities;
using FnBook.Domain.Interfaces;
using FnBook.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FnBook.Infrastructure.Repositories;

public class NewsRepository : INewsRepository
{
    private readonly AppDbContext _context;

    public NewsRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<News>> GetAllAsync()
    {
        return await _context.News.AsNoTracking().ToListAsync();
    }

    public async Task<News?> GetByIdAsync(Guid id)
    {
        return await _context.News.FindAsync(id);
    }

    public async Task<News> CreateAsync(News news)
    {
        _context.News.Add(news);
        await _context.SaveChangesAsync();
        return news;
    }

    public async Task<News> UpdateAsync(News news)
    {
        _context.News.Update(news);
        await _context.SaveChangesAsync();
        return news;
    }

    public Task<int?> RegisterViewAsync(Guid newsId, Guid userId) =>
        RegisterOnceAsync(newsId, userId, NewsInteractionTypes.View, n => n.Views);

    public Task<int?> RegisterShareAsync(Guid newsId, Guid userId) =>
        RegisterOnceAsync(newsId, userId, NewsInteractionTypes.Share, n => n.Shares);

    private async Task<int?> RegisterOnceAsync(Guid newsId, Guid userId, string type, Expression<Func<News, int>> counter)
    {
        var news = _context.News.Where(n => n.Id == newsId);
        if (!await news.AnyAsync())
            return null;

        if (await TryAddInteractionAsync(new NewsInteraction { UserId = userId, NewsId = newsId, Type = type, Date = DateTime.UtcNow }))
        {
            var incremented = Expression.Lambda<Func<News, int>>(
                Expression.Add(counter.Body, Expression.Constant(1)), counter.Parameters);
            await news.ExecuteUpdateAsync(set => set.SetProperty(counter, incremented));
        }

        return await news.Select(counter).SingleAsync();
    }

    private async Task<bool> TryAddInteractionAsync(NewsInteraction interaction)
    {
        if (await _context.NewsInteractions.AnyAsync(i =>
                i.UserId == interaction.UserId && i.NewsId == interaction.NewsId && i.Type == interaction.Type))
            return false;

        _context.NewsInteractions.Add(interaction);
        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            _context.Entry(interaction).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var news = await _context.News.FindAsync(id);
        if (news is null)
            return false;

        _context.News.Remove(news);
        await _context.SaveChangesAsync();
        return true;
    }
}
