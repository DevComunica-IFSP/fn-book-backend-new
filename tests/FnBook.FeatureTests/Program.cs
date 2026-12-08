using System.IdentityModel.Tokens.Jwt;
using System.Text;
using FnBook.API.Authentication;
using FnBook.API.Controllers;
using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Domain.Entities;
using FnBook.Infrastructure;
using FnBook.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

const string signingKey = "FnBook-feature-tests-key-with-32-bytes-minimum";

var configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:DefaultConnection"] = "Data Source=:memory:",
        ["Jwt:Issuer"] = "FnBook.FeatureTests",
        ["Jwt:Audience"] = "FnBook.FeatureTests.Client",
        ["Jwt:SigningKey"] = signingKey,
        ["Jwt:ExpirationMinutes"] = "30"
    })
    .Build();

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();

var services = new ServiceCollection();
services.AddInfrastructure(configuration);
services.AddFnBookAuthentication(configuration);
services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));

using var provider = services.BuildServiceProvider(
    new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
using var scope = provider.CreateScope();
var serviceProvider = scope.ServiceProvider;
var db = serviceProvider.GetRequiredService<AppDbContext>();

await db.Database.MigrateAsync();

var assertions = 0;

void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);

    assertions++;
}

async Task Throws<TException>(Func<Task> action) where TException : Exception
{
    try
    {
        await action();
    }
    catch (TException)
    {
        assertions++;
        return;
    }

    throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
}

var userService = serviceProvider.GetRequiredService<IUserService>();
var user = await userService.CreateAsync(new CreateUserDto
{
    Name = "Feature Test User",
    Email = "feature.user@example.com",
    Password = "FeatureTestPassword!"
});

var authenticationService = serviceProvider.GetRequiredService<IAuthenticationService>();
var login = await authenticationService.LoginAsync(new LoginRequestDto
{
    Email = user.Email,
    Password = "FeatureTestPassword!"
}, "127.0.0.1");

Check(login is LoginResult.Succeeded, "A valid user must receive an access token.");
var loginResponse = ((LoginResult.Succeeded)login).Response;
Check(loginResponse.TokenType == "Bearer", "The token type must be Bearer.");
Check(loginResponse.User.Id == user.Id, "The login response must identify the authenticated user.");
Check(loginResponse.ExpiresAtUtc > loginResponse.IssuedAtUtc, "The token expiration must follow its issue time.");

var invalidPassword = await authenticationService.LoginAsync(new LoginRequestDto
{
    Email = user.Email,
    Password = "IncorrectPassword!"
}, "127.0.0.1");

Check(invalidPassword is LoginResult.InvalidCredentials, "An incorrect password must not receive a token.");

var unknownUser = await authenticationService.LoginAsync(new LoginRequestDto
{
    Email = "missing@example.com",
    Password = "FeatureTestPassword!"
}, "127.0.0.1");

Check(unknownUser is LoginResult.InvalidCredentials, "An unknown email must not receive a token.");

var emptyCredentials = await authenticationService.LoginAsync(new LoginRequestDto(), "127.0.0.1");
Check(emptyCredentials is LoginResult.InvalidCredentials, "Empty credentials must not receive a token.");

var inactiveUser = await userService.CreateAsync(new CreateUserDto
{
    Name = "Inactive User",
    Email = "inactive@example.com",
    Password = "FeatureTestPassword!"
});

var inactiveEntity = await db.Users.SingleAsync(entity => entity.Id == inactiveUser.Id);
inactiveEntity.IsActive = false;
await db.SaveChangesAsync();

var inactiveLogin = await authenticationService.LoginAsync(new LoginRequestDto
{
    Email = inactiveUser.Email,
    Password = "FeatureTestPassword!"
}, "127.0.0.1");

Check(inactiveLogin is LoginResult.InvalidCredentials, "An inactive user must not receive a token.");

var tokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = "FnBook.FeatureTests",
    ValidateAudience = true,
    ValidAudience = "FnBook.FeatureTests.Client",
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
    ValidateLifetime = true,
    RequireExpirationTime = true,
    RequireSignedTokens = true,
    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
    ClockSkew = TimeSpan.FromSeconds(30),
    NameClaimType = "name",
    RoleClaimType = "role"
};

var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
var principal = handler.ValidateToken(loginResponse.AccessToken, tokenValidationParameters, out var validatedToken);

Check(validatedToken is JwtSecurityToken jwt && jwt.Header.Alg == SecurityAlgorithms.HmacSha256,
    "The access token must use HMAC-SHA256.");
Check(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value == user.Id.ToString(),
    "The token subject must contain the user identifier.");
Check(principal.FindFirst("email")?.Value == user.Email,
    "The token must contain the user's email.");
Check(principal.FindFirst("role")?.Value == user.UserType,
    "The token must contain the user's type as a role claim.");

var authorizationOptions = serviceProvider.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
Check(authorizationOptions.FallbackPolicy is not null &&
    authorizationOptions.FallbackPolicy.Requirements.Count > 0,
    "The fallback authorization policy must protect API endpoints by default.");

var authController = new AuthController(authenticationService);
var controllerLogin = await authController.Login(new LoginRequestDto
{
    Email = user.Email,
    Password = "FeatureTestPassword!"
});
Check(controllerLogin is OkObjectResult, "The login endpoint must return 200 for valid credentials.");

var controllerInvalidLogin = await authController.Login(new LoginRequestDto
{
    Email = user.Email,
    Password = "WrongPassword!"
});
Check(controllerInvalidLogin is UnauthorizedObjectResult,
    "The login endpoint must return 401 for invalid credentials.");

authController.ControllerContext = new ControllerContext
{
    HttpContext = new DefaultHttpContext { User = principal }
};
Check(authController.GetCurrentUser() is OkObjectResult,
    "The authenticated identity endpoint must return the validated token claims.");

var wrongKeyParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = "FnBook.FeatureTests",
    ValidateAudience = true,
    ValidAudience = "FnBook.FeatureTests.Client",
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("another-key-that-is-also-long-enough")),
    ValidateLifetime = true,
    ClockSkew = TimeSpan.Zero
};

await Throws<SecurityTokenException>(() => Task.Run(() =>
    handler.ValidateToken(loginResponse.AccessToken, wrongKeyParameters, out _)));

var ufService = serviceProvider.GetRequiredService<IUfService>();
var uf = await ufService.CreateAsync(new CreateUfDto("sp", "São Paulo"));

Check(uf.Sigla == "SP", "UF acronyms must be normalized to uppercase.");
Check((await ufService.GetAllAsync()).Any(item => item.UfId == uf.UfId),
    "The UF must be available in the collection endpoint.");
Check((await ufService.GetByIdAsync(uf.UfId))?.Nome == "São Paulo",
    "The UF must be available by identifier.");

await Throws<InvalidOperationException>(() =>
    ufService.CreateAsync(new CreateUfDto("SP", "Duplicate State")));
await Throws<ArgumentException>(() =>
    ufService.CreateAsync(new CreateUfDto("S1", "Invalid State")));

var news = new News
{
    Id = Guid.NewGuid(),
    Title = "Feature Test News",
    Text = "News content used to validate the origin feature."
};

db.News.Add(news);
await db.SaveChangesAsync();

var originService = serviceProvider.GetRequiredService<INewsOriginService>();
var originDate = DateTime.UtcNow;
var origin = await originService.CreateAsync(
    new CreateNewsOriginDto(user.Id, news.Id, uf.UfId, originDate));

Check(origin.UserId == user.Id && origin.NewsId == news.Id && origin.UfId == uf.UfId,
    "An origin must retain its user, news and UF references.");
Check((await originService.GetByNewsIdAsync(news.Id)).Single().OrigemId == origin.OrigemId,
    "Origins must be filterable by news identifier.");
Check((await originService.GetByIdAsync(origin.OrigemId))?.OrigemId == origin.OrigemId,
    "An origin must be available by identifier.");

await Throws<ArgumentException>(() => originService.CreateAsync(
    new CreateNewsOriginDto(Guid.NewGuid(), news.Id, uf.UfId, originDate)));
await Throws<ArgumentException>(() => originService.CreateAsync(
    new CreateNewsOriginDto(user.Id, news.Id, uf.UfId, default)));
await Throws<InvalidOperationException>(() => ufService.DeleteAsync(uf.UfId));

var updatedOrigin = await originService.UpdateAsync(
    origin.OrigemId,
    new UpdateNewsOriginDto(user.Id, news.Id, uf.UfId, originDate.AddMinutes(5)));

Check(updatedOrigin?.Date == originDate.AddMinutes(5), "An origin must support updates.");
Check(await originService.DeleteAsync(origin.OrigemId), "An origin must support deletion.");
Check(!await originService.DeleteAsync(origin.OrigemId), "Deleting a missing origin must return false.");
Check(await ufService.DeleteAsync(uf.UfId), "A UF without origins must support deletion.");

Console.WriteLine($"Passed {assertions} feature assertions (authentication, JWT, UF and news origin).");
