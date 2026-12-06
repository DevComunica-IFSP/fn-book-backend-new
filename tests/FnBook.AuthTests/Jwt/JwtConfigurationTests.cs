using FnBook.AuthTests.Infrastructure;
using FnBook.Infrastructure.Security;

namespace FnBook.AuthTests.Jwt;

/// <summary>Regras de configuração do JWT (JwtOptions) e falha segura na inicialização.</summary>
[Trait("Area", "JWT")]
public class JwtOptionsTests
{
    private static JwtOptions Valid() => new()
    {
        Issuer = "FnBook.API",
        Audience = "FnBook.Client",
        SigningKey = new string('k', 32),
        ExpirationMinutes = 30
    };

    [Fact]
    public void Configuracao_valida_nao_lanca_excecao()
    {
        var exception = Record.Exception(() => Valid().Validate());

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("curta-demais")]
    [InlineData("0123456789012345678901234567890")] // 31 bytes
    public void Chave_ausente_ou_menor_que_32_bytes_e_recusada(string key)
    {
        var options = Valid();
        options.SigningKey = key;

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1441)]
    public void Expiracao_fora_de_1_a_1440_minutos_e_recusada(int minutes)
    {
        var options = Valid();
        options.ExpirationMinutes = minutes;

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Emissor_vazio_e_recusado()
    {
        var options = Valid();
        options.Issuer = " ";

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Audiencia_vazia_e_recusada()
    {
        var options = Valid();
        options.Audience = "";

        Assert.Throws<InvalidOperationException>(options.Validate);
    }
}

/// <summary>A API não pode subir emitindo tokens fracos.</summary>
[Trait("Area", "JWT")]
public class JwtStartupTests
{
    private sealed class FactoryWithSettings(IDictionary<string, string?> overrides) : FnBookApiFactory
    {
        protected override IDictionary<string, string?> Settings
        {
            get
            {
                var settings = base.Settings;
                foreach (var (key, value) in overrides)
                    settings[key] = value;
                return settings;
            }
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("chave-curta")]
    public void API_nao_inicia_sem_chave_de_assinatura_forte(string key)
    {
        using var factory = new FactoryWithSettings(new Dictionary<string, string?> { ["Jwt:SigningKey"] = key });

        var exception = Record.Exception(() => factory.CreateClient());

        Assert.NotNull(exception);
        Assert.Contains("SigningKey", Flatten(exception!));
    }

    [Fact]
    public void API_nao_inicia_sem_origem_de_CORS_configurada()
    {
        using var factory = new FactoryWithSettings(new Dictionary<string, string?> { ["Cors:Origins:0"] = "" });

        var exception = Record.Exception(() => factory.CreateClient());

        Assert.NotNull(exception);
        Assert.Contains("CORS", Flatten(exception!));
    }

    private static string Flatten(Exception exception)
    {
        var messages = new List<string>();
        for (var e = exception; e is not null; e = e.InnerException)
            messages.Add(e.Message);
        return string.Join(" | ", messages);
    }
}
