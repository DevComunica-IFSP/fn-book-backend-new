using FnBook.Application.Security;
using FnBook.Application.Validation;
using FnBook.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FnBook.Infrastructure.Security;

/// <summary>
/// Promove a admin as contas cujos e-mails estão em "Admin:Emails".
/// Roda na inicialização da API: a conta precisa existir antes (cadastre-a e reinicie a API).
/// Remover um e-mail da lista não rebaixa a conta; use PUT /api/Users/{id}/role.
/// </summary>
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
