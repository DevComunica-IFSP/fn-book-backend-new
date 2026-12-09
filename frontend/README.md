# FN Book — site

Site React + Vite que consome a API deste repositório. Rotas da API em [`../API_ROUTES.md`](../API_ROUTES.md).
Como subir a API junto: [README da raiz](../README.md#lançar-o-app-api--site).

## Rodar

```bash
cp .env.example .env.local
npm install
npm run dev
```

Abre em `http://localhost:5173`. A API precisa estar rodando no endereço de `VITE_API_BASE_URL`
e liberar essa origem no CORS (o ambiente `Development` da API já libera).

## Variáveis (`.env.local`)

| Variável | Padrão | Uso |
| --- | --- | --- |
| `VITE_API_BASE_URL` | `http://localhost:5000` | Endereço da API, sem `/api`. |
| `VITE_CARTO_BASEMAPS_KEY` | vazio | Chave grátis dos mapas da CARTO (<https://www.carto.com/basemaps/apikey/>). Vazia: mapa do OpenStreetMap. |

Tudo que começa com `VITE_` vai para o navegador: não coloque segredos. O `.env.local` é ignorado
pelo Git. Depois de mudar o arquivo, reinicie o `npm run dev`.

## Scripts

| Comando | Quando |
| --- | --- |
| `npm install` | Primeira vez e quando o `package.json` mudar. |
| `npm run dev` | Desenvolver ou apresentar (recarrega ao salvar). |
| `npm run lint` | Antes de commitar. |
| `npm run build` | Gerar o site estático em `dist/` para publicar. |
| `npm run preview` | Conferir o `dist/` gerado pelo `build`. |

## Páginas

| Rota | Acesso | O que faz |
| --- | --- | --- |
| `/` | Público | Mapa, notícias mais vistas, carrossel e detalhe da notícia (comentários, curtidas, compartilhar). |
| `/login`, `/register` | Público | Entrar e criar conta (foto por link e data de nascimento opcionais). |
| `/profile` | Logado | Editar dados, publicar notícias e ver notificações (marcar uma ou todas como lidas). |
| `/admin-area` | Admin | Notícias (verificar como verdadeira ou falsa), categorias, UFs, origens, fontes, usuários e denúncias. |
| `/about` | Público | Sobre o projeto. |

## Como funciona

- `src/services/api.js` é o único cliente da API: envia o token, lê o erro `{ "error": ... }` e trata `204`.
- A sessão (token e validade) fica no `sessionStorage` da aba. Ao abrir o site, `src/auth/AuthContext.jsx`
  confere o token em `GET /api/Auth/me`; um `401` encerra a sessão.
- A API é quem decide permissões; o site só esconde botões e mostra o erro que a API devolver.
- Visualização e compartilhamento só são registrados com login (a API conta um por usuário).
  Sem login, a notícia abre e o WhatsApp também, mas nada é contado.
- Compartilhar abre o WhatsApp com título, resultado da verificação e o endereço do site
  (`window.location.origin`): rodando local, o link é `localhost`.
- Os pontos do mapa são ilustrativos e estão fixos em `src/components/MapWithClusters`.
