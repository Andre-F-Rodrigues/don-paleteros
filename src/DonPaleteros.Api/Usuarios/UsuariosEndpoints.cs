using System.Security.Cryptography;
using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Api.Comum;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Infrastructure.Identidade;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Api.Usuarios;

public sealed record UsuarioResponse(long Id, string Nome, string Email, string Perfil, bool Ativo);

public sealed record CriarUsuarioRequest(string? Nome, string? Email, string? Perfil, string? Senha);

public sealed record DefinirPerfilRequest(string? Perfil);

/// <summary>Aparece uma vez só, na tela do admin, para ser entregue em mão: o app não manda email.</summary>
public sealed record SenhaProvisoriaResponse(string Senha);

/// <summary>
/// Gestão de usuários, só para o admin. Ninguém é apagado: quem sai é desativado. O último admin ativo não pode
/// ser desativado nem perder o perfil, senão ninguém mais consegue entrar na gestão.
/// </summary>
public static class UsuariosEndpoints
{
    // Sem letras e números que se confundem ao ler em voz alta ou numa tela pequena (0/O, 1/l/I).
    private const string LetrasDaSenhaProvisoria = "abcdefghjkmnpqrstuvwxyz23456789";

    public static IEndpointRouteBuilder MapUsuarios(this IEndpointRouteBuilder app)
    {
        var usuarios = app.MapGroup("/usuarios").WithTags("Usuários").RequireAuthorization(Politicas.Admin);
        usuarios.MapGet("/", Listar);
        usuarios.MapGet("/{id:long}", Obter).WithName("ObterUsuario");
        usuarios.MapPost("/", Criar);
        usuarios.MapPut("/{id:long}/perfil", DefinirPerfil);
        usuarios.MapPost("/{id:long}/desativar", Desativar);
        usuarios.MapPost("/{id:long}/reativar", Reativar);
        usuarios.MapPost("/{id:long}/senha-provisoria", GerarSenhaProvisoria);
        return app;
    }

    private static async Task<IResult> Listar(DonPaleterosDbContext db, CancellationToken ct)
    {
        var perfis = await (from up in db.UserRoles
                            join p in db.Roles on up.RoleId equals p.Id
                            select new { up.UserId, p.Name }).ToListAsync(ct);
        var perfilDe = perfis.ToLookup(p => p.UserId, p => p.Name ?? string.Empty);

        var usuarios = await db.Users.AsNoTracking()
            .OrderByDescending(u => u.Ativo).ThenBy(u => u.Nome)
            .ToListAsync(ct);
        return Results.Ok(usuarios.Select(u => new UsuarioResponse(u.Id, u.Nome, u.Email ?? string.Empty,
            perfilDe[u.Id].FirstOrDefault() ?? string.Empty, u.Ativo)));
    }

    private static async Task<IResult> Obter(long id, UserManager<Usuario> usuarios) =>
        await usuarios.FindByIdAsync(id.ToString(System.Globalization.CultureInfo.InvariantCulture)) is { } usuario
            ? Results.Ok(await DescreverAsync(usuario, usuarios))
            : NaoEncontrado(id);

    private static async Task<IResult> Criar(CriarUsuarioRequest request, UserManager<Usuario> usuarios)
    {
        var nome = Exigir.Texto(request.Nome, Chaves.FaltaNome);
        if (nome.Length > Usuario.TamanhoMaximoDoNome)
        {
            throw new DadoInvalidoException(Chaves.NomeLongo, Usuario.TamanhoMaximoDoNome);
        }

        var email = Exigir.Texto(request.Email, Chaves.FaltaEmail);
        var perfil = LerPerfil(request.Perfil);
        if (string.IsNullOrEmpty(request.Senha))
        {
            throw new DadoInvalidoException(Chaves.FaltaSenha);
        }

        var usuario = new Usuario { UserName = email, Email = email, EmailConfirmed = true, Nome = nome };
        ErrosDoIdentity.Garantir(await usuarios.CreateAsync(usuario, request.Senha));
        ErrosDoIdentity.Garantir(await usuarios.AddToRoleAsync(usuario, perfil));
        return Results.CreatedAtRoute("ObterUsuario", new { id = usuario.Id }, await DescreverAsync(usuario, usuarios));
    }

    private static async Task<IResult> DefinirPerfil(long id, DefinirPerfilRequest request, UserManager<Usuario> usuarios)
    {
        var perfil = LerPerfil(request.Perfil);
        if (await BuscarAsync(id, usuarios) is not { } usuario)
        {
            return NaoEncontrado(id);
        }

        var atuais = await usuarios.GetRolesAsync(usuario);
        if (atuais.Count == 1 && atuais[0] == perfil)
        {
            return Results.Ok(await DescreverAsync(usuario, usuarios));
        }

        if (perfil != Perfis.Admin && await EhOUltimoAdminAtivoAsync(usuario, usuarios))
        {
            throw new RegraDeNegocioException(Chaves.UltimoAdminPerfil);
        }

        ErrosDoIdentity.Garantir(await usuarios.RemoveFromRolesAsync(usuario, atuais));
        ErrosDoIdentity.Garantir(await usuarios.AddToRoleAsync(usuario, perfil));

        // O perfil vai dentro do cookie: com o carimbo novo, a sessão aberta pega o perfil novo na próxima conferência.
        ErrosDoIdentity.Garantir(await usuarios.UpdateSecurityStampAsync(usuario));
        return Results.Ok(await DescreverAsync(usuario, usuarios));
    }

    private static async Task<IResult> Desativar(long id, UserManager<Usuario> usuarios)
    {
        if (await BuscarAsync(id, usuarios) is not { } usuario)
        {
            return NaoEncontrado(id);
        }

        if (usuario.Ativo)
        {
            if (await EhOUltimoAdminAtivoAsync(usuario, usuarios))
            {
                throw new RegraDeNegocioException(Chaves.UltimoAdminDesativar);
            }

            usuario.Ativo = false;
            ErrosDoIdentity.Garantir(await usuarios.UpdateAsync(usuario));

            // Derruba as sessões abertas na próxima conferência do cookie (em até um minuto).
            ErrosDoIdentity.Garantir(await usuarios.UpdateSecurityStampAsync(usuario));
        }

        return Results.Ok(await DescreverAsync(usuario, usuarios));
    }

    private static async Task<IResult> Reativar(long id, UserManager<Usuario> usuarios)
    {
        if (await BuscarAsync(id, usuarios) is not { } usuario)
        {
            return NaoEncontrado(id);
        }

        if (!usuario.Ativo)
        {
            usuario.Ativo = true;
            ErrosDoIdentity.Garantir(await usuarios.UpdateAsync(usuario));
        }

        return Results.Ok(await DescreverAsync(usuario, usuarios));
    }

    /// <summary>
    /// Para quem esqueceu a senha. A antiga deixa de valer, as sessões abertas dessa pessoa saem, e um bloqueio
    /// por senhas erradas é desfeito, senão a senha nova só funcionaria 15 minutos depois.
    /// </summary>
    private static async Task<IResult> GerarSenhaProvisoria(long id, UserManager<Usuario> usuarios, HttpContext http)
    {
        if (await BuscarAsync(id, usuarios) is not { } usuario)
        {
            return NaoEncontrado(id);
        }

        var senha = string.Join('-', Enumerable.Range(0, 3).Select(_ => RandomNumberGenerator.GetString(LetrasDaSenhaProvisoria, 4)));
        if (await usuarios.HasPasswordAsync(usuario))
        {
            ErrosDoIdentity.Garantir(await usuarios.RemovePasswordAsync(usuario));
        }

        ErrosDoIdentity.Garantir(await usuarios.AddPasswordAsync(usuario, senha));
        ErrosDoIdentity.Garantir(await usuarios.SetLockoutEndDateAsync(usuario, null));
        ErrosDoIdentity.Garantir(await usuarios.ResetAccessFailedCountAsync(usuario));

        // A senha não pode ficar guardada em cache nenhum pelo caminho.
        http.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new SenhaProvisoriaResponse(senha));
    }

    private static Task<Usuario?> BuscarAsync(long id, UserManager<Usuario> usuarios) =>
        usuarios.FindByIdAsync(id.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static IResult NaoEncontrado(long id) => Respostas.NaoEncontrado(Chaves.UsuarioNaoExiste, id);

    private static string LerPerfil(string? perfil) =>
        Perfis.Todos.FirstOrDefault(p => p == perfil?.Trim())
            ?? throw new DadoInvalidoException(Chaves.PerfilInvalido, string.Join(", ", Perfis.Todos));

    private static async Task<bool> EhOUltimoAdminAtivoAsync(Usuario usuario, UserManager<Usuario> usuarios)
    {
        if (!usuario.Ativo || !await usuarios.IsInRoleAsync(usuario, Perfis.Admin))
        {
            return false;
        }

        var admins = await usuarios.GetUsersInRoleAsync(Perfis.Admin);
        return !admins.Any(a => a.Id != usuario.Id && a.Ativo);
    }

    private static async Task<UsuarioResponse> DescreverAsync(Usuario usuario, UserManager<Usuario> usuarios) =>
        new(usuario.Id, usuario.Nome, usuario.Email ?? string.Empty,
            (await usuarios.GetRolesAsync(usuario)).FirstOrDefault() ?? string.Empty, usuario.Ativo);
}
