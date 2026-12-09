namespace FnBook.Application.Validation;

public static class UserRules
{
    public const int NameMaxLength = 200;
    public const int EmailMaxLength = 255;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int ProfilePictureMaxLength = 500;

    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}
