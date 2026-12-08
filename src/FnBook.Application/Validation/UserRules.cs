namespace FnBook.Application.Validation;

public static class UserRules
{
    public const int NameMaxLength = 200;
    public const int EmailMaxLength = 255;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int ProfilePictureMaxLength = 500;

    /// <summary>
    /// Forma canônica do e-mail: sem espaços nas pontas e em minúsculas.
    /// Todo e-mail é normalizado antes de ser gravado ou consultado.
    /// </summary>
    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}
