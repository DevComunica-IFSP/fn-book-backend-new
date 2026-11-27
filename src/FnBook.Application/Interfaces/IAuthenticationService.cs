using FnBook.Application.DTOs;

namespace FnBook.Application.Interfaces;

public interface IAuthenticationService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
}
