using System.Net;
using System.Net.Http.Json;
using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Api.Usuarios;
using DonPaleteros.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DonPaleteros.Integration.Tests.Api;

[Collection(BancoCollection.Nome)]
public sealed class UsuariosApiTests(PostgresFixture banco) : IAsyncDisposable
{
    private readonly HttpClient _admin = banco.CriarCliente();
    private readonly List<IAsyncDisposable> _descartar = [];

    private static string Email() => $"{Guid.NewGuid():N}@teste.local";

    private static string Senha() => Guid.NewGuid().ToString("N");

    private static Task<HttpResponseMessage> LoginAsync(HttpClient cliente, string email, string senha) =>
        cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, senha));

    private static async Task<UsuarioResponse> CriarAsync(HttpClient admin, string email, string senha, string perfil = Perfis.Producao, string nome = "Rosa")
    {
        var resposta = await admin.PostarAsync("/api/usuarios", new CriarUsuarioRequest(nome, email, perfil, senha));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<UsuarioResponse>();
    }

    private static Task<HttpResponseMessage> PostarSemCorpoAsync(HttpClient cliente, string url) =>
        cliente.PostAsync(new Uri(url, UriKind.Relative), null);

    private static Task<HttpStatusCode> StatusDoEuAsync(HttpClient cliente) => StatusDeAsync(cliente, "/api/auth/eu");

    private static async Task<HttpStatusCode> StatusDeAsync(HttpClient cliente, string url) =>
        (await cliente.GetAsync(new Uri(url, UriKind.Relative))).StatusCode;

    /// <summary>
    /// Uma API num banco só dela, com um admin só: a regra do último admin não dá para testar no banco
    /// compartilhado, onde cada teste cria os seus.
    /// </summary>
    private async Task<(ApiFactory Api, HttpClient Admin, UsuarioLogadoResponse Eu)> ApiComBancoProprioAsync(TimeProvider tempo)
    {
        var conexao = new NpgsqlConnectionStringBuilder(banco.ConnectionString) { Database = $"usuarios_{Guid.NewGuid():N}" }.ConnectionString;
        await using (var contexto = banco.CriarContexto(conexao))
        {
            await contexto.Database.MigrateAsync();
        }

        var email = Email();
        var senha = Senha();
        var api = new ApiFactory(conexao, tempo, new Dictionary<string, string>
        {
            ["Admin:Email"] = email,
            ["Admin:Senha"] = senha,
            ["Login:TentativasPorMinuto"] = "100000",
        });
        _descartar.Add(api);

        var admin = api.CreateClient();
        var login = await LoginAsync(admin, email, senha);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return (api, admin, await login.LerAsync<UsuarioLogadoResponse>());
    }

    // --- Criar e listar ---

    [Fact]
    public async Task Admin_cria_um_usuario_que_entra_com_o_nome_e_o_perfil()
    {
        var email = Email();
        var senha = Senha();

        var criado = await CriarAsync(_admin, $"  {email} ", senha, nome: " Rosa ");

        Assert.Equal(("Rosa", email, Perfis.Producao, true), (criado.Nome, criado.Email, criado.Perfil, criado.Ativo));
        using var cliente = banco.CriarClienteAnonimo();
        var login = await LoginAsync(cliente, email, senha);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var eu = await cliente.ObterAsync<UsuarioLogadoResponse>("/api/auth/eu");
        Assert.Equal(("Rosa", email), (eu.Nome, eu.Email));
        Assert.Equal([Perfis.Producao], eu.Perfis);

        var lista = await _admin.ObterAsync<List<UsuarioResponse>>("/api/usuarios");
        Assert.Contains(lista, u => u.Id == criado.Id && u.Perfil == Perfis.Producao);
    }

    [Fact]
    public async Task Email_repetido_mesmo_com_outras_maiusculas_da_409()
    {
        var email = Email();
        await CriarAsync(_admin, email, Senha());

        var resposta = await _admin.PostarAsync("/api/usuarios", new CriarUsuarioRequest("Otra", email.ToUpperInvariant(), Perfis.Producao, Senha()));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("Ya existe un usuario con ese correo.", (await resposta.LerAsync<Problema>()).Detail);
    }

    public static TheoryData<string?, string?, string?, string?, string> DadosInvalidos => new()
    {
        { " ", "a@teste.local", Perfis.Producao, "senha-longa-1", "Falta el nombre." },
        { "Rosa", null, Perfis.Producao, "senha-longa-1", "Falta el correo." },
        { "Rosa", "isto não é email", Perfis.Producao, "senha-longa-1", "El correo no es válido." },
        { "Rosa", "b@teste.local", "Gerente", "senha-longa-1", "El perfil debe ser uno de estos: Admin, Producao." },
        { "Rosa", "c@teste.local", Perfis.Producao, null, "Falta la contraseña." },
        { "Rosa", "d@teste.local", Perfis.Producao, "curta", "La contraseña debe tener al menos 10 caracteres." },
        { new string('x', 101), "e@teste.local", Perfis.Producao, "senha-longa-1", "El nombre puede tener como máximo 100 caracteres." },
    };

    [Theory]
    [MemberData(nameof(DadosInvalidos))]
    public async Task Dados_invalidos_dao_400_em_espanhol(string? nome, string? email, string? perfil, string? senha, string mensagem)
    {
        var resposta = await _admin.PostarAsync("/api/usuarios", new CriarUsuarioRequest(nome, email, perfil, senha));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(mensagem, (await resposta.LerAsync<Problema>()).Detail);
    }

    [Fact]
    public async Task Producao_nao_mexe_em_usuarios()
    {
        var email = Email();
        var senha = Senha();
        await banco.CriarUsuarioAsync(email, senha, Perfis.Producao);
        using var producao = await banco.LogarAsync(email, senha);

        Assert.Equal(HttpStatusCode.Forbidden, (await producao.GetAsync(new Uri("/api/usuarios", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await producao.PostarAsync("/api/usuarios", new CriarUsuarioRequest("X", Email(), Perfis.Admin, Senha()))).StatusCode);
    }

    [Fact]
    public async Task Id_que_nao_existe_da_404()
    {
        var resposta = await PostarSemCorpoAsync(_admin, "/api/usuarios/999999/desativar");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("El usuario 999999 no existe.", (await resposta.LerAsync<Problema>()).Detail);
    }

    // --- Desativar ---

    [Fact]
    public async Task Desativado_nao_entra_e_reativado_volta_a_entrar()
    {
        var email = Email();
        var senha = Senha();
        var usuario = await CriarAsync(_admin, email, senha);
        using var cliente = banco.CriarClienteAnonimo();

        var desativado = await (await PostarSemCorpoAsync(_admin, $"/api/usuarios/{usuario.Id}/desativar")).LerAsync<UsuarioResponse>();
        var loginDesativado = await LoginAsync(cliente, email, senha);

        Assert.False(desativado.Ativo);
        Assert.Equal(HttpStatusCode.Unauthorized, loginDesativado.StatusCode);
        Assert.Equal("Correo o contraseña incorrectos.", (await loginDesativado.LerAsync<Problema>()).Detail);

        await PostarSemCorpoAsync(_admin, $"/api/usuarios/{usuario.Id}/reativar");
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(cliente, email, senha)).StatusCode);
    }

    [Fact]
    public async Task Desativar_derruba_a_sessao_aberta_em_ate_um_minuto()
    {
        var relogio = new RelogioAjustavel(PostgresFixture.AgoraDaApi);
        var (api, admin, _) = await ApiComBancoProprioAsync(relogio);
        var email = Email();
        var senha = Senha();
        var usuario = await CriarAsync(admin, email, senha);
        using var tablet = api.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(tablet, email, senha)).StatusCode);

        await PostarSemCorpoAsync(admin, $"/api/usuarios/{usuario.Id}/desativar");

        // O /auth/eu lê do banco e já recusa; é ele que a tela consulta para saber se mostra o login.
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusDoEuAsync(tablet));

        // As outras rotas confiam no cookie até o minuto passar, quando ele é conferido de novo contra o banco.
        relogio.Avancar(TimeSpan.FromSeconds(30));
        Assert.Equal(HttpStatusCode.OK, await StatusDeAsync(tablet, "/api/receitas"));
        relogio.Avancar(TimeSpan.FromSeconds(31));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusDeAsync(tablet, "/api/receitas"));
    }

    [Fact]
    public async Task O_ultimo_admin_ativo_nao_pode_ser_desativado_nem_perder_o_perfil()
    {
        var (_, admin, eu) = await ApiComBancoProprioAsync(new TempoFixo(PostgresFixture.AgoraDaApi));
        var lista = await admin.ObterAsync<List<UsuarioResponse>>("/api/usuarios");
        var unico = Assert.Single(lista);
        Assert.Equal((eu.Email, "Administrador", Perfis.Admin), (unico.Email, unico.Nome, unico.Perfil));

        var desativar = await PostarSemCorpoAsync(admin, $"/api/usuarios/{unico.Id}/desativar");
        var rebaixar = await admin.PutAsJsonAsync($"/api/usuarios/{unico.Id}/perfil", new DefinirPerfilRequest(Perfis.Producao));

        Assert.Equal(HttpStatusCode.Conflict, desativar.StatusCode);
        Assert.Equal("No se puede desactivar al último administrador activo.", (await desativar.LerAsync<Problema>()).Detail);
        Assert.Equal(HttpStatusCode.Conflict, rebaixar.StatusCode);
        Assert.Equal("No se puede quitar el perfil de administrador al último administrador activo.", (await rebaixar.LerAsync<Problema>()).Detail);

        // Com um segundo admin, o primeiro pode sair; e aí o segundo vira o último.
        var segundo = await CriarAsync(admin, Email(), Senha(), Perfis.Admin);
        Assert.Equal(HttpStatusCode.OK, (await PostarSemCorpoAsync(admin, $"/api/usuarios/{unico.Id}/desativar")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostarSemCorpoAsync(admin, $"/api/usuarios/{segundo.Id}/desativar")).StatusCode);
    }

    // --- Perfil ---

    [Fact]
    public async Task Trocar_o_perfil_vale_no_proximo_login()
    {
        var email = Email();
        var senha = Senha();
        var usuario = await CriarAsync(_admin, email, senha);

        var resposta = await _admin.PutAsJsonAsync($"/api/usuarios/{usuario.Id}/perfil", new DefinirPerfilRequest(Perfis.Admin));

        Assert.Equal(Perfis.Admin, (await resposta.LerAsync<UsuarioResponse>()).Perfil);
        using var cliente = await banco.LogarAsync(email, senha);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync(new Uri("/api/usuarios", UriKind.Relative))).StatusCode);
    }

    // --- Senhas ---

    [Fact]
    public async Task Trocar_a_propria_senha_exige_a_atual_e_mantem_a_sessao()
    {
        var email = Email();
        var senha = Senha();
        await CriarAsync(_admin, email, senha);
        using var cliente = await banco.LogarAsync(email, senha);
        var nova = Senha();

        var errada = await cliente.PostarAsync("/api/auth/senha", new TrocarSenhaRequest("nao-e-essa-senha", nova));
        var curta = await cliente.PostarAsync("/api/auth/senha", new TrocarSenhaRequest(senha, "curta"));
        var certa = await cliente.PostarAsync("/api/auth/senha", new TrocarSenhaRequest(senha, nova));

        Assert.Equal("La contraseña actual no es correcta.", (await errada.LerAsync<Problema>()).Detail);
        Assert.Equal("La contraseña debe tener al menos 10 caracteres.", (await curta.LerAsync<Problema>()).Detail);
        Assert.Equal(HttpStatusCode.NoContent, certa.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await StatusDoEuAsync(cliente));
        using var outro = banco.CriarClienteAnonimo();
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(outro, email, senha)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(outro, email, nova)).StatusCode);
    }

    [Fact]
    public async Task Senha_provisoria_substitui_a_antiga_e_desbloqueia_a_conta()
    {
        var email = Email();
        var senha = Senha();
        var usuario = await CriarAsync(_admin, email, senha);
        using var cliente = banco.CriarClienteAnonimo();
        for (var i = 0; i < 5; i++)
        {
            await LoginAsync(cliente, email, "senha-errada-de-proposito");
        }

        var resposta = await PostarSemCorpoAsync(_admin, $"/api/usuarios/{usuario.Id}/senha-provisoria");

        Assert.Equal("no-store", resposta.Headers.CacheControl?.ToString());
        var provisoria = (await resposta.LerAsync<SenhaProvisoriaResponse>()).Senha;
        Assert.Matches("^[a-z2-9]{4}-[a-z2-9]{4}-[a-z2-9]{4}$", provisoria);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(cliente, email, senha)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(cliente, email, provisoria)).StatusCode);
    }

    // --- Migration ---

    [Fact]
    public async Task Usuario_de_antes_da_migration_fica_ativo_e_com_o_email_como_nome()
    {
        // A migration NomeEAtivoDoUsuario preenche o nome à mão: o EF deixaria "".
        var conexao = new NpgsqlConnectionStringBuilder(banco.ConnectionString) { Database = $"migracao_{Guid.NewGuid():N}" }.ConnectionString;
        await using var contexto = banco.CriarContexto(conexao);
        var migrator = contexto.GetService<IMigrator>();

        await migrator.MigrateAsync("20261111212751_Usuarios");
        await contexto.Database.ExecuteSqlRawAsync("""
            INSERT INTO usuarios (user_name, email, email_confirmed, phone_number_confirmed, two_factor_enabled, lockout_enabled, access_failed_count)
            VALUES ('antigo@teste.local', 'antigo@teste.local', true, false, false, true, 0)
            """);
        await migrator.MigrateAsync();

        var antigo = await contexto.Users.AsNoTracking().SingleAsync();
        Assert.Equal(("antigo@teste.local", true), (antigo.Nome, antigo.Ativo));

        await contexto.Database.EnsureDeletedAsync();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var item in _descartar)
        {
            await item.DisposeAsync();
        }
    }
}
