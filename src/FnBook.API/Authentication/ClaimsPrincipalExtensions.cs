using System.Security.Claims;
using FnBook.Application.Security;

namespace FnBook.API.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(FnBookClaims.UserId), out var id)
            ? id
            : throw new UnauthorizedAccessException("O access token não identifica o usuário.");

    public static Actor ToActor(this ClaimsPrincipal principal) =>
        new(principal.GetUserId(), principal.IsInRole(Roles.Admin));
}
