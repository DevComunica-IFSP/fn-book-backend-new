namespace FnBook.Application.Interfaces;

public interface ILoginThrottle
{
    /// <summary>Tempo restante de bloqueio, ou null se a chave pode tentar.</summary>
    TimeSpan? GetLockout(string key);
    void RegisterFailure(string key);
    void Reset(string key);
}
