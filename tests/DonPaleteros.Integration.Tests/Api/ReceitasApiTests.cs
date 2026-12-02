using System.Net;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Api.Receitas;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Integration.Tests.Api;

[Collection(BancoCollection.Nome)]
public class ReceitasApiTests(PostgresFixture banco)
{
    private readonly HttpClient _cliente = banco.CriarCliente();

    private sealed record IngredientesCoco(long Agua, long LeiteEmPo, long Acucar, long BaseDeLeite, long CocoRalado, long DoceDeLeite);

    private async Task<long> CriarIngredienteAsync(string nome, UnidadeMedida unidade = UnidadeMedida.Grama)
    {
        var resposta = await _cliente.PostarAsync("/api/ingredientes", new CriarIngredienteRequest(Unico.Nome(nome), unidade));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.LerAsync<IngredienteResponse>()).Id;
    }

    private async Task<IngredientesCoco> CriarIngredientesCocoAsync() => new(
        await CriarIngredienteAsync("Agua", UnidadeMedida.Mililitro),
        await CriarIngredienteAsync("Leche en polvo"),
        await CriarIngredienteAsync("Azúcar"),
        await CriarIngredienteAsync("Base de leche"),
        await CriarIngredienteAsync("Coco rallado"),
        await CriarIngredienteAsync("Dulce de leche"));

    // Uma receita de Coco inventada (rende 30): as quantidades reais ficam fora do Git.
    private static List<ItemReceitaRequest> ItensCoco(IngredientesCoco i, decimal acucar = 200) =>
    [
        new(i.Agua, 2000),
        new(i.LeiteEmPo, 250),
        new(i.Acucar, acucar),
        new(i.BaseDeLeite, 150),
        new(i.CocoRalado, 500),
    ];

    private async Task<ReceitaDetalheResponse> CriarCocoAsync(IngredientesCoco i, CategoriaReceita categoria = CategoriaReceita.Especiais)
    {
        var resposta = await _cliente.PostarAsync("/api/receitas",
            new CriarReceitaRequest(Unico.Nome("Coco"), categoria, 30, Pasteuriza: true, ItensCoco(i)));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<ReceitaDetalheResponse>();
    }

    private Task<HttpResponseMessage> PostarSemCorpoAsync(string url) => _cliente.PostAsync(new Uri(url, UriKind.Relative), null);

    [Fact]
    public async Task Criar_receita_devolve_a_versao_1_com_nome_e_unidade_de_cada_ingrediente()
    {
        var ingredientes = await CriarIngredientesCocoAsync();

        var receita = await CriarCocoAsync(ingredientes);

        var versao = Assert.Single(receita.Versoes);
        Assert.Equal(1, versao.Numero);
        Assert.True(versao.Ativa);
        Assert.True(versao.Pasteuriza);
        Assert.Equal(PostgresFixture.AgoraDaApi, versao.CriadaEm);
        var agua = versao.Itens.Single(i => i.IngredienteId == ingredientes.Agua);
        Assert.StartsWith("Agua", agua.Ingrediente, StringComparison.Ordinal);
        Assert.Equal(UnidadeMedida.Mililitro, agua.Unidade);
        Assert.Equal(2000m, agua.Quantidade);
    }

    [Fact]
    public async Task Calculadora_com_5_receitas_de_coco_da_150_paletas_e_multiplica_os_ingredientes()
    {
        var ingredientes = await CriarIngredientesCocoAsync();
        var receita = await CriarCocoAsync(ingredientes);

        var plano = await _cliente.ObterAsync<CalculadoraResponse>($"/api/receitas/{receita.Id}/calculadora?receitas=5");

        Assert.Equal(5, plano.QuantidadeDeReceitas);
        Assert.Equal(150, plano.RendimentoPrevisto);
        Assert.True(plano.Pasteuriza);
        Assert.Equal(10000m, plano.Itens.Single(i => i.IngredienteId == ingredientes.Agua).Quantidade);
        Assert.Equal(1000m, plano.Itens.Single(i => i.IngredienteId == ingredientes.Acucar).Quantidade);
        Assert.Equal(2500m, plano.Itens.Single(i => i.IngredienteId == ingredientes.CocoRalado).Quantidade);
    }

    [Theory]
    [InlineData("receitas=0")]
    [InlineData("receitas=-2")]
    [InlineData("")]
    public async Task Calculadora_sem_quantidade_valida_devolve_400(string consulta)
    {
        var receita = await CriarCocoAsync(await CriarIngredientesCocoAsync());

        var resposta = await _cliente.GetAsync(new Uri($"/api/receitas/{receita.Id}/calculadora?{consulta}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("Datos inválidos", (await resposta.LerAsync<Problema>()).Title);
    }

    [Fact]
    public async Task Categoria_que_nao_existe_devolve_400()
    {
        // O nome em espanhol ("Especiales") não é aceito: a API usa os nomes do domínio.
        var resposta = await _cliente.PostarAsync("/api/receitas",
            new { nome = Unico.Nome("Coco"), categoria = "Especiales", rendimentoPorReceita = 30, pasteuriza = true, itens = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Calculadora_usa_a_versao_ativa()
    {
        var ingredientes = await CriarIngredientesCocoAsync();
        var receita = await CriarCocoAsync(ingredientes);
        await _cliente.PostarAsync($"/api/receitas/{receita.Id}/versoes",
            new NovaVersaoRequest(42, true, ItensCoco(ingredientes, acucar: 350), "Mais doce"));

        var plano = await _cliente.ObterAsync<CalculadoraResponse>($"/api/receitas/{receita.Id}/calculadora?receitas=2");

        Assert.Equal(2, plano.Versao);
        Assert.Equal(84, plano.RendimentoPrevisto);
        Assert.Equal(700m, plano.Itens.Single(i => i.IngredienteId == ingredientes.Acucar).Quantidade);
    }

    [Fact]
    public async Task Historico_depois_de_duas_versoes_e_uma_reativacao()
    {
        var ingredientes = await CriarIngredientesCocoAsync();
        var receita = await CriarCocoAsync(ingredientes);

        var comRecheio = ItensCoco(ingredientes);
        comRecheio.Add(new ItemReceitaRequest(ingredientes.DoceDeLeite, 800, EtapaReceita.Recheio));
        var criacao = await _cliente.PostarAsync($"/api/receitas/{receita.Id}/versoes",
            new NovaVersaoRequest(36, true, comRecheio, "Teste com recheio"));
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);

        var reativacao = await PostarSemCorpoAsync($"/api/receitas/{receita.Id}/versoes/1/reativar");
        Assert.Equal(HttpStatusCode.OK, reativacao.StatusCode);

        var historico = await _cliente.ObterAsync<ReceitaDetalheResponse>($"/api/receitas/{receita.Id}");

        Assert.Equal([1, 2], historico.Versoes.Select(v => v.Numero));
        Assert.True(historico.Versoes[0].Ativa);
        Assert.False(historico.Versoes[1].Ativa);
        Assert.Equal("Teste com recheio", historico.Versoes[1].Motivo);
        Assert.Equal(EtapaReceita.Recheio, historico.Versoes[1].Itens.Single(i => i.IngredienteId == ingredientes.DoceDeLeite).Etapa);

        var resumo = (await _cliente.ObterAsync<List<ReceitaResumoResponse>>("/api/receitas")).Single(r => r.Id == receita.Id);
        Assert.Equal(1, resumo.VersaoAtiva);
        Assert.Equal(30, resumo.RendimentoPorReceita);
    }

    [Fact]
    public async Task Reativar_versao_que_nao_existe_devolve_404()
    {
        var receita = await CriarCocoAsync(await CriarIngredientesCocoAsync());

        var resposta = await PostarSemCorpoAsync($"/api/receitas/{receita.Id}/versoes/9/reativar");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Sabor_desativado_sai_da_lista_e_aparece_com_incluirInativas()
    {
        var receita = await CriarCocoAsync(await CriarIngredientesCocoAsync());

        var desativar = await PostarSemCorpoAsync($"/api/receitas/{receita.Id}/desativar");
        var deNovo = await PostarSemCorpoAsync($"/api/receitas/{receita.Id}/desativar");

        Assert.Equal(HttpStatusCode.OK, desativar.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deNovo.StatusCode);
        Assert.DoesNotContain(await _cliente.ObterAsync<List<ReceitaResumoResponse>>("/api/receitas"), r => r.Id == receita.Id);
        Assert.Contains(await _cliente.ObterAsync<List<ReceitaResumoResponse>>("/api/receitas?incluirInativas=true"),
            r => r.Id == receita.Id && !r.Ativa);

        Assert.Equal(HttpStatusCode.OK, (await PostarSemCorpoAsync($"/api/receitas/{receita.Id}/reativar")).StatusCode);
        Assert.Contains(await _cliente.ObterAsync<List<ReceitaResumoResponse>>("/api/receitas"), r => r.Id == receita.Id);
    }

    [Fact]
    public async Task Lista_filtra_pela_categoria()
    {
        var ingredientes = await CriarIngredientesCocoAsync();
        var especial = await CriarCocoAsync(ingredientes, CategoriaReceita.Especiais);
        var outros = await CriarCocoAsync(ingredientes, CategoriaReceita.Outros);

        var lista = await _cliente.ObterAsync<List<ReceitaResumoResponse>>("/api/receitas?categoria=Outros");

        Assert.Contains(lista, r => r.Id == outros.Id);
        Assert.DoesNotContain(lista, r => r.Id == especial.Id);
        Assert.All(lista, r => Assert.Equal(CategoriaReceita.Outros, r.Categoria));
    }

    [Fact]
    public async Task Receita_com_nome_repetido_devolve_409()
    {
        var ingredientes = await CriarIngredientesCocoAsync();
        var existente = await CriarCocoAsync(ingredientes);

        var resposta = await _cliente.PostarAsync("/api/receitas",
            new CriarReceitaRequest(existente.Nome, CategoriaReceita.Especiais, 30, true, ItensCoco(ingredientes)));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Ingrediente_que_nao_existe_devolve_400_dizendo_quais()
    {
        var ingredientes = await CriarIngredientesCocoAsync();
        var itens = ItensCoco(ingredientes);
        itens.Add(new ItemReceitaRequest(888_888, 10));
        itens.Add(new ItemReceitaRequest(999_999, 10));

        var resposta = await _cliente.PostarAsync("/api/receitas",
            new CriarReceitaRequest(Unico.Nome("Fantasma"), CategoriaReceita.Outros, 10, false, itens));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var detalhe = (await resposta.LerAsync<Problema>()).Detail;
        Assert.Contains("888888", detalhe, StringComparison.Ordinal);
        Assert.Contains("999999", detalhe, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Mesmo_ingrediente_duas_vezes_na_mesma_etapa_devolve_400()
    {
        var ingredientes = await CriarIngredientesCocoAsync();
        var itens = ItensCoco(ingredientes);
        itens.Add(new ItemReceitaRequest(ingredientes.Acucar, 50));

        var resposta = await _cliente.PostarAsync("/api/receitas",
            new CriarReceitaRequest(Unico.Nome("Dobrada"), CategoriaReceita.Outros, 10, false, itens));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Receita_sem_itens_devolve_400()
    {
        var resposta = await _cliente.PostarAsync("/api/receitas",
            new CriarReceitaRequest(Unico.Nome("Vazia"), CategoriaReceita.Outros, 10, false, null));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/receitas/999999")]
    [InlineData("GET", "/api/receitas/999999/calculadora?receitas=1")]
    [InlineData("POST", "/api/receitas/999999/desativar")]
    [InlineData("POST", "/api/receitas/999999/versoes/1/reativar")]
    public async Task Receita_que_nao_existe_devolve_404(string metodo, string url)
    {
        using var requisicao = new HttpRequestMessage(new HttpMethod(metodo), new Uri(url, UriKind.Relative));

        var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
