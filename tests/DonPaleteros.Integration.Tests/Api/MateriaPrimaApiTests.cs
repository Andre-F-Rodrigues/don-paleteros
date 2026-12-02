using System.Net;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Domain.MateriaPrima;

namespace DonPaleteros.Integration.Tests.Api;

[Collection(BancoCollection.Nome)]
public class MateriaPrimaApiTests(PostgresFixture banco)
{
    private readonly HttpClient _cliente = banco.CriarCliente();

    private async Task<FornecedorResponse> CriarFornecedorAsync(string nome = "Frutas Levante")
    {
        var resposta = await _cliente.PostarAsync("/api/fornecedores", new CriarFornecedorRequest(Unico.Nome(nome)));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<FornecedorResponse>();
    }

    private async Task<IngredienteResponse> CriarIngredienteAsync(string nome = "Pasta de pistacho")
    {
        var resposta = await _cliente.PostarAsync("/api/ingredientes", new CriarIngredienteRequest(Unico.Nome(nome), UnidadeMedida.Grama));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<IngredienteResponse>();
    }

    private async Task<ProdutoResponse> CriarProdutoAsync(long fornecedorId, long ingredienteId, string descricao = "Bote 1kg Pasta 100% Pistacho")
    {
        var resposta = await _cliente.PostarAsync("/api/produtos", new CriarProdutoRequest(fornecedorId, ingredienteId, descricao));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<ProdutoResponse>();
    }

    private async Task<LoteResponse> CriarLoteAsync(long produtoId, string codigo, ValidadeDto validade)
    {
        var resposta = await _cliente.PostarAsync("/api/lotes-materia-prima",
            new CriarLoteRequest(produtoId, codigo, validade, new DateOnly(2026, 9, 10)));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<LoteResponse>();
    }

    // --- Cadastros ---

    [Fact]
    public async Task Criar_fornecedor_devolve_201_com_location_que_funciona()
    {
        var nome = Unico.Nome("Bases Italia");

        var resposta = await _cliente.PostarAsync("/api/fornecedores", new CriarFornecedorRequest($"  {nome}  "));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var criado = await resposta.LerAsync<FornecedorResponse>();
        Assert.Equal(nome, criado.Nome);
        Assert.NotNull(resposta.Headers.Location);

        Assert.Equal($"/api/fornecedores/{criado.Id}", resposta.Headers.Location.AbsolutePath);
        var lido = await _cliente.ObterAsync<FornecedorResponse>(resposta.Headers.Location.AbsolutePath);
        Assert.Equal(criado, lido);
        Assert.Contains(criado, await _cliente.ObterAsync<List<FornecedorResponse>>("/api/fornecedores"));
    }

    [Fact]
    public async Task Fornecedor_com_nome_repetido_devolve_409()
    {
        var existente = await CriarFornecedorAsync("Lácteos Norte");

        var resposta = await _cliente.PostarAsync("/api/fornecedores", new CriarFornecedorRequest(existente.Nome));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("Registro repetido", (await resposta.LerAsync<Problema>()).Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Fornecedor_sem_nome_devolve_400(string nome)
    {
        var resposta = await _cliente.PostarAsync("/api/fornecedores", new CriarFornecedorRequest(nome));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("Datos inválidos", (await resposta.LerAsync<Problema>()).Title);
    }

    [Fact]
    public async Task Ingrediente_guarda_a_unidade_como_texto()
    {
        var resposta = await _cliente.PostarAsync("/api/ingredientes", new { nome = Unico.Nome("Agua"), unidade = "Mililitro" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Contains("\"unidade\":\"Mililitro\"", await resposta.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ingrediente_com_unidade_que_nao_existe_devolve_400()
    {
        var resposta = await _cliente.PostarAsync("/api/ingredientes", new { nome = Unico.Nome("Agua"), unidade = "Litro" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("Datos inválidos", (await resposta.LerAsync<Problema>()).Title);
    }

    [Fact]
    public async Task Json_malformado_devolve_400_em_problem_details_e_nao_500()
    {
        // Achado na validação manual: em Development isto virava 500.
        using var corpo = new StringContent("{ isto não é json", System.Text.Encoding.UTF8, "application/json");

        var resposta = await _cliente.PostAsync(new Uri("/api/fornecedores", UriKind.Relative), corpo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("Datos inválidos", (await resposta.LerAsync<Problema>()).Title);
    }

    [Fact]
    public async Task Produto_com_fornecedor_que_nao_existe_devolve_400_dizendo_qual()
    {
        var ingrediente = await CriarIngredienteAsync();

        var resposta = await _cliente.PostarAsync("/api/produtos", new CriarProdutoRequest(999_999, ingrediente.Id, "Qualquer"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("999999", (await resposta.LerAsync<Problema>()).Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Listar_produtos_filtra_pelo_ingrediente()
    {
        var fornecedor = await CriarFornecedorAsync("Bases Italia");
        var baseFruta = await CriarIngredienteAsync("Base de fruta");
        var baseLeite = await CriarIngredienteAsync("Base de leite");
        var frutta = await CriarProdutoAsync(fornecedor.Id, baseFruta.Id, "Base Frutta Natura / con fructosa");
        await CriarProdutoAsync(fornecedor.Id, baseLeite.Id, "Base Universale B-Free");

        var lista = await _cliente.ObterAsync<List<ProdutoResponse>>($"/api/produtos?ingredienteId={baseFruta.Id}");

        Assert.Equal([frutta], lista);
    }

    [Theory]
    [InlineData("/api/fornecedores/999999")]
    [InlineData("/api/ingredientes/999999")]
    [InlineData("/api/produtos/999999")]
    [InlineData("/api/lotes-materia-prima/999999")]
    [InlineData("/api/ingredientes/999999/lotes-disponiveis")]
    public async Task Id_que_nao_existe_devolve_404_em_problem_details(string url)
    {
        var resposta = await _cliente.GetAsync(new Uri(url, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal(404, (await resposta.LerAsync<Problema>()).Status);
    }

    // --- Lotes ---

    [Fact]
    public async Task Lote_so_com_mes_e_ano_volta_com_o_texto_da_nota()
    {
        var produto = await CriarProdutoAsync((await CriarFornecedorAsync()).Id, (await CriarIngredienteAsync()).Id);

        var lote = await CriarLoteAsync(produto.Id, "L25C003P1", new ValidadeDto(2026, 12, null));

        Assert.Equal("12/2026", lote.ValidadeTexto);
        Assert.Null(lote.Validade.Dia);
        Assert.Null(lote.EsgotadoEm);
    }

    [Fact]
    public async Task Lotes_disponiveis_vem_na_ordem_de_uso_sem_esgotados_e_vencidos()
    {
        var fornecedor = await CriarFornecedorAsync();
        var ingrediente = await CriarIngredienteAsync();
        var bote = await CriarProdutoAsync(fornecedor.Id, ingrediente.Id);
        var outroBote = await CriarProdutoAsync(fornecedor.Id, ingrediente.Id, "Bote 3kg Pasta 100% Pistacho");

        var tardio = await CriarLoteAsync(bote.Id, "tardio", new ValidadeDto(2027, 6, null));
        var cedo = await CriarLoteAsync(outroBote.Id, "cedo", new ValidadeDto(2026, 12, null));
        await CriarLoteAsync(bote.Id, "vencido", new ValidadeDto(2026, 11, 9)); // a API está em 10/11/2026
        var acabou = await CriarLoteAsync(bote.Id, "acabou", new ValidadeDto(2026, 11, 30));
        await _cliente.PostAsync(new Uri($"/api/lotes-materia-prima/{acabou.Id}/esgotar", UriKind.Relative), null);

        var disponiveis = await _cliente.ObterAsync<List<LoteDisponivelResponse>>($"/api/ingredientes/{ingrediente.Id}/lotes-disponiveis");

        Assert.Equal([cedo.Id, tardio.Id], disponiveis.Select(l => l.Id));
        Assert.Equal("Bote 3kg Pasta 100% Pistacho", disponiveis[0].Produto);
        Assert.Equal(fornecedor.Nome, disponiveis[0].Fornecedor);
    }

    [Fact]
    public async Task Esgotar_usa_a_data_de_hoje_e_esgotar_de_novo_devolve_409()
    {
        var produto = await CriarProdutoAsync((await CriarFornecedorAsync()).Id, (await CriarIngredienteAsync()).Id);
        var lote = await CriarLoteAsync(produto.Id, "25LC153", new ValidadeDto(2026, 12, null));
        var url = new Uri($"/api/lotes-materia-prima/{lote.Id}/esgotar", UriKind.Relative);

        var primeira = await _cliente.PostAsync(url, null);
        var segunda = await _cliente.PostAsync(url, null);

        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        Assert.Equal(PostgresFixture.HojeDaApi, (await primeira.LerAsync<LoteResponse>()).EsgotadoEm);
        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
        Assert.Equal("Regla de negocio", (await segunda.LerAsync<Problema>()).Title);
    }

    [Fact]
    public async Task Esgotar_lote_que_nao_existe_devolve_404()
    {
        var resposta = await _cliente.PostAsync(new Uri("/api/lotes-materia-prima/999999/esgotar", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Lote_com_dia_que_nao_existe_devolve_400()
    {
        var produto = await CriarProdutoAsync((await CriarFornecedorAsync()).Id, (await CriarIngredienteAsync()).Id);

        var resposta = await _cliente.PostarAsync("/api/lotes-materia-prima",
            new CriarLoteRequest(produto.Id, "X", new ValidadeDto(2027, 2, 31), new DateOnly(2026, 9, 10)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Lote_sem_validade_devolve_400()
    {
        var produto = await CriarProdutoAsync((await CriarFornecedorAsync()).Id, (await CriarIngredienteAsync()).Id);

        var resposta = await _cliente.PostarAsync("/api/lotes-materia-prima",
            new CriarLoteRequest(produto.Id, "X", null, new DateOnly(2026, 9, 10)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Lote_de_produto_que_nao_existe_devolve_400()
    {
        var resposta = await _cliente.PostarAsync("/api/lotes-materia-prima",
            new CriarLoteRequest(999_999, "X", new ValidadeDto(2027, 2, null), new DateOnly(2026, 9, 10)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
