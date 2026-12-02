# Don Paleteros — operação e desenvolvimento (pt-BR)

> O README principal, em inglês, fica na raiz do repositório. Aqui ficam os detalhes de rodar, publicar e operar.

Sistema de registro de produção e rastreabilidade de lotes para uma fábrica de paletas artesanais
em Madrid. Substitui o formulário em papel que a vigilância sanitária pede para ver: para qualquer
lote produzido (ex.: `L286`), quais lotes de matéria-prima entraram, se a pasteurização e a limpeza
foram feitas, e as temperaturas dos equipamentos no dia.

## Stack

.NET 10 · ASP.NET Core · EF Core + PostgreSQL 18 · xUnit · Angular 22 + Angular Material · Vitest

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), rodando
- `dotnet-ef` (`dotnet tool install --global dotnet-ef`)

## Rodar localmente

```bash
docker compose up -d
dotnet build
dotnet test tests/DonPaleteros.Domain.Tests
dotnet test tests/DonPaleteros.Integration.Tests   # sobe um Postgres próprio via Testcontainers
dotnet ef database update --project src/DonPaleteros.Infrastructure --startup-project src/DonPaleteros.Api
dotnet run --project src/DonPaleteros.Api
```

Antes de subir a API pela primeira vez, defina o primeiro admin nos user-secrets (fora do repositório). Ele só é
criado se o banco ainda não tiver nenhum usuário:

```bash
dotnet user-secrets set "Admin:Email" "voce@exemplo.com" --project src/DonPaleteros.Api
dotnet user-secrets set "Admin:Senha" "<uma frase com 10 caracteres ou mais>" --project src/DonPaleteros.Api
```

A API sobe em `http://localhost:5080`. `GET /health` responde `200` com o banco no ar e `503` sem ele, e o
documento OpenAPI fica em `/openapi/v1.json` (só em Development).

## Tela

O app do tablet é um Angular em `web/`, em espanhol. `npx ng build` gera a tela dentro da API
(`src/DonPaleteros.Api/wwwroot`), que passa a servi-la em `http://localhost:5080`. Para desenvolver com recarga
automática, suba a API e rode `npm start` em `web/` (abre em `http://localhost:4200`, com proxy para a API).

## Endpoints

Todos com o prefixo `/api` (o `/health` fica fora).

| Método | Rota | O quê |
|---|---|---|
| `POST` `GET` | `/fornecedores`, `/fornecedores/{id}` | Fornecedores |
| `POST` `GET` | `/ingredientes`, `/ingredientes/{id}` | Ingredientes como a receita os chama |
| `POST` `GET` | `/produtos`, `/produtos/{id}`, `/produtos?ingredienteId=` | Itens como vêm na nota |
| `POST` `GET` | `/lotes-materia-prima`, `/lotes-materia-prima/{id}` | Lotes, com validade `{ ano, mes, dia? }` |
| `POST` | `/lotes-materia-prima/{id}/esgotar` | "Lote acabou", com a data de hoje em Madrid |
| `GET` | `/ingredientes/{id}/lotes-disponiveis` | Lotes que ainda podem ser usados, o que vence primeiro no topo |
| `POST` `GET` | `/receitas`, `/receitas/{id}`, `/receitas?categoria=&incluirInativas=` | Sabores; o detalhe traz todas as versões |
| `POST` | `/receitas/{id}/versoes` | Nova versão, que vira a ativa; a antiga fica guardada |
| `POST` | `/receitas/{id}/versoes/{numero}/reativar` | Volta a uma versão antiga |
| `POST` | `/receitas/{id}/desativar`, `/receitas/{id}/reativar` | Tira o sabor da produção ou traz de volta |
| `GET` | `/receitas/{id}/calculadora?receitas=5` | A versão ativa escalada: rendimento previsto e quanto de cada ingrediente |
| `PUT` | `/ingredientes/{id}/exige-lote` | Liga ou desliga a exigência de lote (água, melancia do mercado, sal) |
| `GET` | `/producao/configuracao` | Equipamentos de temperatura e lista de limpeza (seção `Producao` do appsettings) |
| `GET` | `/receitas/{id}/preparo?receitas=5&data=` | Calculadora + lotes disponíveis de cada ingrediente, com o sugerido marcado |
| `POST` `GET` | `/dias-producao`, `/dias-producao/{data}`, `/dias-producao?lote=L247` | Abre o dia com as temperaturas (palito e embalagem entram sozinhos); busca por data ou lote |
| `POST` | `/dias-producao/{data}/sabores` | Inicia uma leva com os lotes escolhidos |
| `POST` | `/dias-producao/{data}/sabores/{n}/pasteurizacao`, `/ph`, `/finalizar` | Registros da leva |
| `POST` | `/dias-producao/{data}/fechar` | Fecha o dia com a limpeza marcada |
| `GET` | `/dias-producao/{data}/relatorio.pdf`, `.xlsx` | Registro do dia em espanhol, na ordem do formulário RIT-12-05-19 |
| `GET` | `/relatorios/produccion.xlsx?desde=&hasta=` | Um período inteiro (até 3 anos): uma linha por paleta por dia |
| `POST` `GET` | `/usuarios`, `/usuarios/{id}` | Usuários com nome, email e perfil (`Admin` ou `Producao`); só Admin |
| `PUT` | `/usuarios/{id}/perfil` | Troca o perfil |
| `POST` | `/usuarios/{id}/desativar`, `/usuarios/{id}/reativar` | Ninguém é apagado; desativado não entra e a sessão aberta cai em até um minuto |
| `POST` | `/usuarios/{id}/senha-provisoria` | Gera uma senha para quem esqueceu, mostrada uma vez só |
| `POST` | `/auth/senha` | Cada um troca a própria senha, com a atual |

Erros em ProblemDetails: `400` dados inválidos, `404` id que não existe, `409` regra do negócio ou
cadastro repetido.

## Login

`POST /auth/login` com `{ email, senha }` devolve um cookie `HttpOnly`, `SameSite=Strict`, de 30 dias renovados
com o uso; `POST /auth/logout` encerra; `GET /auth/eu` diz quem está logado. Tudo exige login, menos o
`/health` e o próprio login. Cadastros de fornecedor, ingrediente, produto e receita exigem o perfil `Admin`;
a produção do dia e a entrada de lotes, só estar logado. Cinco senhas erradas bloqueiam a conta por 15 minutos.

O cookie é conferido contra o banco a cada minuto: desativar alguém, trocar a senha ou o perfil vale em até um
minuto em todos os aparelhos. O último administrador ativo não pode ser desativado nem perder o perfil, para
ninguém ficar trancado fora da gestão.

## Produção

Uma imagem Docker (`Dockerfile`) com a tela e a API, e um `deploy/docker-compose.yml` com cinco serviços
num servidor só:

| Serviço | O quê |
|---|---|
| `caddy` | Único com portas abertas (80 e 443). Pede e renova o certificado HTTPS e repassa para a API. |
| `migracoes` | O bundle das migrations do EF: atualiza o banco e sai. A API só sobe depois dele. |
| `api` | Sem root, sem porta pública. As chaves do cookie num volume: restart e deploy não deslogam ninguém. |
| `postgres` | Sem porta pública, dados num volume. |
| `backup` | Um `pg_dump` por dia depois das 3h de Madrid, em `backups/`, guardado por 30 dias. |

Para testar na própria máquina: `cd deploy`, um `.env` a partir do `.env.example` com `DOMINIO=localhost`, e
`docker compose up -d --build`.

### Servidor (Hetzner, Ubuntu 24.04)

Uma vez, com o servidor recém-criado com a chave SSH de quem publica:

```bash
ssh root@<ip> 'bash -s' < deploy/preparar-servidor.sh   # usuário donpaleteros, SSH só por chave, Docker
deploy/publicar.sh donpaleteros@<ip>                     # leva a configuração e para: falta o .env
ssh donpaleteros@<ip> /srv/don-paleteros/criar-env.sh <domínio> <email do primeiro admin>
```

O `criar-env.sh` gera a senha do banco e a senha provisória do primeiro admin no próprio servidor e mostra essa
última uma vez só. Com o DNS do domínio já apontando para o servidor (o Caddy precisa dele para o certificado):

```bash
deploy/publicar.sh donpaleteros@<ip>
```

Cada publicação manda a imagem do commit atual (só com tudo commitado), faz um backup se o banco já estiver no
ar, aplica as migrations, sobe a API nova e confere o `https://<domínio>/health`. Na primeira, tira a senha
provisória do `.env` depois de o admin ser criado. As cinco versões mais recentes ficam no servidor; para voltar
a uma delas, no servidor:

```bash
cd /srv/don-paleteros
docker tag don-paleteros:<commit> don-paleteros:atual && docker compose up -d
```

As atualizações de segurança do Ubuntu são automáticas, com reinício às 4h30 se precisar; os containers voltam
sozinhos.

### Cópia dos backups fora do servidor

Uma Storage Box da Hetzner, em outra cidade e com o acesso SSH ligado nas configurações dela, recebe os backups
todo dia às 5h15. Nada é apagado lá. Uma vez, no
servidor (a senha da Storage Box é digitada por quem configura, só no `ssh-copy-id`):

```bash
ssh-keygen -t ed25519 -N "" -f ~/.ssh/storage_box
ssh-copy-id -p 23 -s -i ~/.ssh/storage_box <usuario>@<usuario>.your-storagebox.de
# no .env: STORAGE_BOX=<usuario>@<usuario>.your-storagebox.de
/srv/don-paleteros/copiar-backup.sh                  # a primeira cópia, na hora
sudo /srv/don-paleteros/copiar-backup.sh --instalar  # o timer diário
```

Para restaurar de lá: `scp -P 23 -i ~/.ssh/storage_box <caixa>:don-paleteros/<arquivo>.dump backups/` e o
`restaurar.sh`.

### Operação

A API só confia no `X-Forwarded-For` e no `X-Forwarded-Proto` vindos da rede interna do compose
(`Proxy:RedesConfiaveis`): o limite de login conta o IP real de cada tablet, e um IP inventado por quem está de fora
é ignorado. Em Production a API não sobe sem `DataProtection:PastaDasChaves`.

Backup na hora e restauração (pede confirmação e faz um backup do estado atual antes):

```bash
docker compose run --rm backup agora
./restaurar.sh backups/don_paleteros-2027-03-14.dump
```

## Estrutura

```
src/DonPaleteros.Domain           Regras do negócio, sem dependências
src/DonPaleteros.Infrastructure   EF Core, Postgres, migrations
src/DonPaleteros.Api              ASP.NET Core
tools/DonPaleteros.Carga          Carga inicial de ingredientes e receitas, pela API
web/                              Angular (a tela do tablet)
tests/DonPaleteros.Domain.Tests        Testes das regras
tests/DonPaleteros.Carga.Tests         Leitura e validação do arquivo de carga
tests/DonPaleteros.Integration.Tests   Gravação e leitura num Postgres real
```

## Regras do domínio já cobertas

- **Lote do dia** = `L` + dia do ano (13/10/2026 → `L286`); validade do produto = um ano, só mês e ano.
- **Validade da matéria-prima** aceita data exata ou só mês e ano (vale até o fim do mês).
- **Lote que vence primeiro** é o sugerido; esgotados e vencidos ficam de fora.
- **Receitas versionadas**: mudar cria uma versão nova, a antiga fica guardada e pode voltar.
- **Calculadora**: escalar uma receita por N multiplica ingredientes e rendimento.
- **Dia de produção** só abre com temperaturas e só fecha com a limpeza marcada.

## Dados

O repositório usa apenas dados de exemplo. Receitas reais e documentos de fornecedores do cliente
nunca entram aqui (a pasta `dados-reais/` está no `.gitignore`).

### Carga das receitas

As receitas do cliente entram uma vez, de um JSON em `dados-reais/`, pela ferramenta `tools/DonPaleteros.Carga`.
Ela fala com a API (as mesmas validações da tela), loga com um usuário `Admin` e cadastra só o que ainda não existe,
comparando pelo nome: rodar de novo não duplica nada, e uma receita que já existe não é alterada (mudar receita é
versão nova, pelo editor). O arquivo inteiro é conferido antes da primeira chamada, e um ingrediente já cadastrado
em outra unidade para a carga antes de gravar.

```json
{
  "ingredientes": [ { "nome": "Agua", "unidade": "Mililitro", "exigeLote": false } ],
  "receitas": [
    {
      "nome": "Limonada", "categoria": "Frutas", "rendimentoPorReceita": 30, "pasteuriza": false,
      "itens": [ { "ingrediente": "Agua", "quantidade": 2000, "etapa": "Massa" } ]
    }
  ]
}
```

O login vem de variáveis de ambiente, nunca da linha de comando. Com a API no ar:

```powershell
$env:DONPALETEROS_EMAIL = "voce@exemplo.com"
$env:DONPALETEROS_SENHA = Read-Host "Senha"
dotnet run --project tools/DonPaleteros.Carga -- --arquivo dados-reais/receitas.json --simular
dotnet run --project tools/DonPaleteros.Carga -- --arquivo dados-reais/receitas.json
```

`--api` aponta para outro endereço (padrão `http://localhost:5080`); fora da própria máquina, só `https`.
