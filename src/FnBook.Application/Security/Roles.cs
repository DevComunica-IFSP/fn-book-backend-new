namespace FnBook.Application.Security;

public static class Roles
{
    public const string User = "usuario";

    public const string Admin = "admin";

    public static readonly IReadOnlyCollection<string> All = [User, Admin];

    public static bool IsValid(string? role) => role is not null && All.Contains(role);
}
