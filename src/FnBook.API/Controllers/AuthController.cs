using FnBook.API.Authentication;
using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FnBook.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var clientAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        switch (await _authenticationService.LoginAsync(request, clientAddress))
        {
            case LoginResult.Succeeded success:
                return Ok(success.Response);

            case LoginResult.LockedOut lockedOut:
                Response.Headers.RetryAfter = Math.Ceiling(lockedOut.RetryAfter.TotalSeconds).ToString("0");

                return StatusCode(StatusCodes.Status429TooManyRequests,
                    new { error = "Muitas tentativas de login. Tente novamente mais tarde" });

            default:
                return Unauthorized(new { error = "Email ou senha inválidos" });
        }
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(AuthenticatedUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult GetCurrentUser() => Ok(new AuthenticatedUserDto(
        User.GetUserId(),
        User.FindFirst(FnBookClaims.Name)?.Value ?? string.Empty,
        User.FindFirst(FnBookClaims.Email)?.Value ?? string.Empty,
        User.FindFirst(FnBookClaims.Role)?.Value ?? string.Empty));
}
