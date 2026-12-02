using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace DonPaleteros.Api.Comum;

/// <summary>
/// O que muda quando a API roda num container atrás do Caddy: as chaves do cookie num volume e o IP e o
/// esquema reais vindos do proxy. Sem configuração (desenvolvimento e testes), nada disso liga.
/// </summary>
public static class Hospedagem
{
    public const string PastaDasChaves = "DataProtection:PastaDasChaves";

    public const string RedesConfiaveis = "Proxy:RedesConfiaveis";

    public static IServiceCollection AddHospedagem(this IServiceCollection services, IConfiguration configuration, IHostEnvironment ambiente)
    {
        // O cookie de login é cifrado com estas chaves. Guardadas dentro do container, cada deploy ou restart
        // gerava chaves novas e deslogava todos os tablets; num volume, sobrevivem.
        var pasta = configuration[PastaDasChaves];
        if (!string.IsNullOrWhiteSpace(pasta))
        {
            services.AddDataProtection()
                .SetApplicationName("DonPaleteros")
                .PersistKeysToFileSystem(new DirectoryInfo(pasta));
        }
        else if (ambiente.IsProduction())
        {
            throw new InvalidOperationException(
                $"Falta '{PastaDasChaves}': sem ela, cada restart da API desloga todo mundo.");
        }

        // Só o Caddy fala com a API. Confiando apenas na rede dele, o X-Forwarded-For dá ao limite de login o
        // IP de quem está tentando (e não o do proxy), e o X-Forwarded-Proto diz que a conexão era HTTPS.
        // Um X-Forwarded-For vindo de fora dessa rede é ignorado: ninguém escapa do limite inventando um IP.
        var redes = configuration.GetSection(RedesConfiaveis).Get<string[]>() ?? [];
        if (redes.Length > 0)
        {
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var rede in redes)
                {
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(rede));
                }
            });
        }

        return services;
    }

    /// <summary>Antes de tudo: o resto do pipeline (login, limite, cookie) já vê o IP e o esquema reais.</summary>
    public static IApplicationBuilder UseHospedagem(this IApplicationBuilder app, IConfiguration configuration)
    {
        var redes = configuration.GetSection(RedesConfiaveis).Get<string[]>() ?? [];
        return redes.Length > 0 ? app.UseForwardedHeaders() : app;
    }
}
