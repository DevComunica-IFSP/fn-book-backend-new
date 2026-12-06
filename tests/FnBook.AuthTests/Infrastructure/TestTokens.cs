using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace FnBook.AuthTests.Infrastructure;

/// <summary>
/// Forja tokens JWT para testar a validação da API (expirados, assinados com outra
/// chave, emissor errado, "alg: none" etc.).
/// </summary>
public static class TestTokens
{
    public sealed record Spec
    {
        public Guid UserId { get; init; } = Guid.NewGuid();
        public string Email { get; init; } = "forjado@fnbook.test";
        public string Name { get; init; } = "Token Forjado";
        public string? Role { get; init; } = "usuario";
        public string Issuer { get; init; } = FnBookApiFactory.Issuer;
        public string Audience { get; init; } = FnBookApiFactory.Audience;
        public string SigningKey { get; init; } = FnBookApiFactory.SigningKey;
        public string Algorithm { get; init; } = SecurityAlgorithms.HmacSha256;
        public DateTime? NotBefore { get; init; }
        public DateTime? Expires { get; init; } = DateTime.UtcNow.AddMinutes(10);
    }

    public static string Create(Spec spec)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, spec.UserId.ToString()),
            new("email", spec.Email),
            new("name", spec.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (spec.Role is not null)
            claims.Add(new Claim("role", spec.Role));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(spec.SigningKey)), spec.Algorithm);

        var now = DateTime.UtcNow;
        var notBefore = spec.NotBefore ?? (spec.Expires is { } exp && exp < now ? exp.AddMinutes(-30) : now);

        var handler = new JwtSecurityTokenHandler { SetDefaultTimesOnTokenCreation = false };
        var token = new JwtSecurityToken(
            issuer: spec.Issuer,
            audience: spec.Audience,
            claims: claims,
            notBefore: notBefore,
            expires: spec.Expires,
            signingCredentials: credentials);

        return handler.WriteToken(token);
    }

    /// <summary>Token sem assinatura ("alg": "none") — deve ser sempre recusado.</summary>
    public static string Unsigned(Spec spec)
    {
        var header = new { alg = "none", typ = "JWT" };
        var payload = new Dictionary<string, object>
        {
            ["sub"] = spec.UserId.ToString(),
            ["email"] = spec.Email,
            ["name"] = spec.Name,
            ["iss"] = spec.Issuer,
            ["aud"] = spec.Audience,
            ["nbf"] = DateTimeOffset.UtcNow.AddMinutes(-1).ToUnixTimeSeconds(),
            ["exp"] = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds()
        };
        return $"{Base64Url(JsonSerializer.SerializeToUtf8Bytes(header))}.{Base64Url(JsonSerializer.SerializeToUtf8Bytes(payload))}.";
    }

    /// <summary>Altera o payload de um token válido mantendo a assinatura original.</summary>
    public static string TamperPayload(string token, Action<Dictionary<string, JsonElement>> change)
    {
        var parts = token.Split('.');
        var payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Base64UrlDecode(parts[1]))!;
        change(payload);
        parts[1] = Base64Url(JsonSerializer.SerializeToUtf8Bytes(payload));
        return string.Join('.', parts);
    }

    /// <summary>Lê header e payload do JWT sem validar (o que qualquer um consegue fazer).</summary>
    public static (JsonElement Header, JsonElement Payload) Decode(string token)
    {
        var parts = token.Split('.');
        Assert.Equal(3, parts.Length);
        var header = JsonDocument.Parse(Base64UrlDecode(parts[0])).RootElement.Clone();
        var payload = JsonDocument.Parse(Base64UrlDecode(parts[1])).RootElement.Clone();
        return (header, payload);
    }

    public static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Base64UrlDecode(string value)
    {
        var s = value.Replace('-', '+').Replace('_', '/');
        s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
        return Convert.FromBase64String(s);
    }
}
