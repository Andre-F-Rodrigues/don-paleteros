using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Infrastructure.Persistencia;

/// <summary>
/// Um lugar só para a configuração do provider: a API e os testes de integração usam esta,
/// e não uma cópia que pode divergir.
/// </summary>
public static class ConfiguracaoDoBanco
{
    public static DbContextOptionsBuilder Configurar(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
}
