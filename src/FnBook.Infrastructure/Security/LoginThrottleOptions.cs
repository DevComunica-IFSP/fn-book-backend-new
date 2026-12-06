namespace FnBook.Infrastructure.Security;

public sealed class LoginThrottleOptions
{
    public const string SectionName = "Login";

    public int MaxFailedAttempts { get; set; } = 10;

    /// <summary>Janela de contagem e duração do bloqueio.</summary>
    public int LockoutMinutes { get; set; } = 15;
}
