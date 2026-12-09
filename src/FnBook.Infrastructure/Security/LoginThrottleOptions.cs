namespace FnBook.Infrastructure.Security;

public sealed class LoginThrottleOptions
{
    public const string SectionName = "Login";

    public int MaxFailedAttempts { get; set; } = 10;

    public int LockoutMinutes { get; set; } = 15;
}
