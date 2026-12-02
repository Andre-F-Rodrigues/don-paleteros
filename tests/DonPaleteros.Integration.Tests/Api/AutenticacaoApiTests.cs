using System.Net;
using System.Net.Http.Json;
using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Api.Producao;
using DonPaleteros.Api.Receitas;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;
using DonPaleteros.Infrastructure.Identidade;

namespace DonPaleteros.Integration.Tests.Api;

[Collection(BancoCollection.Nome)]
public class AutenticacaoApiTests(PostgresFixture banco)
{
    private static string Email() => $"{Guid.NewGuid():N}@teste.local";

    private static string Senha() => Guid.NewGuid().ToString("N");

    private static Task<HttpResponseMessage> LoginAsync(HttpClient cliente, string email, string senha) =>
        cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, senha));

    [Fact]
    public async Task Sem_login_tudo_devolve_401_menos_o_health()
    {
        using var anonimo = banco.CriarClienteAnonimo();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync(new Uri("/api/fornecedores", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync(new Uri("/api/auth/eu", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.PostarAsync("/api/dias-producao", new AbrirDiaRequest(null, []))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync(new Uri("/health", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task O_primeiro_admin_nasce_da_configuracao_com_o_perfil_admin()
    {
        var eu = await banco.CriarCliente().ObterAsync<UsuarioLogadoResponse>("/api/auth/eu");

        Assert.Equal(PostgresFixture.EmailDoAdmin, eu.Email);
        Assert.Equal([Perfis.Admin], eu.Perfis);
    }

    [Fact]
    public async Task Senha_errada_e_email_que_nao_existe_dao_a_mesma_resposta()
    {
        var email = Email();
        await banco.CriarUsuarioAsync(email, Senha(), Perfis.Producao);
        using var cliente = banco.CriarClienteAnonimo();

        var senhaErrada = await LoginAsync(cliente, email, "senha-errada-de-proposito");
        var semConta = await LoginAsync(cliente, Email(), "senha-errada-de-proposito");

        Assert.Equal(HttpStatusCode.Unauthorized, senhaErrada.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, semConta.StatusCode);
        Assert.Equal((await senhaErrada.LerAsync<Problema>()).Detail, (await semConta.LerAsync<Problema>()).Detail);
    }

    [Fact]
    public async Task Cinco_senhas_erradas_bloqueiam_ate_a_senha_certa()
    {
        var email = Email();
        var senha = Senha();
        await banco.CriarUsuarioAsync(email, senha, Perfis.Producao);
        using var cliente = banco.CriarClienteAnonimo();

        for (var i = 0; i < 5; i++)
        {
            await LoginAsync(cliente, email, "senha-errada-de-proposito");
        }

        var comASenhaCerta = await LoginAsync(cliente, email, senha);

        Assert.Equal(HttpStatusCode.Unauthorized, comASenhaCerta.StatusCode);
        Assert.Equal("Cuenta bloqueada", (await comASenhaCerta.LerAsync<Problema>()).Title);
    }

    [Fact]
    public async Task Logout_encerra_a_sessao()
    {
        var email = Email();
        var senha = Senha();
        await banco.CriarUsuarioAsync(email, senha, Perfis.Producao);
        using var cliente = await banco.LogarAsync(email, senha);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync(new Uri("/api/auth/eu", UriKind.Relative))).StatusCode);

        var logout = await cliente.PostAsync(new Uri("/api/auth/logout", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(new Uri("/api/auth/eu", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task Perfil_producao_faz_o_dia_e_da_entrada_em_lote_mas_nao_cadastra_receita_nem_fornecedor()
    {
        var admin = banco.CriarCliente();
        var fornecedor = await admin.CriarAsync<FornecedorResponse>("/api/fornecedores", new CriarFornecedorRequest(Unico.Nome("Lácteos Norte")));
        var leite = await admin.CriarAsync<IngredienteResponse>("/api/ingredientes", new CriarIngredienteRequest(Unico.Nome("Leche"), UnidadeMedida.Grama));
        var produto = await admin.CriarAsync<ProdutoResponse>("/api/produtos", new CriarProdutoRequest(fornecedor.Id, leite.Id, "Leche en polvo 26%"));

        var email = Email();
        var senha = Senha();
        await banco.CriarUsuarioAsync(email, senha, Perfis.Producao);
        using var producao = await banco.LogarAsync(email, senha);

        var receita = await producao.PostarAsync("/api/receitas",
            new CriarReceitaRequest(Unico.Nome("Coco"), CategoriaReceita.Especiais, 30, true, [new(leite.Id, 250)]));
        var outroFornecedor = await producao.PostarAsync("/api/fornecedores", new CriarFornecedorRequest(Unico.Nome("Bases Italia")));
        var exigeLote = await producao.PutAsJsonAsync($"/api/ingredientes/{leite.Id}/exige-lote", new DefinirExigeLoteRequest(false), Http.Json);
        var lote = await producao.PostarAsync("/api/lotes-materia-prima",
            new CriarLoteRequest(produto.Id, "380797", new ValidadeDto(2040, 6, 2), new DateOnly(2026, 10, 13)));
        var dia = await producao.PostarAsync("/api/dias-producao", new AbrirDiaRequest(Unico.Data(), CenarioDeProducao.Temperaturas()));
        var listaDeReceitas = await producao.GetAsync(new Uri("/api/receitas", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Forbidden, receita.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, outroFornecedor.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, exigeLote.StatusCode);
        Assert.Equal(HttpStatusCode.Created, lote.StatusCode);
        Assert.Equal(HttpStatusCode.Created, dia.StatusCode);
        Assert.Equal(HttpStatusCode.OK, listaDeReceitas.StatusCode);
    }

    [Fact]
    public async Task Muitas_tentativas_de_login_por_minuto_devolvem_429()
    {
        await using var api = banco.CriarOutraApi(new Dictionary<string, string> { ["Login:TentativasPorMinuto"] = "3" });
        using var cliente = api.CreateClient();

        var respostas = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            respostas.Add((await LoginAsync(cliente, Email(), "qualquer-coisa-errada")).StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], respostas);
    }
}
