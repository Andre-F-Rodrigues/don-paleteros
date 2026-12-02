using DonPaleteros.Infrastructure.Identidade;
using Microsoft.AspNetCore.Identity;

namespace DonPaleteros.Api.Autenticacao;

/// <summary>
/// Não há tela de cadastro aberta: o primeiro admin nasce na subida da API, a partir de
/// <c>Admin:Email</c> e <c>Admin:Senha</c> (user-secrets ou variáveis de ambiente), e só se o
/// banco ainda não tiver nenhum usuário. Depois disso a configuração é ignorada.
/// </summary>
public static partial class PrimeiroAdmin
{
    public static async Task GarantirAsync(IServiceProvider servicos)
    {
        using var escopo = servicos.CreateScope();
        var log = escopo.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(PrimeiroAdmin));

        try
        {
            await CriarAsync(escopo.ServiceProvider, log);
        }
#pragma warning disable CA1031 // Um banco sem migration não pode derrubar a API: o /health já mostra o problema.
        catch (Exception erro)
#pragma warning restore CA1031
        {
            LogFalhou(log, erro);
        }
    }

    private static async Task CriarAsync(IServiceProvider servicos, ILogger log)
    {
        var perfis = servicos.GetRequiredService<RoleManager<IdentityRole<long>>>();
        foreach (var perfil in Perfis.Todos)
        {
            if (!await perfis.RoleExistsAsync(perfil))
            {
                await perfis.CreateAsync(new IdentityRole<long>(perfil));
            }
        }

        var usuarios = servicos.GetRequiredService<UserManager<Usuario>>();
        if (usuarios.Users.Any())
        {
            return;
        }

        var configuracao = servicos.GetRequiredService<IConfiguration>();
        var email = configuracao["Admin:Email"];
        var senha = configuracao["Admin:Senha"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            LogSemAdmin(log);
            return;
        }

        var admin = new Usuario { UserName = email, Email = email, EmailConfirmed = true, Nome = "Administrador" };
        var criacao = await usuarios.CreateAsync(admin, senha);
        if (!criacao.Succeeded)
        {
            throw new InvalidOperationException("Não deu para criar o admin: " + string.Join(" ", criacao.Errors.Select(e => e.Description)));
        }

        await usuarios.AddToRoleAsync(admin, Perfis.Admin);
        LogCriado(log, email);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Nenhum usuário no banco e sem Admin:Email/Admin:Senha configurados: ninguém consegue logar.")]
    private static partial void LogSemAdmin(ILogger log);

    [LoggerMessage(Level = LogLevel.Information, Message = "Primeiro admin criado: {Email}.")]
    private static partial void LogCriado(ILogger log, string email);

    [LoggerMessage(Level = LogLevel.Error, Message = "Não deu para garantir os perfis e o primeiro admin. As migrations foram aplicadas?")]
    private static partial void LogFalhou(ILogger log, Exception erro);
}
