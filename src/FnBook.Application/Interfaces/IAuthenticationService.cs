using FnBook.Application.DTOs;

namespace FnBook.Application.Interfaces;

public interface IAuthenticationService
{
    Task<LoginResult> LoginAsync(LoginRequestDto request, string? clientAddress);
}
