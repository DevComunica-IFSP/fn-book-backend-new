#!/usr/bin/env python3
"""Gera seed_fnbook.sql: dataset de notícias falsas (desmentidas) e boatos sem conclusão.

Uso: python3 -I tools/seed-dataset/gerar_seed.py
Saída: tools/seed-dataset/seed_fnbook.sql (sobrescreve).

IDs são determinísticos (uuid5), então o SQL é idempotente (INSERT OR IGNORE).
A senha de todos os usuários seed fica em README.md desta pasta.
"""
import base64
import hashlib
import os
import uuid
from pathlib import Path

NS = uuid.UUID("6f1c2a52-6a39-4d0e-9a51-0f6b7a0c5e11")
SEED_PASSWORD = "FnBook@Seed2026"
OUT = Path(__file__).with_name("seed_fnbook.sql")


def gid(*parts: str) -> str:
    return str(uuid.uuid5(NS, "/".join(parts))).upper()


def q(v) -> str:
    if v is None:
        return "NULL"
    if isinstance(v, bool):
        return "1" if v else "0"
    if isinstance(v, int):
        return str(v)
    return "'" + str(v).replace("'", "''") + "'"


def identity_v3_hash(password: str, salt: bytes) -> str:
    """Formato ASP.NET Core Identity V3 (HMACSHA512, 210000 iterações) — igual ao PasswordHashService."""
    iters = 210_000
    subkey = hashlib.pbkdf2_hmac("sha512", password.encode(), salt, iters, 32)
    blob = (bytes([0x01]) + (2).to_bytes(4, "big") + iters.to_bytes(4, "big")
            + len(salt).to_bytes(4, "big") + salt + subkey)
    return base64.b64encode(blob).decode()


# ---------------------------------------------------------------- UFs
UFS = [("AC", "Acre"), ("AL", "Alagoas"), ("AP", "Amapá"), ("AM", "Amazonas"), ("BA", "Bahia"),
       ("CE", "Ceará"), ("DF", "Distrito Federal"), ("ES", "Espírito Santo"), ("GO", "Goiás"),
       ("MA", "Maranhão"), ("MT", "Mato Grosso"), ("MS", "Mato Grosso do Sul"), ("MG", "Minas Gerais"),
       ("PA", "Pará"), ("PB", "Paraíba"), ("PR", "Paraná"), ("PE", "Pernambuco"), ("PI", "Piauí"),
       ("RJ", "Rio de Janeiro"), ("RN", "Rio Grande do Norte"), ("RS", "Rio Grande do Sul"),
       ("RO", "Rondônia"), ("RR", "Roraima"), ("SC", "Santa Catarina"), ("SP", "São Paulo"),
       ("SE", "Sergipe"), ("TO", "Tocantins")]
UF = {s: gid("uf", s) for s, _ in UFS}

# ---------------------------------------------------------------- Categorias
CATS = ["Saúde", "Ciência e Espaço", "Animais e Natureza", "Tecnologia", "Celebridades",
        "Economia", "Segurança Pública", "Mistérios e Fenômenos"]
CAT = {c: gid("cat", c) for c in CATS}

# ---------------------------------------------------------------- Usuários
# (chave, nome, email, tipo, uf, nascimento, score, cadastro)
USERS = [
    ("admin", "Equipe de Verificação FN Book", "verificacao@fnbook.test", "admin", "SP", "1990-05-14", 120, "2026-01-10 09:00:00"),
    ("ana", "Ana Beatriz Moreira", "ana.moreira@fnbook.test", "usuario", "SP", "1998-03-22", 45, "2026-02-03 18:21:00"),
    ("joao", "João Pedro Albuquerque", "joao.albuquerque@fnbook.test", "usuario", "PE", "2001-11-08", 30, "2026-02-17 12:05:00"),
    ("carla", "Carla Nogueira Santos", "carla.santos@fnbook.test", "usuario", "RJ", "1985-07-30", 52, "2026-03-01 08:44:00"),
    ("rafael", "Rafael Tomazini", "rafael.tomazini@fnbook.test", "usuario", "PR", "1995-01-19", 18, "2026-03-28 21:10:00"),
    ("lucia", "Lúcia Ferreira Prado", "lucia.prado@fnbook.test", "usuario", "PA", "1972-09-03", 25, "2026-04-15 10:32:00"),
    ("marcos", "Marcos Vinícius Leal", "marcos.leal@fnbook.test", "usuario", "MG", "2003-06-11", 9, "2026-05-20 16:48:00"),
    ("bianca", "Bianca Kuhn", "bianca.kuhn@fnbook.test", "usuario", "RS", "1993-12-25", 14, "2026-06-09 07:55:00"),
]
USR = {u[0]: gid("user", u[0]) for u in USERS}

# ---------------------------------------------------------------- Notícias
# verdict: False = desmentida; None = sem conclusão.
# Campos: chave, categoria, titulo, texto (paráfrase do que circulou), verdict, justificativa,
#         fontes [(url, resumo)], relator, uf_origem, data_origem, data_verificacao
NEWS = [
    # ---------------- DESMENTIDAS ----------------
    dict(k="ras", cat="Animais e Natureza",
         titulo="Chuva de rãs assusta moradores de cidade do interior do Brasil",
         texto="Vídeo compartilhado nas redes mostra centenas de rãs caindo do céu durante um temporal numa cidade do interior. "
               "Segundo a legenda, moradores ficaram assustados e o fenômeno teria se repetido por vários minutos.",
         verdict=False,
         just="O vídeo foi gerado por inteligência artificial: apresenta distorções visuais e áudio incompatível com a cena. "
              "Não há reportagem nem registro oficial do fenômeno no país. Chuvas de animais são possíveis, mas raríssimas.",
         fontes=[("https://www.boatos.org/brasil/chuva-de-ras-sapos-em-cidade-do-interior-do-brasil-e-real.html",
                  "Boatos.org (18/10/2025): vídeo de 'chuva de rãs' no Brasil é falso e foi criado com IA.")],
         rel="marcos", uf="MG", d="2025-10-16 20:14:00", dv="2025-10-18 11:00:00"),
    dict(k="surakav", cat="Animais e Natureza",
         titulo="Pássaro Surakav muda de cor a cada segundo e levou 19 dias para ser filmado",
         texto="Corrente afirma que o raro pássaro 'Surakav' muda de cor a cada segundo e que 62 fotógrafos precisaram de 19 dias "
               "para conseguir filmá-lo. O vídeo mostra a ave mudando de tons de verde para rosa.",
         verdict=False,
         just="Não existe espécie chamada Surakav. A ave do vídeo é um beija-flor-de-anna, cuja plumagem iridescente cria uma ilusão "
              "de ótica conforme o ângulo da luz. O vídeo é um plano-sequência comum, não uma montagem de fotos.",
         fontes=[("https://www.boatos.org/mundo/passaro-surakav-muda-de-cor-cada-segundo-19-dias-filmado.html",
                  "Boatos.org (29/02/2020): pássaro 'Surakav' não existe; é um beija-flor com plumagem iridescente.")],
         rel="lucia", uf="PA", d="2026-05-02 09:40:00", dv="2026-05-03 10:15:00"),
    dict(k="gafanhotos", cat="Animais e Natureza",
         titulo="Invasão de gafanhotos cobre as ruas de Paris",
         texto="Vídeo mostra ruas, carros e fachadas de Paris completamente tomados por gafanhotos. Publicações dizem que a praga "
               "chegou à capital francesa e que as autoridades não conseguem contê-la.",
         verdict=False,
         just="O próprio criador marcou o conteúdo como gerado por IA. A placa do carro tem caracteres distorcidos, típico de "
              "imagens sintéticas, e não há registro confiável de infestação em Paris.",
         fontes=[("https://www.boatos.org/mundo/video-mostra-uma-invasao-de-gafanhotos-que-cobriu-as-ruas-de-paris.html",
                  "Boatos.org (19/11/2026): vídeo de Paris coberta por gafanhotos foi criado com IA.")],
         rel="bianca", uf="RS", d="2026-11-18 13:02:00", dv="2026-11-19 17:30:00"),
    dict(k="ursos", cat="Animais e Natureza",
         titulo="Ursos formam cerco sem precedentes e bloqueiam entradas de Yellowstone",
         texto="Postagem afirma que centenas de ursos se reuniram e bloquearam as entradas do Parque Nacional de Yellowstone, "
               "nos EUA, num comportamento nunca visto. A imagem mostra ursos enfileirados diante de um portão.",
         verdict=False,
         just="O texto nasceu de uma página satírica no Facebook e foi compartilhado fora de contexto. A imagem que acompanha "
              "o post foi gerada por inteligência artificial.",
         fontes=[("https://www.boatos.org/mundo/ursos-formam-um-cerco-sem-precedentes-no-parque-de-yellowstone.html",
                  "Boatos.org (31/03/2025): história de cerco de ursos em Yellowstone é sátira; imagem é de IA.")],
         rel="ana", uf="SP", d="2026-04-02 19:25:00", dv="2026-04-03 09:00:00"),
    dict(k="pterodactilo", cat="Mistérios e Fenômenos",
         titulo="Pterodáctilo é flagrado sobrevoando Ciudad Juárez, no México",
         texto="Vídeos gravados por moradores mostrariam um pterodáctilo voando sobre Ciudad Juárez em outubro e novembro. "
               "As postagens falam em 'criatura pré-histórica' e pedem que as pessoas fiquem em casa à noite.",
         verdict=False,
         just="As silhuetas dos vídeos não podem ser identificadas. A Defesa Civil local disse que as gravações não confirmam "
              "avistamento algum e as tratou como entretenimento digital. Pterossauros foram extintos há cerca de 66 milhões de anos.",
         fontes=[("https://www.boatos.org/ciencia/pterodactilo-foi-flagrado-sobrevoando-ciudad-juarez-no-mexico.html",
                  "Boatos.org (17/11/2026): é falso que pterodáctilo tenha sido flagrado em Ciudad Juárez.")],
         rel="rafael", uf="PR", d="2026-11-15 22:47:00", dv="2026-11-17 14:20:00"),
    dict(k="dengue", cat="Saúde",
         titulo="Suco de inhame, maçã e laranja aumenta plaquetas e cura a dengue",
         texto="Mensagem de WhatsApp ensina receita de suco de inhame com maçã e laranja que, segundo o texto, faz as plaquetas "
               "subirem rapidamente e cura a dengue em poucos dias, sem necessidade de ir ao médico.",
         verdict=False,
         just="Não há evidência científica de que o suco aumente plaquetas ou cure a dengue, e não existe remédio específico contra "
              "a doença: o tratamento é hidratação, repouso e acompanhamento. Especialistas alertam que dispensar o médico é perigoso.",
         fontes=[("https://www.aosfatos.org/noticias/nao-ha-evidencias-suco-de-inhame-maca-laranja-plaquetas-cura-dengue/",
                  "Aos Fatos (11/03/2024): não há evidências de que o suco aumente plaquetas ou cure a dengue.")],
         rel="joao", uf="PE", d="2026-03-05 07:12:00", dv="2026-03-06 10:40:00"),
    dict(k="abacaxi", cat="Saúde",
         titulo="Água quente com abacaxi cura o câncer, diz professor de Pequim",
         texto="Corrente atribuída a um professor de Pequim afirma que beber água quente com fatias de abacaxi todos os dias "
               "elimina células cancerígenas e cura o câncer.",
         verdict=False,
         just="O pesquisador citado não trabalha na instituição mencionada e não há estudos sobre o método. Pesquisas sobre a "
              "bromelina do abacaxi são preliminares, e o câncer não tem cura única baseada em alimentos (Inca).",
         fontes=[("https://www.aosfatos.org/noticias/e-falso-que-agua-quente-com-abacaxi-cura-o-cancer/",
                  "Aos Fatos (02/10/2019): é falso que água quente com abacaxi cura o câncer.")],
         rel="carla", uf="RJ", d="2026-02-20 15:30:00", dv="2026-02-21 09:10:00"),
    dict(k="boldo", cat="Saúde",
         titulo="Chá de boldo acaba com sintomas da Covid-19 em três horas",
         texto="Áudio e texto compartilhados em grupos dizem que tomar chá de folhas de boldo elimina os sintomas da Covid-19 "
               "em três horas e cura a infecção.",
         verdict=False,
         just="Não há estudo que comprove o efeito; OMS e Ministério da Saúde afirmam que nenhum chá é eficaz contra o coronavírus. "
              "Pesquisador da Unicamp explicou que o boldo não tem componente antiviral conhecido.",
         fontes=[("https://www.aosfatos.org/noticias/cha-de-boldo-nao-combate-sintomas-nem-cura-covid-19/",
                  "Aos Fatos (14/05/2020): chá de boldo não combate sintomas nem cura a Covid-19.")],
         rel="lucia", uf="PA", d="2026-01-28 11:05:00", dv="2026-01-29 08:30:00"),
    dict(k="alcione", cat="Celebridades",
         titulo="Alcione é internada às pressas com problemas cardíacos",
         texto="Publicações afirmam que a cantora Alcione foi levada às pressas a um hospital com problemas no coração, "
               "dias depois de uma declaração bem-humorada sobre o presidente dos EUA.",
         verdict=False,
         just="A própria cantora desmentiu em vídeo no Instagram, dizendo que está bem e não foi hospitalizada. Sua assessoria "
              "confirmou que a agenda de shows segue normalmente.",
         fontes=[("https://www.aosfatos.org/noticias/e-falso-que-alcione-foi-internada-apos-dizer-que-faria-macumba-para-trump/",
                  "Aos Fatos (06/08/2025): é falso que Alcione foi internada; a cantora desmentiu em vídeo.")],
         rel="carla", uf="RJ", d="2025-08-05 18:40:00", dv="2025-08-06 12:00:00"),
    dict(k="cachorro", cat="Animais e Natureza",
         titulo="Cachorro protege bebê sob escombros após terremoto na Venezuela",
         texto="Foto comovente mostra um cachorro deitado sobre um bebê entre escombros, com a legenda de que o animal protegeu "
               "a criança durante os terremotos na Venezuela até a chegada dos bombeiros.",
         verdict=False,
         just="A ferramenta de verificação da OpenAI indicou que a imagem foi gerada pelos modelos da empresa. A foto tem "
              "iluminação e texturas inconsistentes, e a imprensa local não registrou caso semelhante.",
         fontes=[("https://www.aosfatos.org/noticias/cachorro-protege-bebe-terremoto-venezuela/",
                  "Aos Fatos (30/06/2026): foto de cachorro protegendo bebê após terremoto é de IA.")],
         rel="ana", uf="SP", d="2026-06-28 21:15:00", dv="2026-06-30 16:45:00"),
    dict(k="artemis", cat="Ciência e Espaço",
         titulo="Foto mostra astronautas da Artemis II pendurados por cabos em estúdio",
         texto="Imagem viral mostra os astronautas da missão Artemis II suspensos por cabos num estúdio, como prova de que a "
               "viagem à Lua seria encenada pela NASA.",
         verdict=False,
         just="A imagem foi criada com IA a partir de uma transmissão oficial da NASA de 3 de abril: tem marca d'água SynthID do "
              "Google e anomalias como uma terceira mão.",
         fontes=[("https://www.aosfatos.org/noticias/foto-artemis-missao-estudio-ia/",
                  "Aos Fatos (08/04/2026): é falsa a foto em que a equipe da Artemis II simula missão em estúdio.")],
         rel="rafael", uf="PR", d="2026-04-06 23:02:00", dv="2026-04-08 10:05:00"),
    dict(k="taxa275", cat="Economia",
         titulo="Governo vai taxar em 27,5% transações acima de R$ 5.000 a partir de janeiro",
         texto="Mensagem alerta que, a partir de 1º de janeiro de 2026, toda movimentação financeira acima de R$ 5.000, incluindo Pix, "
               "terá desconto automático de 27,5% de imposto.",
         verdict=False,
         just="A Receita Federal desmentiu: a Constituição proíbe tributar movimentações financeiras. O boato confunde a nova "
              "isenção do Imposto de Renda até R$ 5.000 de renda com tributação de transações.",
         fontes=[("https://www.aosfatos.org/noticias/e-falso-que-governo-vai-taxar-em-275-transacoes-financeiras-acima-de-r-5000/",
                  "Aos Fatos (30/12/2025): é falso que transações acima de R$ 5.000 serão taxadas em 27,5%.")],
         rel="marcos", uf="MG", d="2025-12-29 08:20:00", dv="2025-12-30 15:00:00"),
    dict(k="saidinha", cat="Segurança Pública",
         titulo="50 mil presos serão soltos na 'saidinha de Natal', a última antes do fim do benefício",
         texto="Alerta em grupos de mensagens diz que 50 mil detentos serão liberados na saída temporária de Natal e pede que as "
               "famílias evitem sair à noite. O texto diz ainda que esta será a última saidinha.",
         verdict=False,
         just="A mensagem circula de forma idêntica desde 2024 e não tem respaldo em comunicado oficial nacional ou estadual. "
              "A lei de 2024 já restringiu as saídas, e os dados oficiais mostram baixo índice de não retorno.",
         fontes=[("https://aosfatos.org/noticias/alerta-saidinha-natal-50-mil-presos",
                  "Aos Fatos (09/12/2026): é falso o alerta sobre 'saidinha de Natal' de 50 mil presos.")],
         rel="bianca", uf="RS", d="2026-12-07 10:10:00", dv="2026-12-09 09:30:00"),

    # ---------------- SEM CONCLUSÃO ----------------
    dict(k="recordnews", cat="Mistérios e Fenômenos",
         titulo="Sinal da Record News é invadido por vídeo misterioso durante telejornal",
         texto="Durante a transmissão do telejornal no YouTube, o sinal teria sido substituído por cerca de três minutos de imagens "
               "perturbadoras e frases em inglês. No X, internautas compararam o caso à ficção 'The Wyoming Incident'.",
         verdict=None,
         just="A emissora informou que sua equipe de TI investigava a origem da falha junto ao YouTube e tornou o vídeo privado. "
              "Não houve conclusão oficial sobre a autoria ou o conteúdo exibido.",
         fontes=[("https://www.alagoas24horas.com.br/1682909/record-news-tem-sinal-invadido-por-video-misterioso-e-gera-medo-nas-redes-sociais/",
                  "Alagoas24Horas (30/07/2025): emissora investiga invasão de sinal; caso viralizou no X sem explicação oficial.")],
         rel="joao", uf="PE", d="2025-07-29 21:30:00", dv=None),
    dict(k="pueblo", cat="Animais e Natureza",
         titulo="Animal misterioso filmado no Colorado seria um chupacabra",
         texto="Moradora de Pueblo, no Colorado (EUA), filmou um animal sem pelos e de aparência estranha comendo ração de gatos. "
               "Nas redes, as teorias vão de chupacabra a 'skinwalker'.",
         verdict=None,
         just="O órgão de vida selvagem do Colorado disse que pode ser um guaxinim com sarna, mas admitiu ser difícil ter certeza "
              "pelas imagens. A identificação nunca foi confirmada.",
         fontes=[("https://aventurasnahistoria.com.br/noticias/historia-hoje/animal-misterioso-e-filmado-nos-eua-e-viraliza-nas-redes-nunca-vi-nada-assim.phtml",
                  "Aventuras na História (24/04/2025): animal pode ser guaxinim com sarna, mas autoridades não têm certeza.")],
         rel="marcos", uf="MG", d="2025-04-24 18:00:00", dv=None),
    dict(k="alasca", cat="Mistérios e Fenômenos",
         titulo="'OVNI com tentáculos' é filmado perto de base militar no Alasca",
         texto="Vídeo gravado perto da Base Conjunta Elmendorf-Richardson mostraria um objeto com formato de tentáculos que some "
               "rapidamente do céu. Internautas falam em nave extraterrestre.",
         verdict=None,
         just="Não há evidência de origem extraterrestre nem manifestação de autoridades. A própria autora do vídeo cogita "
              "relação com drones. O objeto segue sem identificação.",
         fontes=[("https://www.metropoles.com/mundo/ovni-com-tentaculos-e-filmado-proximo-de-base-militar-no-alasca",
                  "Metrópoles (11/11/2026): objeto filmado no Alasca segue sem identificação; nenhuma autoridade se pronunciou.")],
         rel="rafael", uf="PR", d="2026-11-11 12:30:00", dv=None),
    dict(k="seguranca", cat="Mistérios e Fenômenos",
         titulo="Vídeo de seguranças mostra porta batendo sozinha e luzes piscando à noite",
         texto="Gravação feita por dois vigias noturnos mostra luzes piscando e uma porta batendo num prédio vazio. O vídeo virou "
               "trending topic no Twitter, com versões dizendo que seria no IML de Cuiabá ou numa escola de Araucária (PR).",
         verdict=None,
         just="Nunca houve confirmação do local nem explicação oficial. A imprensa do Paraná atribuiu a gravação a uma escola de "
              "Araucária, e não há nada sobrenatural visível nas imagens.",
         fontes=[("https://www.opovo.com.br/noticias/curiosidades/2017/03/video-misterioso-viraliza-na-internet-e-assusta-internautas.html",
                  "O Povo (14/03/2017): vídeo virou trending topic no Twitter; local e veracidade não comprovados.")],
         rel="rafael", uf="PR", d="2026-03-14 23:50:00", dv=None),
    dict(k="parauapebas", cat="Mistérios e Fenômenos",
         titulo="Luzes em formação cruzam o céu de Parauapebas e assustam moradores",
         texto="Vídeo gravado perto da Usina da Paz mostra várias luzes se movendo de forma organizada em baixa altitude sobre o "
               "bairro Tropical, em Parauapebas (PA). O autor diz que já tinha visto o fenômeno antes.",
         verdict=None,
         just="Nenhuma autoridade local comentou o caso. Internautas levantam hipóteses como satélites Starlink, drones ou "
              "fenômeno atmosférico, sem confirmação.",
         fontes=[("https://dol.com.br/tuedoide/viral/939849/video-luzes-no-ceu-de-parauapebas-assustam-moradores",
                  "DOL (22/04/2026): origem das luzes segue sem resposta oficial.")],
         rel="lucia", uf="PA", d="2026-04-22 21:40:00", dv=None),
    dict(k="barra", cat="Mistérios e Fenômenos",
         titulo="OVNIs aparecem ao vivo em transmissão da Record na Barra da Tijuca",
         texto="Luzes que atravessam a tela durante transmissão ao vivo sobre a Barra da Tijuca (RJ) seriam naves muito rápidas, "
               "segundo publicações que circulam no X.",
         verdict=None,
         just="Não há confirmação da emissora, da FAB ou de análise técnica. A explicação mais citada por céticos é reflexo de "
              "faróis e giroflex na lente da câmera (flare), também não confirmada.",
         fontes=[("https://quenty.com.br/resumo/5-dezembro-2026/ovnis-na-barra-da-tijuca-ao-vivo-na-record-o-que-se-sabe-sobre-o-rumor",
                  "Quenty (05/12/2026): rumor sem confirmação oficial; hipótese de reflexo na lente segue em aberto.")],
         rel="carla", uf="RJ", d="2026-12-05 08:15:00", dv=None),
    dict(k="cloudflare", cat="Tecnologia",
         titulo="Cloudflare teria sido invadida por uma inteligência artificial",
         texto="Tweet viral afirma que os sistemas internos da Cloudflare foram invadidos por uma IA e recomenda que empresas "
               "migrem imediatamente para outros provedores de CDN.",
         verdict=None,
         just="A página de status e o blog da Cloudflare não registram incidente desse tipo, e a postagem não cita fontes. "
              "Até 09/12/2026 não havia confirmação nem desmentido formal da empresa.",
         fontes=[("https://pasqualepillitteri.it/pt/news/41011/cloudflare-hackeada-ia-tweet-viral-sem-confirmacao",
                  "Pasquale Pillitteri (09/12/2026): tweet viral sobre invasão da Cloudflare não tem confirmação.")],
         rel="ana", uf="SP", d="2026-12-09 10:20:00", dv=None),
]
NID = {n["k"]: gid("news", n["k"]) for n in NEWS}

# notícias similares (mesmo padrão de boato)
SIMILAR = [("ras", "gafanhotos", "0.8120"), ("ursos", "cachorro", "0.7340"), ("dengue", "boldo", "0.8650"),
           ("abacaxi", "boldo", "0.7910"), ("dengue", "abacaxi", "0.7780"), ("alasca", "barra", "0.8230"),
           ("parauapebas", "barra", "0.8470"), ("alasca", "parauapebas", "0.7960"), ("pterodactilo", "pueblo", "0.6880")]

# comentários: (chave, noticia, usuario, pai|None, minutos após a origem, texto)
COMMENTS = [
    ("c1", "dengue", "carla", None, 90, "Minha tia mandou isso no grupo da família ontem. Já mandei o link da checagem."),
    ("c2", "dengue", "joao", "c1", 130, "Faz bem, o perigo é a pessoa deixar de ir ao posto por causa disso."),
    ("c3", "dengue", "ana", None, 300, "Hidratação e acompanhamento médico. Suco não substitui exame de plaquetas."),
    ("c4", "taxa275", "rafael", None, 45, "Recebi com print falso de jornal. Imposto de renda é sobre renda, não sobre Pix."),
    ("c5", "taxa275", "bianca", "c4", 80, "Exato, a Receita já desmentiu isso várias vezes."),
    ("c6", "taxa275", "marcos", "c4", 160, "Confesso que quase acreditei. Obrigado pela explicação."),
    ("c7", "cachorro", "lucia", None, 200, "Dá pra ver que a pata do cachorro se mistura com o cobertor. Típico de IA."),
    ("c8", "cachorro", "carla", "c7", 260, "Bem observado! A luz também vem de dois lados diferentes."),
    ("c9", "gafanhotos", "joao", None, 60, "A placa do carro está toda borrada, entreguei na hora."),
    ("c10", "artemis", "ana", None, 120, "A terceira mão no canto da foto é hilária."),
    ("c11", "artemis", "rafael", "c10", 180, "E tem a marca SynthID, dá pra conferir no verificador do Google."),
    ("c12", "recordnews", "marcos", None, 40, "Alguém conseguiu salvar o vídeo antes de ficar privado?"),
    ("c13", "recordnews", "joao", "c12", 95, "Só vi trechos no X, e muita gente misturando com creepypasta."),
    ("c14", "recordnews", "bianca", None, 400, "Enquanto a emissora não concluir a investigação, prefiro não cravar nada."),
    ("c15", "parauapebas", "rafael", None, 75, "Parece muito trem de satélites Starlink logo depois do lançamento."),
    ("c16", "parauapebas", "lucia", "c15", 140, "Pode ser, mas o autor diz que elas mudaram de direção. Ainda sem resposta."),
    ("c17", "barra", "ana", None, 55, "Pela gravação parece reflexo de giroflex na lente, mas ninguém confirmou."),
    ("c18", "alasca", "carla", None, 85, "Drone com luzes? O formato muda muito entre os frames."),
    ("c19", "pueblo", "bianca", None, 130, "Guaxinim com sarna fica bem assustador mesmo."),
    ("c20", "cloudflare", "marcos", None, 30, "Status page está normal. Sem fonte nenhuma no tweet."),
    ("c21", "saidinha", "joao", None, 50, "Esse texto é idêntico ao que circulou no ano passado."),
    ("c22", "saidinha", "lucia", "c21", 110, "Até o número é o mesmo. Corrente reciclada."),
    ("c23", "boldo", "marcos", None, 70, "COMPARTILHEM ANTES QUE APAGUEM!!! o governo esconde a cura"),
]
CID = {c[0]: gid("comment", c[0]) for c in COMMENTS}

# curtidas em comentários: (usuario, comentario)
COMMENT_LIKES = [("joao", "c1"), ("ana", "c1"), ("lucia", "c1"), ("carla", "c2"), ("rafael", "c3"), ("carla", "c3"),
                 ("bianca", "c4"), ("ana", "c4"), ("joao", "c4"), ("marcos", "c5"), ("ana", "c7"), ("rafael", "c7"),
                 ("joao", "c8"), ("bianca", "c10"), ("joao", "c10"), ("ana", "c11"), ("carla", "c13"),
                 ("ana", "c14"), ("lucia", "c15"), ("joao", "c15"), ("rafael", "c16"), ("carla", "c17"),
                 ("bianca", "c20"), ("lucia", "c21"), ("carla", "c21")]

# denúncias: (chave, comentario, usuario, motivo, data)
REPORTS = [("r1", "c23", "lucia", "Desinformação: incentiva compartilhar boato de cura já desmentido.", "2026-01-28 13:40:00"),
           ("r2", "c23", "ana", "Conteúdo alarmista sem fonte.", "2026-01-28 14:05:00")]

# curtidas em notícias e interações (visualizacao/compartilhamento)
NEWS_LIKES = [("ana", "dengue"), ("carla", "dengue"), ("joao", "taxa275"), ("rafael", "taxa275"), ("bianca", "taxa275"),
              ("lucia", "cachorro"), ("carla", "cachorro"), ("ana", "artemis"), ("marcos", "recordnews"),
              ("joao", "recordnews"), ("rafael", "parauapebas"), ("ana", "barra"), ("bianca", "gafanhotos"),
              ("marcos", "cloudflare"), ("lucia", "saidinha"), ("carla", "abacaxi"), ("joao", "ras")]
SHARE_BY = [("joao", "dengue"), ("carla", "dengue"), ("rafael", "taxa275"), ("lucia", "cachorro"),
            ("marcos", "recordnews"), ("ana", "artemis"), ("bianca", "saidinha")]


def add_minutes(ts: str, minutes: int) -> str:
    from datetime import datetime, timedelta
    t = datetime.strptime(ts, "%Y-%m-%d %H:%M:%S") + timedelta(minutes=minutes)
    return t.strftime("%Y-%m-%d %H:%M:%S")


def main() -> None:
    rng_salt = lambda key: hashlib.sha256(("salt/" + key).encode()).digest()[:16]  # determinístico p/ SQL estável
    news_by_key = {n["k"]: n for n in NEWS}
    comment_by_key = {c[0]: c for c in COMMENTS}
    L = []
    w = L.append
    w("-- FN Book: dataset de notícias falsas desmentidas e boatos sem conclusão.")
    w("-- Gerado por tools/seed-dataset/gerar_seed.py. NÃO editar à mão; regenere.")
    w("-- Requer o schema com a migration 20261209202052_AddBirthDateSharesAndNewsInteractions aplicada.")
    w("-- Idempotente: IDs determinísticos + INSERT OR IGNORE. Rode com: sqlite3 -bail <db> < seed_fnbook.sql")
    w("PRAGMA foreign_keys = ON;")
    w("BEGIN TRANSACTION;\n")

    w("-- UFs")
    for s, nome in UFS:
        w(f"INSERT OR IGNORE INTO Uf (uf_id, sigla, nome) VALUES ({q(UF[s])}, {q(s)}, {q(nome)});")
    w("\n-- Categorias")
    for c in CATS:
        w(f"INSERT OR IGNORE INTO Categoria (categoria_id, nome) VALUES ({q(CAT[c])}, {q(c)});")

    w("\n-- Usuários (senha de teste documentada em tools/seed-dataset/README.md)")
    for k, nome, email, tipo, uf, nasc, score, cad in USERS:
        h = identity_v3_hash(SEED_PASSWORD, rng_salt(k))
        w("INSERT OR IGNORE INTO Usuario (usuario_id, nome_completo, email, senha, foto_perfil, data_nascimento, uf_id, "
          "tipo_usuario, score_contribuidor, ativo, data_cadastro, data_atualizacao) VALUES "
          f"({q(USR[k])}, {q(nome)}, {q(email)}, {q(h)}, NULL, {q(nasc)}, {q(UF[uf])}, {q(tipo)}, {score}, 1, {q(cad)}, NULL);")

    w("\n-- Notícias")
    for n in NEWS:
        verified = n["verdict"] is not None
        h = hashlib.sha256((n["titulo"] + "\n" + n["texto"]).encode()).hexdigest()
        w("INSERT OR IGNORE INTO Noticia (noticia_id, titulo, texto, imagem, categoria_id, hash_conteudo, cadastrado_por, "
          "visualizacoes, compartilhamentos, verdadeiro_ia, justificativa, modelo_ia, confianca_ia, data_classificacao_ia, "
          "verdadeiro_final, verificado, verificado_por, data_verificacao, embedding) VALUES "
          f"({q(NID[n['k']])}, {q(n['titulo'])}, {q(n['texto'])}, NULL, {q(CAT[n['cat']])}, {q(h)}, {q(USR[n['rel']])}, "
          f"0, 0, NULL, {q(n['just'])}, NULL, NULL, NULL, "
          f"{q(False) if verified else 'NULL'}, {q(verified)}, {q(USR['admin']) if verified else 'NULL'}, "
          f"{q(n['dv'])}, NULL);")

    w("\n-- Fontes consultadas")
    for n in NEWS:
        for i, (url, resumo) in enumerate(n["fontes"]):
            w(f"INSERT OR IGNORE INTO Fonte_Consultada (fonte_id, noticia_id, url, resumo) VALUES "
              f"({q(gid('fonte', n['k'], str(i)))}, {q(NID[n['k']])}, {q(url)}, {q(resumo)});")

    w("\n-- Origens (quem reportou, de onde e quando)")
    for n in NEWS:
        w(f"INSERT OR IGNORE INTO Origem (origem_id, usuario_id, noticia_id, uf_id, data) VALUES "
          f"({q(gid('origem', n['k']))}, {q(USR[n['rel']])}, {q(NID[n['k']])}, {q(UF[n['uf']])}, {q(n['d'])});")

    w("\n-- Notícias similares")
    for a, b, s in SIMILAR:
        d = max(news_by_key[a]["d"], news_by_key[b]["d"])
        w(f"INSERT OR IGNORE INTO Noticia_Similar (noticia_id, noticia_similar_id, similaridade, data) VALUES "
          f"({q(NID[a])}, {q(NID[b])}, {q(s)}, {q(d)});")

    w("\n-- Comentários (pais antes dos filhos)")
    cdate = {}
    for k, nk, u, pai, mins, texto in COMMENTS:
        cdate[k] = add_minutes(news_by_key[nk]["d"], mins)
        w(f"INSERT OR IGNORE INTO Comentario (comentario_id, comentario_pai_id, data, noticia_id, texto, usuario_id) VALUES "
          f"({q(CID[k])}, {q(CID[pai]) if pai else 'NULL'}, {q(cdate[k])}, {q(NID[nk])}, {q(texto)}, {q(USR[u])});")

    w("\n-- Curtidas em comentários")
    for u, c in COMMENT_LIKES:
        w(f"INSERT OR IGNORE INTO Curtida_Comentario (usuario_id, comentario_id) VALUES ({q(USR[u])}, {q(CID[c])});")

    w("\n-- Denúncias de comentário")
    for k, c, u, motivo, d in REPORTS:
        w(f"INSERT OR IGNORE INTO Denuncia_Comentario (denuncia_id, comentario_id, usuario_id, motivo, data) VALUES "
          f"({q(gid('denuncia', k))}, {q(CID[c])}, {q(USR[u])}, {q(motivo)}, {q(d)});")

    w("\n-- Notificações (agregadas como o NotificationService: 1 por autor+comentário+tipo)")
    notif = {}
    for k, nk, u, pai, mins, _ in COMMENTS:
        if pai and comment_by_key[pai][2] != u:
            key = (comment_by_key[pai][2], pai, "resposta")
            notif.setdefault(key, []).append(cdate[k])
    for u, c in COMMENT_LIKES:
        if comment_by_key[c][2] != u:
            key = (comment_by_key[c][2], c, "curtida")
            notif.setdefault(key, []).append(add_minutes(cdate[c], 30))
    for (owner, c, tipo), dates in sorted(notif.items()):
        lida = max(dates) < "2026-12-01"
        w(f"INSERT OR IGNORE INTO Notificacao (notificacao_id, usuario_id, comentario_id, tipo, quantidade, lida, data_atualizacao) "
          f"VALUES ({q(gid('notif', owner, c, tipo))}, {q(USR[owner])}, {q(CID[c])}, {q(tipo)}, {len(dates)}, {q(lida)}, {q(max(dates))});")

    w("\n-- Curtidas em notícias")
    for u, nk in NEWS_LIKES:
        w(f"INSERT OR IGNORE INTO Curtida_Noticia (usuario_id, noticia_id) VALUES ({q(USR[u])}, {q(NID[nk])});")

    w("\n-- Interações (visualização de quem comentou/curtiu; compartilhamentos)")
    seen = set()
    for _, nk, u, *_ in COMMENTS:
        seen.add((u, nk))
    seen.update(NEWS_LIKES)
    for u, nk in sorted(seen):
        w(f"INSERT OR IGNORE INTO Interacao_Noticia (usuario_id, noticia_id, tipo, data) VALUES "
          f"({q(USR[u])}, {q(NID[nk])}, 'visualizacao', {q(add_minutes(news_by_key[nk]['d'], 20))});")
    for u, nk in SHARE_BY:
        w(f"INSERT OR IGNORE INTO Interacao_Noticia (usuario_id, noticia_id, tipo, data) VALUES "
          f"({q(USR[u])}, {q(NID[nk])}, 'compartilhamento', {q(add_minutes(news_by_key[nk]['d'], 45))});")

    w("\n-- Visualizações e compartilhamentos da notícia = linhas em Interacao_Noticia")
    ids = ", ".join(q(NID[n["k"]]) for n in NEWS)
    w("UPDATE Noticia SET "
      "visualizacoes = (SELECT COUNT(*) FROM Interacao_Noticia i WHERE i.noticia_id = Noticia.noticia_id AND i.tipo = 'visualizacao'), "
      "compartilhamentos = (SELECT COUNT(*) FROM Interacao_Noticia i WHERE i.noticia_id = Noticia.noticia_id AND i.tipo = 'compartilhamento') "
      f"WHERE noticia_id IN ({ids});")

    w("\nCOMMIT;")
    OUT.write_text("\n".join(L) + "\n", encoding="utf-8")
    print(f"{OUT} gerado: {len(NEWS)} notícias, {len(COMMENTS)} comentários, {len(USERS)} usuários, {len(notif)} notificações")


if __name__ == "__main__":
    main()
