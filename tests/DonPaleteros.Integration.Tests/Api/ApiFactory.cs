using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DonPaleteros.Integration.Tests.Api;

/// <summary>A API de verdade, apontada para o Postgres do Testcontainers e com o relógio parado.</summary>
/// <param name="configuracoes">Sobrescritas do appsettings: o admin dos testes, o limite de login.</param>
public sealed class ApiFactory(string connectionString, TimeProvider tempo, IReadOnlyDictionary<string, string> configuracoes)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DonPaleteros", connectionString);
        foreach (var (chave, valor) in configuracoes)
        {
            builder.UseSetting(chave, valor);
        }

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(tempo);
        });
    }
}

/// <summary>Um instante fixo, para "hoje" não depender de quando o teste roda.</summary>
public sealed class TempoFixo(DateTimeOffset agora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => agora;
}

/// <summary>Um relógio que o teste empurra para a frente: para ver a sessão cair depois de um minuto.</summary>
public sealed class RelogioAjustavel(DateTimeOffset inicio) : TimeProvider
{
    private DateTimeOffset _agora = inicio;

    public void Avancar(TimeSpan quanto) => _agora += quanto;

    public override DateTimeOffset GetUtcNow() => _agora;
}
