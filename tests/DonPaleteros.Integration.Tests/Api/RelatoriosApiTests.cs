using System.Net;
using ClosedXML.Excel;
using DonPaleteros.Api.Producao;

namespace DonPaleteros.Integration.Tests.Api;

[Collection(BancoCollection.Nome)]
public class RelatoriosApiTests(PostgresFixture banco)
{
    private readonly HttpClient _cliente = banco.CriarCliente();

    private const string SemPasteurizar = "A pasteurizadora quebrou hoje de manhã";
    private const string PhAlto = "Polpa nova, conferido com o fornecedor";

    private static readonly string[] Limpeza =
        ["Báscula", "Mesas", "Utensilios", "Pasteurizador", "Batidora", "Línea de envasado", "Suelos", "Moldes", "Lavavajillas", "Microondas", "Office"];

    private async Task<HttpResponseMessage> PostarAsync(DateOnly data, string resto, object corpo)
    {
        var resposta = await _cliente.PostarAsync($"/api/dias-producao/{CenarioDeProducao.Rota(data)}/{resto}", corpo);
        Assert.True(resposta.IsSuccessStatusCode, $"{resto}: {(int)resposta.StatusCode} {await resposta.Content.ReadAsStringAsync()}");
        return resposta;
    }

    /// <summary>
    /// Coco sem pasteurizar e com o leite fora da ordem; Maracuyá com pH 5,8 justificado.
    /// Fechar é opcional, para testar o dia "EN CURSO".
    /// </summary>
    private async Task<(DateOnly Data, CenarioDeProducao Cenario)> DiaComDoisSaboresAsync(bool fechar)
    {
        var c = await CenarioDeProducao.CriarAsync(_cliente);
        var data = Unico.Data();
        Assert.Equal(HttpStatusCode.Created, (await _cliente.PostarAsync("/api/dias-producao", new AbrirDiaRequest(data, CenarioDeProducao.Temperaturas()))).StatusCode);

        await PostarAsync(data, "sabores", new IniciarSaborRequest(c.Coco, 5, [new(c.Leite, c.LeiteQueVenceDepois.Id)]));
        await PostarAsync(data, "sabores/1/pasteurizacao", new RegistrarPasteurizacaoRequest(false, SemPasteurizar));
        await PostarAsync(data, "sabores/1/finalizar", new FinalizarSaborRequest(147));
        await PostarAsync(data, "sabores", new IniciarSaborRequest(c.Maracuya, 2, [new(c.Polpa, c.LotePolpa.Id)]));
        await PostarAsync(data, "sabores/2/ph", new RegistrarPhRequest(5.8m, PhAlto));

        if (fechar)
        {
            await PostarAsync(data, "sabores/2/finalizar", new FinalizarSaborRequest(48));
            await PostarAsync(data, "fechar", new FecharDiaRequest(Limpeza));
        }

        return (data, c);
    }

    private async Task<XLWorkbook> BaixarExcelAsync(string url)
    {
        var resposta = await _cliente.GetAsync(new Uri(url, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", resposta.Content.Headers.ContentType?.MediaType);
        return new XLWorkbook(new MemoryStream(await resposta.Content.ReadAsByteArrayAsync()));
    }

    private static List<string> Coluna(IXLWorksheet aba, int coluna) =>
        aba.RowsUsed().Skip(1).Select(r => r.Cell(coluna).GetFormattedString()).ToList();

    [Fact]
    public async Task Pdf_do_dia_e_um_pdf_com_nome_pela_data_e_lote()
    {
        var (data, _) = await DiaComDoisSaboresAsync(fechar: true);

        var resposta = await _cliente.GetAsync(new Uri($"/api/dias-producao/{CenarioDeProducao.Rota(data)}/relatorio.pdf", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("application/pdf", resposta.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"produccion-{CenarioDeProducao.Rota(data)}-L{data.DayOfYear}.pdf", resposta.Content.Headers.ContentDisposition?.FileNameStar);
        var bytes = await resposta.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF"u8.ToArray(), bytes[..4]);
    }

    [Fact]
    public async Task Excel_do_dia_traz_producao_mmpp_temperaturas_limpeza_e_observacoes()
    {
        var (data, _) = await DiaComDoisSaboresAsync(fechar: true);

        using var livro = await BaixarExcelAsync($"/api/dias-producao/{CenarioDeProducao.Rota(data)}/relatorio.xlsx");

        Assert.Equal(["Producción", "MMPP", "Temperaturas", "Limpieza", "Observaciones"], livro.Worksheets.Select(w => w.Name));

        var producao = livro.Worksheet("Producción");
        Assert.Equal(2, producao.RowsUsed().Count() - 1);
        var coco = producao.Row(2);
        Assert.Equal($"L{data.DayOfYear}", coco.Cell(2).GetString());
        Assert.Equal("Cerrado", coco.Cell(4).GetString());
        Assert.Equal(150, coco.Cell(8).GetValue<int>());
        Assert.Equal(147, coco.Cell(9).GetValue<int>());
        Assert.Equal("No (ver observaciones)", coco.Cell(10).GetString());
        Assert.Equal("5,8 (ver observaciones)", producao.Row(3).Cell(11).GetString());

        Assert.Contains("LEITE-DEPOIS", Coluna(livro.Worksheet("MMPP"), 3));
        Assert.Contains("Sin lote", Coluna(livro.Worksheet("MMPP"), 3));
        Assert.Equal(["Cámara", "Arcón", "Nevera"], Coluna(livro.Worksheet("Temperaturas"), 1));
        Assert.Equal(Limpeza, Coluna(livro.Worksheet("Limpieza"), 1));

        var observacoes = Coluna(livro.Worksheet("Observaciones"), 1);
        Assert.Contains(observacoes, o => o.Contains(SemPasteurizar, StringComparison.Ordinal));
        Assert.Contains(observacoes, o => o.Contains(PhAlto, StringComparison.Ordinal) && o.Contains("pH 5,8", StringComparison.Ordinal));
        Assert.Contains(observacoes, o => o.Contains("LEITE-DEPOIS", StringComparison.Ordinal) && o.Contains("caducidad más próxima", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Dia_ainda_aberto_gera_o_relatorio_marcado_EN_CURSO()
    {
        var (data, _) = await DiaComDoisSaboresAsync(fechar: false);

        using var livro = await BaixarExcelAsync($"/api/dias-producao/{CenarioDeProducao.Rota(data)}/relatorio.xlsx");

        var producao = livro.Worksheet("Producción");
        Assert.Equal("EN CURSO", producao.Row(2).Cell(4).GetString());
        Assert.Equal("En curso", producao.Row(3).Cell(9).GetString());
        Assert.StartsWith("Pendiente", livro.Worksheet("Limpieza").Row(2).Cell(1).GetString(), StringComparison.Ordinal);

        var pdf = await _cliente.GetAsync(new Uri($"/api/dias-producao/{CenarioDeProducao.Rota(data)}/relatorio.pdf", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
    }

    [Fact]
    public async Task Excel_do_periodo_tem_uma_linha_por_paleta_por_dia()
    {
        var (primeiro, _) = await DiaComDoisSaboresAsync(fechar: true);
        var (segundo, _) = await DiaComDoisSaboresAsync(fechar: true);

        using var livro = await BaixarExcelAsync(
            $"/api/relatorios/produccion.xlsx?desde={CenarioDeProducao.Rota(primeiro)}&hasta={CenarioDeProducao.Rota(segundo)}");

        Assert.Equal(["Período", "Producción", "MMPP", "Observaciones"], livro.Worksheets.Select(w => w.Name));
        var lotes = Coluna(livro.Worksheet("Producción"), 2);
        Assert.Equal(2, lotes.Count(l => l == $"L{primeiro.DayOfYear}"));
        Assert.Equal(2, lotes.Count(l => l == $"L{segundo.DayOfYear}"));
    }

    [Theory]
    [InlineData("/api/relatorios/produccion.xlsx?desde=2030-02-01&hasta=2030-01-01")]
    [InlineData("/api/relatorios/produccion.xlsx?desde=2020-01-01&hasta=2030-01-01")]
    [InlineData("/api/relatorios/produccion.xlsx?desde=2030-01-01")]
    public async Task Periodo_invalido_devolve_400(string url)
    {
        var resposta = await _cliente.GetAsync(new Uri(url, UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Theory]
    [InlineData("/api/dias-producao/2099-01-01/relatorio.pdf")]
    [InlineData("/api/dias-producao/2099-01-01/relatorio.xlsx")]
    public async Task Relatorio_de_dia_que_nao_existe_devolve_404(string url)
    {
        var resposta = await _cliente.GetAsync(new Uri(url, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
