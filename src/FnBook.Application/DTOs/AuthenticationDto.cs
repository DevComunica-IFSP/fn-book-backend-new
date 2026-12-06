using System.ComponentModel.DataAnnotations;
using FnBook.Application.Validation;

namespace FnBook.Application.DTOs;

public record LoginRequestDto
{
    [UserEmail]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(UserRules.PasswordMaxLength)]
    public string Password { get; init; } = string.Empty;
}

public record AccessTokenDto(string Token, DateTime IssuedAtUtc, DateTime ExpiresAtUtc);

public record LoginResponseDto(
    string AccessToken,
    string TokenType,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    UserResponseDto User);

public abstract record LoginResult
{
    private LoginResult() { }

    public sealed record Succeeded(LoginResponseDto Response) : LoginResult;

    /// <summary>E-mail inexistente, senha errada ou conta inativa: sempre a mesma resposta.</summary>
    public sealed record InvalidCredentials : LoginResult;

    public sealed record LockedOut(TimeSpan RetryAfter) : LoginResult;
}

public record AuthenticatedUserDto(Guid Id, string Name, string Email, string UserType);
