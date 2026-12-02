using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DonPaleteros.Infrastructure.Persistencia;

/// <summary>Traduz erros do Postgres para o que a API precisa saber, sem a API depender do Npgsql.</summary>
public static class ErrosDoBanco
{
    public static bool ViolouUnicidade(DbUpdateException erro) =>
        erro.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
