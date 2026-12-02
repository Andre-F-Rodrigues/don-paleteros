using System.Globalization;
using System.Net;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Api.Producao;
using DonPaleteros.Api.Receitas;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Integration.Tests.Api;

[Collection(BancoCollection.Nome)]
public class ProducaoApiTests(PostgresFixture banco)
{
    private readonly HttpClient _cliente = banco.CriarCliente();

    private const string MotivoValido = "A pasteurizadora quebrou hoje de manhã";

    private static readonly string[] Limpeza =
        ["Báscula", "Mesas", "Utensilios", "Pasteurizador", "Batidora", "Línea de envasado", "Suelos", "Moldes", "Lavavajillas", "Microondas", "Office"];

    private static List<TemperaturaRequest> Temperaturas() => CenarioDeProducao.Temperaturas();

    private Task<CenarioDeProducao> CriarCenarioAsync() => CenarioDeProducao.CriarAsync(_cliente);

    private Task<T> CriarAsync<T>(string url, object corpo) => _cliente.CriarAsync<T>(url, corpo);

    private Task<LoteResponse> CriarLoteAsync(long ingrediente, long fornecedor, string codigo, ValidadeDto validade) =>
        _cliente.CriarLoteAsync(ingrediente, fornecedor, codigo, validade);

    private static string Rota(DateOnly data) => CenarioDeProducao.Rota(data);

    private async Task<DateOnly> AbrirDiaAsync()
    {
        var data = Unico.Data();
        var resposta = await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(data, Temperaturas()));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return data;
    }

    private Task<HttpResponseMessage> IniciarAsync(DateOnly data, long receita, int receitas, params LoteEscolhidoRequest[] lotes) =>
        _cliente.PostarAsync($"/api/dias-producao/{Rota(data)}/sabores", new IniciarSaborRequest(receita, receitas, lotes));

    private Task<HttpResponseMessage> PostarAsync(DateOnly data, string resto, object corpo) =>
        _cliente.PostarAsync($"/api/dias-producao/{Rota(data)}/{resto}", corpo);

    // --- O dia inteiro ---

    [Fact]
    public async Task Um_dia_inteiro_do_comeco_ao_fim()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();

        // Coco com o leite que vence depois (fora da ordem) e a água omitida (sem lote).
        var coco = await IniciarAsync(data, c.Coco, 5, new LoteEscolhidoRequest(c.Leite, c.LeiteQueVenceDepois.Id));
        Assert.Equal(HttpStatusCode.Created, coco.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostarAsync(data, "sabores/1/pasteurizacao", new RegistrarPasteurizacaoRequest(true, null))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostarAsync(data, "sabores/1/finalizar", new FinalizarSaborRequest(147))).StatusCode);

        var maracuya = await IniciarAsync(data, c.Maracuya, 2, new LoteEscolhidoRequest(c.Polpa, c.LotePolpa.Id));
        Assert.Equal(HttpStatusCode.Created, maracuya.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostarAsync(data, "sabores/2/ph", new RegistrarPhRequest(4.1m, null))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostarAsync(data, "sabores/2/finalizar", new FinalizarSaborRequest(48))).StatusCode);

        var fechar = await PostarAsync(data, "fechar", new FecharDiaRequest(Limpeza));
        Assert.Equal(HttpStatusCode.OK, fechar.StatusCode);

        var dia = await _cliente.ObterAsync<DiaProducaoResponse>($"/api/dias-producao/{Rota(data)}");
        Assert.Equal(StatusDiaProducao.Fechado, dia.Status);
        Assert.Equal($"L{data.DayOfYear}", dia.CodigoLote);
        Assert.Equal($"{data.Month:00}/{data.Year + 1}", dia.ValidadeProduto);
        Assert.Equal(3, dia.Temperaturas.Count);
        Assert.Equal(Limpeza.Length, dia.ItensLimpos.Count);

        var saborCoco = dia.Sabores.Single(s => s.Numero == 1);
        Assert.Equal(150, saborCoco.RendimentoPrevisto);
        Assert.Equal(147, saborCoco.QuantidadeProduzida);
        Assert.Equal(StatusPasteurizacao.Feita, saborCoco.Pasteurizacao);
        var leite = saborCoco.Lotes.Single(l => l.IngredienteId == c.Leite);
        Assert.Equal("LEITE-DEPOIS", leite.Codigo);
        Assert.True(leite.ForaDaOrdemSugerida);
        Assert.True(saborCoco.Lotes.Single(l => l.IngredienteId == c.Agua).SemLote);

        var saborMaracuya = dia.Sabores.Single(s => s.Numero == 2);
        Assert.Equal(4.1m, saborMaracuya.Ph);
        Assert.False(saborMaracuya.Lotes.Single(l => l.IngredienteId == c.Polpa).ForaDaOrdemSugerida);

        var porLote = await _cliente.ObterAsync<List<DiaProducaoResumoResponse>>($"/api/dias-producao?lote=l{data.DayOfYear}");
        Assert.Contains(porLote, d => d.Data == data && d.Sabores == 2);
    }

    [Fact]
    public async Task Configuracao_traz_os_equipamentos_e_a_limpeza()
    {
        var configuracao = await _cliente.ObterAsync<ConfiguracaoProducaoResponse>("/api/producao/configuracao");

        Assert.Equal(["Cámara", "Arcón", "Nevera"], configuracao.Equipamentos);
        Assert.Equal(Limpeza, configuracao.Limpeza);
        Assert.Equal("45 min, 85 °C", configuracao.PasteurizacaoPadrao);
    }

    // --- Abrir ---

    [Fact]
    public async Task Abrir_sem_a_temperatura_de_um_equipamento_devolve_400_dizendo_qual()
    {
        var resposta = await _cliente.PostarAsync("/api/dias-producao",
            new AbrirDiaRequest(Unico.Data(), [new("Cámara", -19), new("arcón", -26)]));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("Nevera", (await resposta.LerAsync<Problema>()).Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Abrir_o_mesmo_dia_duas_vezes_devolve_409()
    {
        var data = await AbrirDiaAsync();

        var resposta = await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(data, Temperaturas()));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Abrir_sem_data_usa_hoje_em_Madrid_e_aparece_na_tela_de_hoje()
    {
        // O único teste que mexe no dia de "hoje" (10/11/2026 na API dos testes): o banco é compartilhado.
        var antes = await _cliente.ObterAsync<HojeResponse>("/api/producao/hoje");

        var resposta = await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(null, Temperaturas()));
        var depois = await _cliente.ObterAsync<HojeResponse>("/api/producao/hoje");

        Assert.Equal(PostgresFixture.HojeDaApi, antes.Data);
        Assert.Null(antes.Dia);
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Equal(PostgresFixture.HojeDaApi, (await resposta.LerAsync<DiaProducaoResponse>()).Data);
        Assert.Equal(PostgresFixture.HojeDaApi, depois.Dia?.Data);
    }

    [Fact]
    public async Task Rota_da_api_que_nao_existe_devolve_404()
    {
        var resposta = await _cliente.GetAsync(new Uri("/api/nao-existe", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Abrir_anota_o_lote_em_uso_do_palito_e_avisa_do_material_sem_lote()
    {
        var fornecedor = (await CriarAsync<FornecedorResponse>("/api/fornecedores", new CriarFornecedorRequest(Unico.Nome("Palitos")))).Id;
        var palito = await CriarAsync<IngredienteResponse>("/api/ingredientes",
            new CriarIngredienteRequest(Unico.Nome("Palito"), UnidadeMedida.Unidade, Tipo: TipoIngrediente.MaterialDoDia));
        var embalagem = await CriarAsync<IngredienteResponse>("/api/ingredientes",
            new CriarIngredienteRequest(Unico.Nome("Embalagem"), UnidadeMedida.Unidade, Tipo: TipoIngrediente.MaterialDoDia));
        await CriarLoteAsync(palito.Id, fornecedor, "BSE 25-5337/035", new ValidadeDto(2040, 1, null));

        var resposta = await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(Unico.Data(), Temperaturas()));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var dia = await resposta.LerAsync<DiaProducaoResponse>();
        Assert.Equal("BSE 25-5337/035", dia.Materiais.Single(m => m.IngredienteId == palito.Id).Codigo);
        Assert.DoesNotContain(dia.Materiais, m => m.IngredienteId == embalagem.Id);
        Assert.Contains(dia.Alertas, a => a.Contains(embalagem.Nome, StringComparison.Ordinal));
    }

    // --- Preparo ---

    [Fact]
    public async Task Preparo_traz_a_calculadora_e_o_lote_sugerido_de_cada_ingrediente()
    {
        var c = await CriarCenarioAsync();

        var preparo = await _cliente.ObterAsync<PreparoResponse>($"/api/receitas/{c.Coco}/preparo?receitas=5&data=2030-06-01");

        Assert.Equal(150, preparo.RendimentoPrevisto);
        Assert.Equal(1250m, preparo.Itens.Single(i => i.IngredienteId == c.Leite).Quantidade);
        var leite = preparo.Lotes.Single(l => l.IngredienteId == c.Leite);
        Assert.True(leite.ExigeLote);
        Assert.Equal(c.LeiteQueVenceAntes.Id, leite.LoteSugeridoId);
        Assert.Equal([c.LeiteQueVenceAntes.Id, c.LeiteQueVenceDepois.Id], leite.Disponiveis.Select(l => l.Id));
        var agua = preparo.Lotes.Single(l => l.IngredienteId == c.Agua);
        Assert.False(agua.ExigeLote);
        Assert.Null(agua.LoteSugeridoId);
    }

    // --- Erros do sabor ---

    [Fact]
    public async Task Sabor_sem_o_lote_de_um_ingrediente_que_exige_devolve_409()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();

        var resposta = await IniciarAsync(data, c.Coco, 1);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Contains(c.Leite.ToString(CultureInfo.InvariantCulture), (await resposta.LerAsync<Problema>()).Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sabor_com_lote_que_nao_existe_devolve_400()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();

        var resposta = await IniciarAsync(data, c.Coco, 1, new LoteEscolhidoRequest(c.Leite, 999_999));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Sabor_com_lote_de_outro_ingrediente_devolve_400()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();

        var resposta = await IniciarAsync(data, c.Coco, 1, new LoteEscolhidoRequest(c.Leite, c.LotePolpa.Id));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Sabor_com_lote_esgotado_devolve_409()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();
        await _cliente.PostAsync(new Uri($"/api/lotes-materia-prima/{c.LeiteQueVenceAntes.Id}/esgotar", UriKind.Relative), null);

        var resposta = await IniciarAsync(data, c.Coco, 1, new LoteEscolhidoRequest(c.Leite, c.LeiteQueVenceAntes.Id));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Sabor_de_receita_que_nao_existe_devolve_400()
    {
        var data = await AbrirDiaAsync();

        var resposta = await IniciarAsync(data, 999_999, 1);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Pular_a_pasteurizacao_com_motivo_curto_devolve_400_e_com_motivo_valido_passa()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();
        await IniciarAsync(data, c.Coco, 1, new LoteEscolhidoRequest(c.Leite, c.LeiteQueVenceAntes.Id));

        var curto = await PostarAsync(data, "sabores/1/pasteurizacao", new RegistrarPasteurizacaoRequest(false, "quebrou"));
        var valido = await PostarAsync(data, "sabores/1/pasteurizacao", new RegistrarPasteurizacaoRequest(false, MotivoValido));

        Assert.Equal(HttpStatusCode.BadRequest, curto.StatusCode);
        Assert.Equal(HttpStatusCode.OK, valido.StatusCode);
        var dia = await valido.LerAsync<DiaProducaoResponse>();
        Assert.Equal(MotivoValido, dia.Sabores.Single().MotivoSemPasteurizacao);
    }

    [Fact]
    public async Task Ph_acima_de_5_e_meio_sem_justificativa_devolve_400()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();
        await IniciarAsync(data, c.Maracuya, 1, new LoteEscolhidoRequest(c.Polpa, c.LotePolpa.Id));

        var resposta = await PostarAsync(data, "sabores/1/ph", new RegistrarPhRequest(5.8m, null));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Ph_numa_receita_pasteurizada_devolve_409()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();
        await IniciarAsync(data, c.Coco, 1, new LoteEscolhidoRequest(c.Leite, c.LeiteQueVenceAntes.Id));

        var resposta = await PostarAsync(data, "sabores/1/ph", new RegistrarPhRequest(4m, null));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Finalizar_sem_a_pasteurizacao_devolve_409()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();
        await IniciarAsync(data, c.Coco, 1, new LoteEscolhidoRequest(c.Leite, c.LeiteQueVenceAntes.Id));

        var resposta = await PostarAsync(data, "sabores/1/finalizar", new FinalizarSaborRequest(40));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Fechar_com_sabor_em_andamento_ou_sem_toda_a_limpeza_devolve_409()
    {
        var c = await CriarCenarioAsync();
        var data = await AbrirDiaAsync();
        await IniciarAsync(data, c.Coco, 1, new LoteEscolhidoRequest(c.Leite, c.LeiteQueVenceAntes.Id));

        var comSaborAberto = await PostarAsync(data, "fechar", new FecharDiaRequest(Limpeza));
        await PostarAsync(data, "sabores/1/pasteurizacao", new RegistrarPasteurizacaoRequest(true, null));
        await PostarAsync(data, "sabores/1/finalizar", new FinalizarSaborRequest(40));
        var semLimpeza = await PostarAsync(data, "fechar", new FecharDiaRequest(["Mesas"]));

        Assert.Equal(HttpStatusCode.Conflict, comSaborAberto.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, semLimpeza.StatusCode);
        Assert.Contains("Pasteurizador", (await semLimpeza.LerAsync<Problema>()).Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leva_que_nao_existe_devolve_404()
    {
        var data = await AbrirDiaAsync();

        var resposta = await PostarAsync(data, "sabores/9/finalizar", new FinalizarSaborRequest(40));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Theory]
    [InlineData("/api/dias-producao/2099-01-01")]
    [InlineData("/api/receitas/999999/preparo?receitas=1")]
    public async Task Dia_ou_receita_que_nao_existe_devolve_404(string url)
    {
        var resposta = await _cliente.GetAsync(new Uri(url, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Data_invalida_na_rota_devolve_400()
    {
        var resposta = await _cliente.GetAsync(new Uri("/api/dias-producao/2026-13-40", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    // --- Ingrediente ---

    [Fact]
    public async Task Desligar_o_lote_da_agua_que_ja_existe()
    {
        var agua = await CriarAsync<IngredienteResponse>("/api/ingredientes", new CriarIngredienteRequest(Unico.Nome("Agua"), UnidadeMedida.Mililitro));
        Assert.True(agua.ExigeLote);

        using var corpo = System.Net.Http.Json.JsonContent.Create(new DefinirExigeLoteRequest(false), options: Http.Json);
        var resposta = await _cliente.PutAsync(new Uri($"/api/ingredientes/{agua.Id}/exige-lote", UriKind.Relative), corpo);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.False((await _cliente.ObterAsync<IngredienteResponse>($"/api/ingredientes/{agua.Id}")).ExigeLote);
    }
}
