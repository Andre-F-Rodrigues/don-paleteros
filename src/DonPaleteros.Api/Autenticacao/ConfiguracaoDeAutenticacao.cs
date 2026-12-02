using System.Threading.RateLimiting;
using DonPaleteros.Infrastructure.Identidade;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace DonPaleteros.Api.Autenticacao;

public static class Politicas
{
    public const string Admin = "Admin";

    public const string LimiteDeLogin = "login";
}

/// <summary>
/// Login por cookie, e não por JWT: o Angular é servido pela própria API, na mesma origem, então
/// um cookie HttpOnly e SameSite=Strict fica fora do alcance de JavaScript e de outros sites, e o
/// tablet não guarda token nenhum.
/// </summary>
public static class ConfiguracaoDeAutenticacao
{
    public const int TamanhoMinimoDaSenha = 10;

    public static readonly TimeSpan IntervaloDeConferenciaDaSessao = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddAutenticacao(this IServiceCollection services, IConfiguration configuration, IHostEnvironment ambiente)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();

        services.AddIdentityCore<Usuario>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // Comprimento em vez de regras de símbolo: uma frase longa é mais forte e mais fácil de lembrar.
                options.Password.RequiredLength = TamanhoMinimoDaSenha;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireDigit = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<long>>()
            .AddEntityFrameworkStores<DonPaleterosDbContext>()
            .AddSignInManager();

        // O cookie é conferido de novo contra o banco a cada minuto (o padrão é 30): um usuário desativado,
        // com a senha trocada ou com outro perfil sai ou muda logo, e não meia hora depois.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = IntervaloDeConferenciaDaSessao);

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "don_paleteros";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = ambiente.IsProduction() ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;

            // O tablet fica na cozinha: 30 dias, renovados a cada uso, para ninguém logar todo dia.
            options.ExpireTimeSpan = TimeSpan.FromDays(30);
            options.SlidingExpiration = true;

            // É uma API: responde 401 e 403, sem redirecionar para uma página de login que não existe.
            options.Events.OnRedirectToLogin = contexto => Responder(contexto.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = contexto => Responder(contexto.Response, StatusCodes.Status403Forbidden);
        });

        services.AddAuthorizationBuilder()
            // Tudo exige login, a não ser o que for marcado como aberto (o /health e o próprio login).
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Politicas.Admin, politica => politica.RequireRole(Perfis.Admin));

        var tentativasPorMinuto = configuration.GetValue("Login:TentativasPorMinuto", 10);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Por IP. Atrás do Caddy, é o IP real de quem tenta, vindo do X-Forwarded-For (ver Hospedagem).
            options.AddPolicy(Politicas.LimiteDeLogin, contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = tentativasPorMinuto, Window = TimeSpan.FromMinutes(1) }));
        });

        return services;
    }

    private static Task Responder(HttpResponse resposta, int status)
    {
        resposta.StatusCode = status;
        return Task.CompletedTask;
    }
}
