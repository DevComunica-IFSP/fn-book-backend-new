using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.DTOs;

public record LoginRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

public record AccessTokenDto(string Token, DateTime IssuedAtUtc, DateTime ExpiresAtUtc);

public record LoginResponseDto(
    string AccessToken,
    string TokenType,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    UserResponseDto User);

public record AuthenticatedUserDto(Guid Id, string Name, string Email, string UserType);
