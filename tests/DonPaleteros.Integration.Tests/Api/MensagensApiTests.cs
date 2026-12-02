using System.Net;
using System.Net.Http.Json;
using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Api.Producao;

namespace DonPaleteros.Integration.Tests.Api;

/// <summary>
/// O que a tela mostra é o <c>detail</c> do erro: ele tem que sair em espanhol e sem o
/// "(Parameter 'x')" do .NET, de ponta a ponta.
/// </summary>
[Collection(BancoCollection.Nome)]
public class MensagensApiTests(PostgresFixture banco)
{
    private readonly HttpClient _cliente = banco.CriarCliente();

    private static async Task<Problema> ProblemaAsync(HttpResponseMessage resposta)
    {
        var problema = await resposta.LerAsync<Problema>();
        Assert.DoesNotContain("Parameter", problema.Detail, StringComparison.Ordinal);
        return problema;
    }

    [Fact]
    public async Task Nome_vazio_diz_o_que_falta()
    {
        var resposta = await _cliente.PostarAsync("/api/fornecedores", new CriarFornecedorRequest(" "));

        var problema = await ProblemaAsync(resposta);
        Assert.Equal("Datos inválidos", problema.Title);
        Assert.Equal("Falta el nombre del proveedor.", problema.Detail);
    }

    [Fact]
    public async Task Data_de_caducidad_que_nao_existe_diz_qual()
    {
        var fornecedor = await _cliente.CriarAsync<FornecedorResponse>("/api/fornecedores", new CriarFornecedorRequest(Unico.Nome("Lácteos Norte")));
        var ingrediente = await _cliente.CriarAsync<IngredienteResponse>("/api/ingredientes",
            new CriarIngredienteRequest(Unico.Nome("Leche"), Domain.MateriaPrima.UnidadeMedida.Grama));
        var produto = await _cliente.CriarAsync<ProdutoResponse>("/api/produtos", new CriarProdutoRequest(fornecedor.Id, ingrediente.Id, "Leche 26%"));

        var resposta = await _cliente.PostarAsync("/api/lotes-materia-prima",
            new CriarLoteRequest(produto.Id, "X", new ValidadeDto(2027, 2, 31), new DateOnly(2026, 10, 1)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("La fecha de caducidad 31/02/2027 no existe.", (await ProblemaAsync(resposta)).Detail);
    }

    [Fact]
    public async Task Temperatura_faltando_e_dia_repetido()
    {
        var data = Unico.Data();

        var semNevera = await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(data, [new("Cámara", -19), new("Arcón", -26)]));
        Assert.Equal("Falta la temperatura de: Nevera.", (await ProblemaAsync(semNevera)).Detail);

        await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(data, CenarioDeProducao.Temperaturas()));
        var repetido = await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(data, CenarioDeProducao.Temperaturas()));
        var problema = await ProblemaAsync(repetido);
        Assert.Equal("Regla de negocio", problema.Title);
        Assert.StartsWith("Ya hay un día de producción el ", problema.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_errado_e_json_malformado()
    {
        using var anonimo = banco.CriarClienteAnonimo();

        var login = await anonimo.PostAsJsonAsync("/api/auth/login", new LoginRequest("ninguem@teste.local", "errada-errada"));
        var problemaDoLogin = await ProblemaAsync(login);
        Assert.Equal("No autorizado", problemaDoLogin.Title);
        Assert.Equal("Correo o contraseña incorrectos.", problemaDoLogin.Detail);

        using var corpo = new StringContent("{ esto no es json", System.Text.Encoding.UTF8, "application/json");
        var malformado = await _cliente.PostAsync(new Uri("/api/fornecedores", UriKind.Relative), corpo);
        Assert.Equal("No se pudieron leer los datos enviados.", (await ProblemaAsync(malformado)).Detail);
    }

    [Fact]
    public async Task Rota_e_registro_que_nao_existem()
    {
        var rota = await _cliente.GetAsync(new Uri("/api/nao-existe", UriKind.Relative));
        var problemaDaRota = await ProblemaAsync(rota);
        Assert.Equal("No encontrado", problemaDaRota.Title);
        Assert.Equal("Esta ruta de la API no existe.", problemaDaRota.Detail);

        var receita = await _cliente.GetAsync(new Uri("/api/receitas/999999", UriKind.Relative));
        Assert.Equal("La receta 999999 no existe.", (await ProblemaAsync(receita)).Detail);
    }

    // --- Em português: o app manda Accept-Language: pt-BR quando a pessoa escolhe "Português". ---

    private static async Task<HttpResponseMessage> EmPortuguesAsync(HttpClient cliente, HttpMethod metodo, string rota, object? corpo = null)
    {
        using var requisicao = new HttpRequestMessage(metodo, new Uri(rota, UriKind.Relative));
        requisicao.Headers.AcceptLanguage.ParseAdd("pt-BR");
        if (corpo is not null)
        {
            requisicao.Content = JsonContent.Create(corpo, corpo.GetType());
        }

        return await cliente.SendAsync(requisicao);
    }

    [Fact]
    public async Task Em_portugues_erro_do_dominio_vem_traduzido_com_titulo()
    {
        var resposta = await EmPortuguesAsync(_cliente, HttpMethod.Post, "/api/fornecedores", new CriarFornecedorRequest(" "));

        var problema = await ProblemaAsync(resposta);
        Assert.Equal("Dados inválidos", problema.Title);
        Assert.Equal("Falta o nome do fornecedor.", problema.Detail);
    }

    [Fact]
    public async Task Em_portugues_erros_da_api_com_data_e_numero()
    {
        var data = Unico.Data();
        await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(data, CenarioDeProducao.Temperaturas()));

        var repetido = await EmPortuguesAsync(_cliente, HttpMethod.Post, "/api/dias-producao",
            new AbrirDiaRequest(data, CenarioDeProducao.Temperaturas()));
        var problema = await ProblemaAsync(repetido);
        Assert.Equal("Regra de negócio", problema.Title);
        Assert.Equal($"Já existe um dia de produção em {data:dd/MM/yyyy}.", problema.Detail);

        var receita = await EmPortuguesAsync(_cliente, HttpMethod.Get, "/api/receitas/999999");
        Assert.Equal("A receita 999999 não existe.", (await ProblemaAsync(receita)).Detail);

        var rota = await EmPortuguesAsync(_cliente, HttpMethod.Get, "/api/nao-existe");
        Assert.Equal("Esta rota da API não existe.", (await ProblemaAsync(rota)).Detail);
    }

    [Fact]
    public async Task Em_portugues_login_errado_e_json_malformado()
    {
        using var anonimo = banco.CriarClienteAnonimo();

        var login = await EmPortuguesAsync(anonimo, HttpMethod.Post, "/api/auth/login", new LoginRequest("ninguem@teste.local", "errada-errada"));
        var problemaDoLogin = await ProblemaAsync(login);
        Assert.Equal("Não autorizado", problemaDoLogin.Title);
        Assert.Equal("Email ou senha incorretos.", problemaDoLogin.Detail);

        using var requisicao = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/fornecedores", UriKind.Relative))
        {
            Content = new StringContent("{ isto não é json", System.Text.Encoding.UTF8, "application/json"),
        };
        requisicao.Headers.AcceptLanguage.ParseAdd("pt-BR");
        var malformado = await _cliente.SendAsync(requisicao);
        Assert.Equal("Não foi possível ler os dados enviados.", (await ProblemaAsync(malformado)).Detail);
    }

    [Fact]
    public async Task Em_portugues_o_aviso_do_dia_tambem_vem_traduzido()
    {
        var embalagem = await _cliente.CriarAsync<IngredienteResponse>("/api/ingredientes",
            new CriarIngredienteRequest(Unico.Nome("Embalagem"), Domain.MateriaPrima.UnidadeMedida.Unidade,
                Tipo: Domain.MateriaPrima.TipoIngrediente.MaterialDoDia));

        var resposta = await EmPortuguesAsync(_cliente, HttpMethod.Post, "/api/dias-producao",
            new AbrirDiaRequest(Unico.Data(), CenarioDeProducao.Temperaturas()));

        var dia = await resposta.LerAsync<DiaProducaoResponse>();
        Assert.Contains($"{embalagem.Nome} sem lote registrado: o dia abriu sem ele.", dia.Alertas);
    }

    [Fact]
    public async Task Sem_cabecalho_ou_com_idioma_que_nao_temos_fica_em_espanhol()
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/receitas/999999", UriKind.Relative));
        requisicao.Headers.AcceptLanguage.ParseAdd("de-DE");

        var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal("La receta 999999 no existe.", (await ProblemaAsync(resposta)).Detail);
    }
}
