using System.Buffers.Binary;
using FnBook.Infrastructure.Security;

namespace FnBook.AuthTests.Password;

/// <summary>Testes de unidade do PasswordHashService (PBKDF2 / Identity V3).</summary>
[Trait("Area", "Senha")]
public class PasswordHashServiceTests
{
    private readonly PasswordHashService _service = new();

    [Fact]
    public void Hash_nao_contem_a_senha_original()
    {
        var hash = _service.Hash("Senha-Forte#2026");

        Assert.NotEqual("Senha-Forte#2026", hash);
        Assert.DoesNotContain("Senha-Forte#2026", hash);
    }

    [Fact]
    public void Mesma_senha_gera_hashes_diferentes_por_causa_do_salt()
    {
        var first = _service.Hash("Senha-Forte#2026");
        var second = _service.Hash("Senha-Forte#2026");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Formato_e_Identity_V3_com_210000_iteracoes_e_salt_de_16_bytes()
    {
        var bytes = Convert.FromBase64String(_service.Hash("Senha-Forte#2026"));

        // Layout V3: [0x01][PRF:4][iterações:4][tamanho do salt:4][salt][subkey]
        Assert.Equal(0x01, bytes[0]);
        Assert.Equal(210_000u, BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(5, 4)));
        Assert.True(BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(9, 4)) >= 16);
    }

    [Fact]
    public void Verify_aceita_a_senha_correta()
    {
        var hash = _service.Hash("Senha-Forte#2026");

        Assert.True(_service.Verify(hash, "Senha-Forte#2026"));
    }

    [Theory]
    [InlineData("senha-forte#2026")]
    [InlineData("Senha-Forte#2026 ")]
    [InlineData("Senha-Forte")]
    [InlineData("")]
    public void Verify_recusa_senha_diferente(string attempt)
    {
        var hash = _service.Hash("Senha-Forte#2026");

        Assert.False(_service.Verify(hash, attempt));
    }

    [Theory]
    [InlineData("")]
    [InlineData("nao-e-base64!!")]
    [InlineData("U2VuaGFBbnRpZ2E=")] // Base64 de senha antiga em texto puro
    public void Verify_retorna_false_para_hash_invalido_sem_lancar_excecao(string hash)
    {
        var exception = Record.Exception(() => Assert.False(_service.Verify(hash, "qualquer")));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Hash_recusa_senha_vazia(string password)
    {
        Assert.ThrowsAny<ArgumentException>(() => _service.Hash(password));
    }
}
