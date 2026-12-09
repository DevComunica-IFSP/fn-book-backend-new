# Comentários do código

O código em `src/` e `tests/` não tem comentários. As explicações ficam aqui, uma pasta por funcionalidade.

Cada pasta segue a mesma ordem:

1. **Fluxo**: as funções na ordem em que são chamadas, da requisição HTTP até a resposta.
2. **Dependências**: o que cada classe recebe por injeção e quem registra isso.
3. **Linha a linha**: o código de cada função, com a explicação de cada linha.
4. **Resultados**: cada resposta HTTP possível e o que a causa.

| Pasta | Assunto |
|---|---|
| [login](login/README.md) | `POST /api/Auth/login`, limite de tentativas, senha, JWT, `GET /api/Auth/me` |
| [permissoes-e-erros](permissoes-e-erros/README.md) | `Actor`, perfis, formato único de erro `{ "error": ... }`, admin pela configuração |
| [usuarios](usuarios/README.md) | Cadastro, edição de perfil, regras de e-mail e senha, foto como link, data de nascimento |
| [noticias](noticias/README.md) | Publicação, edição, verificação pelo admin, limite do título, visualizações e compartilhamentos |
| [comentarios-e-curtidas](comentarios-e-curtidas/README.md) | Comentários e respostas, curtidas, contagem de curtidas em lote |
| [notificacoes](notificacoes/README.md) | Notificações automáticas de resposta e curtida, marcar uma ou todas como lidas |
| [testes](testes/README.md) | O que cada suíte cobre e como rodar |

## Camadas

```
FnBook.API             Controllers: recebem HTTP, montam o Actor a partir do token, devolvem o status.
FnBook.Application     Services, DTOs, regras de validação, Actor e perfis. Não conhece EF nem HTTP.
FnBook.Domain          Entidades e interfaces dos repositórios.
FnBook.Infrastructure  EF Core (AppDbContext, migrations), repositórios, JWT, hash de senha, limite de login.
```

O controller nunca decide permissão sozinho. Ele chama `User.ToActor()` e passa o `Actor` ao serviço. O serviço lança exceção quando a regra falha, e o `ApiExceptionFilter` transforma a exceção no status HTTP.
