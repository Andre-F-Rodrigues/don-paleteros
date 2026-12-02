using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DonPaleteros.Api.Saude;

/// <summary>Sem o banco o app não serve para nada, então o /health responde por ele.</summary>
internal sealed class BancoDeDadosHealthCheck(DonPaleterosDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Sem conexão com o banco.");
}
