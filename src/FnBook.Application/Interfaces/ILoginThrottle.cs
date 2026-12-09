namespace FnBook.Application.Interfaces;

public interface ILoginThrottle
{
    TimeSpan? GetLockout(string key);
    void RegisterFailure(string key);
    void Reset(string key);
}
