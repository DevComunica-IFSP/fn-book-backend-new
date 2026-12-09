using FnBook.Application.Security;
using FnBook.Application.Validation;
using FnBook.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FnBook.Infrastructure.Security;

public static class AdminBootstrapper
{
    public const string SectionName = "Admin:Emails";

    public static async Task<int> PromoteConfiguredAdminsAsync(
        AppDbContext db,
        IEnumerable<string?> configuredEmails,
        CancellationToken cancellationToken = default)
    {
        var emails = configuredEmails
            .Select(UserRules.NormalizeEmail)
            .Where(e => e.Length > 0)
            .Distinct()
            .ToList();

        if (emails.Count == 0)
            return 0;

        var now = DateTime.UtcNow;
        return await db.Users
            .Where(u => emails.Contains(u.Email) && u.UserType != Roles.Admin)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.UserType, Roles.Admin)
                .SetProperty(u => u.UpdatedAt, now), cancellationToken);
    }
}
