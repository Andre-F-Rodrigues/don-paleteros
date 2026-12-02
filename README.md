# Don Paleteros — production records for an artisanal ice-pop factory

[![CI](https://github.com/Andre-F-Rodrigues/don-paleteros/actions/workflows/ci.yml/badge.svg)](https://github.com/Andre-F-Rodrigues/don-paleteros/actions/workflows/ci.yml)

A production-logging and batch-traceability app for a small paleta (Mexican ice pop) factory in Madrid. It replaces
the paper form the Spanish health inspection asks to see. For any batch the factory sold (say `L336`), it answers in
seconds:

- which raw-material lots went into it, and their expiry dates;
- whether the mix was pasteurised, or its pH measured, and who justified any deviation;
- freezer temperatures and cleaning checks for that day.

The inspector gets the day as a PDF or an Excel file, in Spanish.

The app runs in production on a single small server. The people using it are kitchen staff around fifty years old,
often with gloves on, so the interface is designed around big targets and plain instructions, not density.

**Stack:** .NET 10 Minimal API · EF Core · PostgreSQL 18 · ASP.NET Core Identity · Angular 22 (standalone + signals)
· Angular Material · QuestPDF / ClosedXML · xUnit + Testcontainers · Vitest · Docker Compose + Caddy

## Screenshots

All data below is made up.

| Today, on a phone | pH above the limit asks for a reason | Picking raw-material lots |
| --- | --- | --- |
| ![Today screen on a phone](docs/capturas/02-hoy-movil.png) | ![pH step with justification](docs/capturas/03-ph-movil.png) | ![Lot cards, earliest expiry suggested](docs/capturas/04-lotes-movil.png) |

| Goods-in, in Portuguese | Sign in |
| --- | --- |
| ![Goods-in form with month/year expiry](docs/capturas/05-entrada-movil-pt.png) | ![Sign-in screen](docs/capturas/01-login-movil.png) |

**Tablet (landscape, Portuguese)**

![Today screen on a tablet](docs/capturas/06-hoje-tablet-pt.png)

**Desktop: records for the inspection**

![Records screen on desktop](docs/capturas/07-registros-escritorio.png)

## What it does

- **Production day.** Opening the day records the freezer temperatures. It also sets the day's batch code: `L` plus
  the day of the year.
- **Flavours.** Each flavour made that day follows three steps:
  1. Choose the raw-material lots. The app suggests the lot that expires first.
  2. Pasteurise, or measure the pH.
  3. Count the pops.

  A pH above 5.5, a skipped pasteurisation or an unmeasured pH each need a written justification of at least 20
  characters.
- **Closing the day.** A day closes only once every flavour is finished and the cleaning checklist is ticked.
- **Goods-in.** Raw-material lots are typed in from the delivery boxes. Expiry dates can be a full date or just a
  month and year.
- **Recipes are versioned.** Every flavour keeps a snapshot of the recipe version and the lots it used. A report
  for a past day never changes, even after the recipe or a lot is edited.
- **Records.** Find a day by batch code or by date. Export one day as PDF or Excel, or a date range to Excel.
- **Users.** There are two roles. Users are never deleted, only deactivated, and the last active admin cannot be
  demoted. Temporary passwords are generated once and shown on screen; the app sends no email.
- **Two languages.** The interface and all API messages are in Spanish (the default) or Brazilian Portuguese, chosen
  per device. Reports stay in Spanish, because the inspector reads them.

## Architecture

```
web/  Angular 22 ──build──▶ src/DonPaleteros.Api/wwwroot      (one origin, cookie auth)
                                   │
src/DonPaleteros.Api            Minimal API endpoints, one file per module, auth, error handling, reports
src/DonPaleteros.Domain         Aggregates and rules; no framework dependencies
src/DonPaleteros.Infrastructure EF Core mappings, migrations, Identity store
tools/DonPaleteros.Carga        CLI that bulk-loads recipes through the public API
tests/                          Domain unit tests · API + persistence tests on a real Postgres · loader tests
deploy/                         Compose, Caddy, publish / rollback / backup scripts
```

The code uses the business's own language: domain classes are in Portuguese (`DiaProducao`, `SaborProduzido`,
`LoteMateriaPrima`), matching how the people who run the factory talk about their work.

## Engineering decisions worth a look

- **The production day is the aggregate.** Flavours change only through `DiaProducao`, which enforces ordering and
  closing rules. The domain throws `DadoInvalidoException` or `RegraDeNegocioException`, and one handler maps them
  to `400` or `409` with a ProblemDetails body. A Postgres unique-index violation is also mapped to `409`.
- **No hard-coded user-facing text anywhere.**
  - *API:* messages live in a `.resx` catalogue, one file per language. They are referenced by a `Chave` record
    struct rather than a string, so passing raw text where a key is expected doesn't compile. A test fails if a
    key is missing in either language or the `{0}` placeholders don't match.
  - *Front end:* the Portuguese dictionary is typed as the Spanish one, so a missing key is a compile error.
- **"Today" comes from the server, in Madrid time.** It is read from an injectable clock, never from
  `DateTime.Now` or from the tablet. Tests move the clock to check session expiry and date edges.
- **Cookie auth, not JWT.** The SPA and the API share an origin. There is no public `/register`: the first admin is
  seeded from configuration, and only into an empty database. Security stamps are revalidated every minute, so a
  deactivated user is logged out quickly.
- **Accessibility as a requirement, not a polish pass.**
  - an 18 px base font and 56 px touch targets;
  - every icon has a visible label;
  - one primary action per screen, and the screen says what to do next;
  - no disabled buttons without a reason;
  - Atkinson Hyperlegible is bundled with the app, so no font is downloaded at runtime.
- **Searchable pickers that understand both languages.** Supplier, product and ingredient lists can be filtered
  ignoring accents and case. A glossary also matches Portuguese words against Spanish data ("morango" finds
  *Fresa*).
- **Reports are deterministic.** One class decides the content; QuestPDF and ClosedXML only lay it out. The PDF
  uses embedded fonts only, so it renders the same in a Linux container. Excel columns have fixed widths, because
  auto-fit needs system fonts.

## Tests

| Suite | What it covers | Count |
| --- | --- | --- |
| `DonPaleteros.Domain.Tests` | aggregate rules, lot ordering, expiry parsing, message catalogue | 97 |
| `DonPaleteros.Integration.Tests` | HTTP API end to end + persistence, on a throwaway PostgreSQL via Testcontainers | 134 |
| `DonPaleteros.Carga.Tests` | recipe-file parsing for the bulk loader | 11 |
| `web` (Vitest) | components, forms, i18n dictionaries, search | 111 |

CI runs all of them on every push, and also runs `shellcheck` on the deploy scripts.

## Running locally

Requirements: .NET 10 SDK, Node 26, and Docker running.

```bash
docker compose up -d                       # PostgreSQL on port 5433
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/DonPaleteros.Infrastructure --startup-project src/DonPaleteros.Api

cd src/DonPaleteros.Api
dotnet user-secrets set "Admin:Email" "admin@example.com"
dotnet user-secrets set "Admin:Senha" "<choose a password>"   # first admin, created only on an empty database
cd ../..

(cd web && npm ci && npx ng build)         # writes the SPA into the API's wwwroot
dotnet run --project src/DonPaleteros.Api  # http://localhost:5080
```

For front-end work, run `npm start` in `web/`. It proxies `/api` to `:5080`, so the cookie works the same way.

```bash
dotnet test tests/DonPaleteros.Domain.Tests
dotnet test tests/DonPaleteros.Integration.Tests   # needs Docker; starts its own Postgres
dotnet test tests/DonPaleteros.Carga.Tests
(cd web && npx ng test --watch=false)
```

## Deployment

One Docker image holds both the SPA and the API. A separate one-shot service applies the EF migrations bundle
before the API starts.

- **Proxy and HTTPS:** Caddy, with automatic certificates.
- **Images:** every version is pinned.
- **Secrets:** only in a server-side `.env`, which is never committed.

`deploy/publicar.sh` builds the image locally and streams it over SSH. Then `trocar-versao.sh` runs on the server:

1. back up the database;
2. retag the image and recreate the API container only if the image changed;
3. wait for the health check;
4. confirm the running image is the one just sent.

The same script rolls back to a previous tag.

Backups:

- a nightly `pg_dump`;
- an off-site copy over rsync, on a systemd timer;
- a tested restore script.

The operations manual, in Portuguese, is in [docs/operacao.pt-BR.md](docs/operacao.pt-BR.md).

## About

Built by André Rodrigues as a real project for a family business, and as a portfolio piece. Feedback and questions
are welcome through issues.
