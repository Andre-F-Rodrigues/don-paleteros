using System.Security.Claims;
using DonPaleteros.Api.Comum;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Infrastructure.Identidade;
using Microsoft.AspNetCore.Identity;

namespace DonPaleteros.Api.Autenticacao;

public sealed record LoginRequest(string Email, string Senha);

public sealed record UsuarioLogadoResponse(string Email, IReadOnlyList<string> Perfis, string Nome);

public sealed record TrocarSenhaRequest(string? SenhaAtual, string? NovaSenha);

public static class AutenticacaoEndpoints
{
    public static IEndpointRouteBuilder MapAutenticacao(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").WithTags("Autenticação");
        auth.MapPost("/login", Login).AllowAnonymous().RequireRateLimiting(Politicas.LimiteDeLogin);
        auth.MapPost("/logout", Logout).AllowAnonymous();
        auth.MapGet("/eu", Eu);

        // Mesmo limite do login: quem pegar um tablet logado não fica testando senhas aqui.
        auth.MapPost("/senha", TrocarSenha).RequireRateLimiting(Politicas.LimiteDeLogin);
        return app;
    }

    private static async Task<IResult> Login(LoginRequest request, UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        // A mesma resposta para email que não existe, senha errada e usuário desativado: não revela quem tem conta.
        var naoAutorizado = Respostas.NaoAutorizado(Chaves.TituloNaoAutorizado, Chaves.LoginIncorreto);

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Senha)
            || await usuarios.FindByEmailAsync(request.Email.Trim()) is not { } usuario
            || !usuario.Ativo)
        {
            return naoAutorizado;
        }

        var resultado = await entrada.PasswordSignInAsync(usuario, request.Senha, isPersistent: true, lockoutOnFailure: true);
        if (resultado.IsLockedOut)
        {
            return Respostas.NaoAutorizado(Chaves.TituloContaBloqueada, Chaves.ContaBloqueada);
        }

        return resultado.Succeeded ? Results.Ok(await DescreverAsync(usuario, usuarios)) : naoAutorizado;
    }

    private static async Task<IResult> Logout(SignInManager<Usuario> entrada)
    {
        await entrada.SignOutAsync();
        return Results.NoContent();
    }

    /// <summary>
    /// Só responde a quem está logado (a política padrão); a tela usa para saber se mostra o login. Lê do banco,
    /// e não do cookie, para o nome e o perfil estarem sempre em dia.
    /// </summary>
    private static async Task<IResult> Eu(ClaimsPrincipal principal, UserManager<Usuario> usuarios) =>
        await usuarios.GetUserAsync(principal) is { Ativo: true } usuario
            ? Results.Ok(await DescreverAsync(usuario, usuarios))
            : Results.Unauthorized();

    /// <summary>
    /// Troca a própria senha. A sessão deste aparelho continua; as dos outros aparelhos saem na próxima
    /// conferência do cookie, porque a troca muda o carimbo de segurança.
    /// </summary>
    private static async Task<IResult> TrocarSenha(
        TrocarSenhaRequest request, ClaimsPrincipal principal, UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        if (await usuarios.GetUserAsync(principal) is not { Ativo: true } usuario)
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrEmpty(request.SenhaAtual))
        {
            throw new DadoInvalidoException(Chaves.FaltaSenhaAtual);
        }

        if (string.IsNullOrEmpty(request.NovaSenha))
        {
            throw new DadoInvalidoException(Chaves.FaltaSenhaNova);
        }

        ErrosDoIdentity.Garantir(await usuarios.ChangePasswordAsync(usuario, request.SenhaAtual, request.NovaSenha));
        await entrada.RefreshSignInAsync(usuario);
        return Results.NoContent();
    }

    private static async Task<UsuarioLogadoResponse> DescreverAsync(Usuario usuario, UserManager<Usuario> usuarios) =>
        new(usuario.Email!, [.. await usuarios.GetRolesAsync(usuario)], usuario.Nome);
}
