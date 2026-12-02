# Don Paleteros — instruções para sessões do Claude Code

## Contexto

App de registro de produção da Don Paleteros, fábrica artesanal de paletas em Madrid. Substitui o formulário em
papel RIT-12-05-19 da vigilância sanitária: lote do dia, temperaturas, lotes de matéria-prima, pasteurização ou
pH, limpeza, e o relatório do dia em PDF e Excel.

Os documentos do cliente (receitas, albaranes) e os dados reais ficam fora do repositório (`dados-reais/` está no
`.gitignore`): receitas são segredo do negócio e os albaranes têm dados fiscais. Notas sobre o cliente e a produção
ficam no `CLAUDE.local.md`, também fora do Git.

## Como trabalhar

- Fatias verticais pequenas, sempre com teste e sempre compilando.
- Antes de cada fatia: plano em até 10 linhas, e aguardar aprovação.
- Rodar os testes antes de commitar e mostrar o resultado real.
- Commit local pode ser feito direto. **Push, criação de repositório remoto e merge só com aprovação.**
- O repositório é público: nada de cliente, fornecedor real, IP, conta ou email de verdade no código, nos testes ou
  neste arquivo. Nos testes, nomes inventados e `@example.com`.
- Commits em português, Conventional Commits, explicando o porquê.
- Classes do domínio em português (linguagem ubíqua); a interface do app será em espanhol.
- Nunca instalar dependência sem explicar por que ela entra.

## Comandos

```
docker compose up -d
dotnet build --configuration Release
dotnet test tests/DonPaleteros.Domain.Tests --no-build --configuration Release
dotnet test tests/DonPaleteros.Integration.Tests --no-build --configuration Release
dotnet test tests/DonPaleteros.Carga.Tests --no-build --configuration Release
```

Carga das receitas reais (`dados-reais/receitas.json`, fora do Git): `tools/DonPaleteros.Carga`, pela API, com o
login de Admin em `DONPALETEROS_EMAIL`/`DONPALETEROS_SENHA`. Pula pelo nome o que já existe; `--simular` não grava.
O README tem o formato e os comandos. Os testes usam só arquivos inventados.

Os testes de integração sobem um Postgres próprio pelo Testcontainers (precisam do Docker ligado, não do
`docker compose`). O banco é compartilhado entre os cenários: nomes com `Unico.Nome` e datas de dia de
produção com `Unico.Data`, e leitura sempre num contexto novo.

Migrations (o `DbContextDeDesign` usa `ConnectionStrings__DonPaleteros` ou, sem ela, o Postgres local da porta 5433):

```
dotnet ef migrations add <Nome> --project src/DonPaleteros.Infrastructure --startup-project src/DonPaleteros.Api --output-dir Persistencia/Migrations
dotnet ef database update --project src/DonPaleteros.Infrastructure --startup-project src/DonPaleteros.Api
```

## Regras da API

- Endpoints em Minimal API, um arquivo por módulo, falando direto com o `DbContext`; sem camada de
  Application nem MediatR enquanto não houver orquestração que justifique.
- As regras ficam no domínio e avisam por exceção; o `TratadorDeErros` traduz: `DadoInvalidoException` → 400,
  `RegraDeNegocioException` → 409, índice único do Postgres → 409. Id inexistente no corpo → 400; na rota → 404.
- **Mensagens da tela no idioma de quem pede (02/12/2026):** espanhol por padrão, português com
  `Accept-Language: pt-BR` (o app manda). Nenhum texto escrito no código: tudo sai do catálogo
  `Domain/Comum/Mensagens.resx` (espanhol) e `Mensagens.pt-BR.resx`, por uma chave de `Chaves` (tipo `Chave`, não
  string: texto solto no lugar da chave não compila). Exceções e `Respostas` recebem a chave e os valores dos {0};
  o texto é montado na resposta, no idioma da requisição (`RequestLocalization` antes do `UseExceptionHandler`,
  só o idioma da interface; a cultura de formatação do servidor continua invariante). O `Exception.Message` é
  sempre o espanhol (logs e testes). Mensagem nova: a linha nos dois `.resx` e o campo em `Chaves.cs`; o
  `CatalogoDeMensagensTests` falha se faltar algum ou se os {0} não baterem. Relatório e logs seguem em espanhol.
- Dado digitado errado usa `DadoInvalidoException` (via `Exigir`), nunca `ArgumentException`/
  `ArgumentOutOfRangeException`, que saem em inglês com "(Parameter 'x')"; esses ficam para erro de programação e
  viram um 400 genérico "Datos inválidos.".
- "Hoje" vem do `Relogio`, no fuso de Madrid, nunca de `DateTime.Now` (o servidor pode estar em UTC).
- Login por cookie do ASP.NET Identity (não JWT: o Angular vai ser servido pela mesma origem). A política
  padrão exige login em tudo; aberto, só o que tiver `AllowAnonymous` (`/health`, `/auth/login`). Endpoint
  novo de cadastro ou receita leva `.RequireAuthorization(Politicas.Admin)`.
- Sem `MapIdentityApi`: ele publica um `/register` aberto. O primeiro admin nasce do `PrimeiroAdmin`, a partir
  de `Admin:Email`/`Admin:Senha` (user-secrets), só com o banco sem usuários. Nunca pedir essa senha no chat.
- Os testes logam com um admin de senha gerada a cada execução; `PostgresFixture.CriarCliente()` já devolve o
  cliente logado, e `CriarUsuarioAsync` cria usuários de outro perfil.
- O cookie é conferido de novo contra o banco a cada **1 minuto** (o padrão do `SecurityStampValidator` é 30).
  Desativar, trocar senha ou perfil muda o carimbo de segurança: a sessão aberta sai ou muda em até um minuto.
  O `/auth/eu` lê do banco e já recusa um desativado na hora. O teste disso usa um `RelogioAjustavel` e uma API
  num banco próprio (a regra do último admin também precisa de um banco com um admin só).
- Usuários (`/api/usuarios`, só Admin): ninguém é apagado, só desativado. O último Admin ativo não pode ser
  desativado nem perder o perfil. Senha provisória é gerada pela API e mostrada uma vez; o app não manda email.
  Erros do Identity (em inglês) passam pelo `ErrosDoIdentity`, que devolve as mensagens em espanhol.
- `Hospedagem` (só liga com configuração; desenvolvimento e testes ficam como antes): chaves do Data Protection
  em `DataProtection:PastaDasChaves` (obrigatória em Production, senão cada restart desloga todo mundo) e
  forwarded headers só de `Proxy:RedesConfiaveis` (a rede do compose), para o limite de login ver o IP real.

## Deploy (`Dockerfile` e `deploy/`)

- Uma imagem com a tela e a API; o mesmo `/app/efbundle` aplica as migrations no serviço `migracoes`, antes da API.
- Imagens com versão fixa (`node:26.13.1-alpine`, `sdk:10.0.400`, `aspnet:10.0.12`, `postgres:18.6-alpine`,
  `caddy:2.11.8-alpine`). A imagem aspnet não tem curl: o healthcheck fala HTTP pelo `/dev/tcp` do bash.
- Segredos só no `deploy/.env` (fora do Git). Senha do Postgres só com letras e números: vai na connection string.
- Validar localmente com `DOMINIO=localhost` e o `.env` no scratchpad, via `COMPOSE_ENV_FILES` e um
  `COMPOSE_PROJECT_NAME` próprio, para não misturar com o compose de desenvolvimento.
- `*.sh` e o `Caddyfile` são LF pelo `.gitattributes` (o checkout no Windows usa `autocrlf`).
- Servidor: `preparar-servidor.sh` (uma vez, como root), `criar-env.sh` (senhas geradas no servidor),
  `publicar.sh` (imagem montada no PC e enviada por SSH; o servidor não tem código nem repositório),
  `trocar-versao.sh` (roda no servidor, chamado pelo `publicar.sh`: backup, tag `atual`, recria a API, espera
  saudável, confere a imagem e tira a senha provisória do `.env` se o banco já tem usuário; também serve para
  voltar a uma versão anterior) e `copiar-backup.sh` (Storage Box, timer do systemd). Publicar é ação externa: só
  com aprovação de quem mantém o servidor. Nada de mandar script ao servidor pela entrada do `ssh` (heredoc): num
  Git Bash chegou vazio e a versão não trocou, sem erro. Depois de publicar, conferir o `main-*.js` servido pelo
  domínio contra o build. Os dados do servidor de produção ficam no `CLAUDE.local.md`.
- Scripts passam no `shellcheck` (`koalaman/shellcheck:v0.10.0`, com `MSYS_NO_PATHCONV=1` no Git Bash). O
  `publicar.sh` foi ensaiado contra um container `docker:29.7.2-dind` com SSH, com chave descartável no scratchpad.
- No Git Bash, caminho em `PATH` é `/c/...`: o `C:` quebra o `PATH` nos dois-pontos.
- Produção: um servidor pequeno (1 vCPU, 1 GB, com swap de 2 GB), Docker Compose, HTTPS automático pelo Caddy,
  backup diário com cópia fora do servidor e teste de reinício feito (volta sozinho em menos de um minuto).

## Tela (Angular, em `web/`)

- Angular 22 com componentes standalone e signals, Angular Material, Vitest. Versões fixas, sem `^`, e de
  pelo menos duas semanas: a 22.2.7 saiu no dia da criação e foi usada a 22.2.5.
- Interface em espanhol (padrão) ou português do Brasil, escolhido no aparelho; os identificadores do código
  seguem o português da API.
- **Idioma (01/12/2026):** nenhum texto de tela fixo no template. Tudo sai de `idioma/es.ts` e `idioma/pt-BR.ts`
  (o tipo do pt-BR é o do es: chave faltando não compila, e o `idioma.spec.ts` confere de novo), lido pelo signal
  `textos()` (`@let t = textos().<tela>;` no template). Datas e números com `locale()` nos pipes. A escolha fica
  no `localStorage` do aparelho; o botão "Español / Português" está no login e na `Casca`. O título da aba vem
  do `TituloNoIdioma` (o `title` da rota é a chave em `titulos`). As chamadas levam `Accept-Language`, e a API
  responde os erros e os avisos do dia no mesmo idioma. Ficam em espanhol: relatório PDF/Excel, nomes de
  receitas, ingredientes, equipamentos e itens de limpeza (dados da API).
- A API inteira fica em `/api`, para não colidir com as rotas do Angular; o `/health` fica fora. O `ng build`
  escreve em `src/DonPaleteros.Api/wwwroot` (ignorado pelo Git), e a API serve o `index.html` como fallback.
- Em desenvolvimento, `npm start` (em `web/`) usa o `proxy.conf.json` para a API em `:5080`: mesma origem, o
  cookie funciona igual.
- O npm 11 bloqueia scripts de instalação; o build funciona sem os de `esbuild`, `lmdb`, `@parcel/watcher` e
  `msgpackr-extract`, então ficam bloqueados.
- "Hoje" vem de `GET /api/producao/hoje` (fuso de Madrid), nunca do relógio do tablet.
- A captura de tela do navegador do app sai em mosaico com o tamanho emulado de tablet: validar pelo texto e
  pelo DOM (`get_page_text`, `read_page`, `javascript_tool`).
- **Visual (fatia 13a, 01/12/2026):** quem usa tem por volta de 50 anos, na cozinha e às vezes de luva. Regras:
  dizer por extenso o que fazer a seguir, com um botão grande; texto base de 18px; botões de 56px; ícone sempre
  com o nome escrito; nada escondido em menu, gesto ou toque longo; um botão principal por tela; nada de botão
  desativado sem dizer por quê. Cores em `styles.scss` (`--dp-*`, da Carta de Sabores): verde da marca, madeira
  do palito só no lote do dia, fresa só para alerta, kiwi só para terminado. Fonte Atkinson Hyperlegible (e a
  Mono para lote, temperatura e pH), vinda do `@fontsource` pelo `angular.json`.
- Navegação na `Casca`: barra embaixo no celular, coluna à esquerda a partir de 840px. "Gestión" é uma página com
  as quatro áreas (`/gestion`), não um menu. Na tela "Hoy", os sabores em andamento vêm primeiro e cada um diz o
  próximo passo (`proximoPasso`); a 1024px o lote e o registro do dia ficam à esquerda.
- **Fluxo do sabor (fatia 13b, 01/12/2026):** "Nuevo sabor" em dois passos (qual, com busca que também acha em
  português; depois quantas, o que pesar e os lotes como cartões com o sugerido marcado). A leva é uma lista de
  três passos (`ol.passos`: lotes, pasteurização ou pH, contar), com o da vez em destaque e os feitos com ✓; a
  justificativa do pH abre assim que o número passa de 5,5, com contagem de caracteres vermelha até o mínimo.
  Fechar o dia: quadros grandes e, se tentar antes da hora, "Faltan: …" (sem botão desativado). Depois de guardar,
  `.aviso-ok` verde diz o quê; ao terminar um sabor ou fechar o dia, a "Hoy" mostra o aviso uma vez (state da
  navegação, `EstadoDeVolta`). O botão principal fica em `.barra-de-acao`, preso embaixo no celular.
- **Busca nas listas (01/12/2026):** fornecedor, produto e ingrediente usam o `app-campo-de-busca` (`busca/`), não
  `<select>`: digitar filtra sem acento nem maiúscula, o valor é o id e texto solto não vale. Com `[glossario]`,
  acha também pelo português (`busca/glossario.ts`: "morango" → Fresa); ingrediente novo com palavra fora do
  glossário só é achado em espanhol até alguém acrescentar a linha. Listas curtas e fixas (categoria, etapa,
  unidade, tipo, perfil, mês) seguem `<select>`. Nos testes, `busca/busca.spec-helper.ts`.
- **Fatia 13c (02/12/2026):** todas as telas no visual novo. Login na faixa verde; senhas com "Mostrar"
  (`comum/campo-de-senha`, também na troca de senha e no usuário novo). Entrada com a caducidad em dois botões
  ("Fecha completa" / "Solo mes y año"), meses em grade e ano com − / +. Registros com o lote grande por dia.
  Gestión: o "novo" numa caixa em cima, a lista em cartões com busca (receitas e ingredientes também em
  português), confirmação dentro do cartão em vermelho, aviso verde ao criar; versões antigas da receita
  fechadas num `<details>`. Daqui em diante, tela nova segue o mesmo padrão.

Comandos, em `web/`:

```
npx ng test --watch=false
npx ng build
```

## Relatórios

- Em espanhol: quem lê é a inspeção em Madrid. O `MontagemDoRelatorio` decide o texto; o PDF (QuestPDF) e o
  Excel (ClosedXML) só diagramam.
- QuestPDF: licença Community (faturamento abaixo de US$ 1 milhão/ano), configurada no `PdfDoDia.Configurar`.
  Só a fonte embutida (`UseSystemFonts = false`), para o PDF sair igual no container Linux. Na 2026.9 as
  configurações foram renomeadas (`UseSystemFonts`, `ThrowOnMissingTextGlyphs`).
- ClosedXML: larguras de coluna fixas. O `AdjustToContents` mede o texto com fontes do sistema e falha num
  container sem fontes.

## Ambiente

- `RouteHandlerOptions.ThrowOnBadRequest` fica ligado em todo ambiente: sem ele, JSON malformado dava 500 em
  Development e 400 sem corpo nos testes, e os testes não pegavam a diferença.
- Postgres local na porta **5433** (a 5432 fica livre para outros projetos).
- Docker Desktop no Windows: se cair e não voltar, ver o `CLAUDE.local.md` (e pedir autorização antes de mexer).

## Regras da produção

- O `DiaProducao` é o agregado: os sabores só mudam por ele, e ele só fecha com todos os sabores finalizados.
- O sabor guarda uma cópia da versão da receita e dos lotes (código e validade como texto): o relatório de
  um dia antigo não muda se a receita ou o lote mudarem depois.
- Pasteurização só nas receitas que pasteurizam; pH nas que não pasteurizam (≤ 5,5). Pular a pasteurização,
  pH acima de 5,5 ou pH não medido pedem justificativa de 20 caracteres ou mais.
- O lote do dia é `L` + dia do ano (`L286`), sem o ano: quem identifica o dia é a data.
- O lote de matéria-prima é sempre digitado, nunca lido da nota: quando a nota traz um lote errado, vale o escrito à
  mão na caixa.
- O app sugere o lote que vence primeiro, mas não bloqueia nem pede motivo: só anota
  (`LoteUsado.ForaDaOrdemSugerida`).
- Ingrediente que às vezes vem sem lote (água, fruta do mercado, sal): `Ingrediente.ExigeLote = false`, configurável
  pelo admin; a produção aceita "sem lote", mas usa um lote se houver. Palito e embalagem são `MaterialDoDia`: o
  mesmo lote dura meses, e o dia anota sozinho o lote em uso ao abrir.
- As receitas mudam por versão (a antiga fica guardada e pode voltar). Quem produz também ajusta receitas, então
  precisa de conta Admin. Os nomes seguem a Carta de Sabores da fábrica.
- Controle da água (cloro e pH) fica fora da versão 1.
- Migration que adiciona coluna não nula: conferir o `defaultValue` que o EF gera para as linhas antigas
  (a `SaboresProduzidos` gerava `false` e `""`, e foi corrigida à mão, com teste).
