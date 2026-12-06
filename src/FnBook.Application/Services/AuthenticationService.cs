using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Validation;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHashService _passwordHashService;
    private readonly IAccessTokenService _accessTokenService;
    private readonly ILoginThrottle _loginThrottle;

    // Hash usado quando o e-mail não existe, para que o tempo de resposta
    // não revele quais e-mails estão cadastrados.
    private static string? _dummyHash;

    public AuthenticationService(
        IUserRepository userRepository,
        IPasswordHashService passwordHashService,
        IAccessTokenService accessTokenService,
        ILoginThrottle loginThrottle)
    {
        _userRepository = userRepository;
        _passwordHashService = passwordHashService;
        _accessTokenService = accessTokenService;
        _loginThrottle = loginThrottle;
    }

    public async Task<LoginResult> LoginAsync(LoginRequestDto request, string? clientAddress)
    {
        ArgumentNullException.ThrowIfNull(request);

        var email = UserRules.NormalizeEmail(request.Email);
        if (email.Length == 0 || string.IsNullOrWhiteSpace(request.Password))
            return new LoginResult.InvalidCredentials();

        var throttleKey = $"{email}|{clientAddress}";
        if (_loginThrottle.GetLockout(throttleKey) is { } retryAfter)
            return new LoginResult.LockedOut(retryAfter);

        var user = await _userRepository.GetByEmailAsync(email);
        var hash = user?.PasswordHash ?? (_dummyHash ??= _passwordHashService.Hash(Guid.NewGuid().ToString()));
        var passwordMatches = _passwordHashService.Verify(hash, request.Password);

        if (user is null || !user.IsActive || !passwordMatches)
        {
            _loginThrottle.RegisterFailure(throttleKey);
            return new LoginResult.InvalidCredentials();
        }

        _loginThrottle.Reset(throttleKey);
        var token = _accessTokenService.CreateToken(user);

        return new LoginResult.Succeeded(new LoginResponseDto(
            token.Token,
            "Bearer",
            token.IssuedAtUtc,
            token.ExpiresAtUtc,
            user.ToResponseDto()));
    }
}
