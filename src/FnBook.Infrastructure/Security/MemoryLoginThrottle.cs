using FnBook.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FnBook.Infrastructure.Security;

/// <summary>
/// Conta senhas erradas por chave (e-mail + IP) em memória. Ao atingir o limite, bloqueia
/// a chave até o fim da janela. É suficiente para uma única instância da API; com várias
/// instâncias, troque por um armazenamento distribuído.
/// </summary>
public sealed class MemoryLoginThrottle : ILoginThrottle
{
    private sealed class Counter
    {
        public int Failures;
        public DateTimeOffset WindowEndsAt;
    }

    private readonly IMemoryCache _cache;
    private readonly TimeProvider _clock;
    private readonly LoginThrottleOptions _options;
    private readonly Lock _gate = new();

    public MemoryLoginThrottle(IMemoryCache cache, TimeProvider clock, IOptions<LoginThrottleOptions> options)
    {
        _cache = cache;
        _clock = clock;
        _options = options.Value;
    }

    private static string CacheKey(string key) => $"login-throttle:{key}";

    public TimeSpan? GetLockout(string key)
    {
        if (!_cache.TryGetValue(CacheKey(key), out Counter? counter) || counter is null)
            return null;

        lock (_gate)
        {
            var remaining = counter.WindowEndsAt - _clock.GetUtcNow();
            return counter.Failures >= _options.MaxFailedAttempts && remaining > TimeSpan.Zero ? remaining : null;
        }
    }

    public void RegisterFailure(string key)
    {
        var now = _clock.GetUtcNow();
        var window = TimeSpan.FromMinutes(_options.LockoutMinutes);

        lock (_gate)
        {
            if (!_cache.TryGetValue(CacheKey(key), out Counter? counter) || counter is null || counter.WindowEndsAt <= now)
                counter = new Counter();

            counter.Failures++;
            counter.WindowEndsAt = now + window;
            _cache.Set(CacheKey(key), counter, counter.WindowEndsAt);
        }
    }

    public void Reset(string key) => _cache.Remove(CacheKey(key));
}
