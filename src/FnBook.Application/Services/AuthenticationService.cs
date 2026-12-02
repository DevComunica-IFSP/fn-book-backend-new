using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHashService _passwordHashService;
    private readonly IAccessTokenService _accessTokenService;

    public AuthenticationService(
        IUserRepository userRepository,
        IPasswordHashService passwordHashService,
        IAccessTokenService accessTokenService)
    {
        _userRepository = userRepository;
        _passwordHashService = passwordHashService;
        _accessTokenService = accessTokenService;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return null;

        var user = await _userRepository.GetByEmailAsync(request.Email);

        if (user is null || !user.IsActive)
            return null;

        if (!_passwordHashService.Verify(user.PasswordHash, request.Password))
            return null;

        var token = _accessTokenService.CreateToken(user);

        return new LoginResponseDto(
            token.Token,
            "Bearer",
            token.IssuedAtUtc,
            token.ExpiresAtUtc,
            user.ToResponseDto());
    }
}
