using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DonPaleteros.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfraestrutura(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DonPaleteros")
            ?? throw new InvalidOperationException("Falta a connection string 'DonPaleteros'.");

        services.AddDbContext<DonPaleterosDbContext>(options => ConfiguracaoDoBanco.Configurar(options, connectionString));

        return services;
    }
}
