using System.Globalization;
using System.Net;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Api.Producao;
using DonPaleteros.Api.Receitas;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Integration.Tests.Api;

/// <summary>Ingredientes, lotes e duas receitas. Validades em 2040: os dias dos testes começam em 2030.</summary>
internal sealed record CenarioDeProducao(
    long Agua,
    long Leite,
    long Polpa,
    LoteResponse LeiteQueVenceAntes,
    LoteResponse LeiteQueVenceDepois,
    LoteResponse LotePolpa,
    long Coco,
    long Maracuya)
{
    public static List<TemperaturaRequest> Temperaturas() => [new("Cámara", -19), new("Arcón", -26), new("Nevera", 4)];

    public static string Rota(DateOnly data) => data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static async Task<CenarioDeProducao> CriarAsync(HttpClient cliente)
    {
        var fornecedor = (await cliente.CriarAsync<FornecedorResponse>("/api/fornecedores", new CriarFornecedorRequest(Unico.Nome("Lácteos Norte")))).Id;
        var agua = (await cliente.CriarAsync<IngredienteResponse>("/api/ingredientes",
            new CriarIngredienteRequest(Unico.Nome("Agua"), UnidadeMedida.Mililitro, ExigeLote: false))).Id;
        var leite = (await cliente.CriarAsync<IngredienteResponse>("/api/ingredientes", new CriarIngredienteRequest(Unico.Nome("Leche en polvo"), UnidadeMedida.Grama))).Id;
        var polpa = (await cliente.CriarAsync<IngredienteResponse>("/api/ingredientes", new CriarIngredienteRequest(Unico.Nome("Pulpa maracuyá"), UnidadeMedida.Grama))).Id;

        var depois = await cliente.CriarLoteAsync(leite, fornecedor, "LEITE-DEPOIS", new ValidadeDto(2041, 3, null));
        var antes = await cliente.CriarLoteAsync(leite, fornecedor, "LEITE-ANTES", new ValidadeDto(2040, 6, 2));
        var lotePolpa = await cliente.CriarLoteAsync(polpa, fornecedor, "MR-0902", new ValidadeDto(2040, 5, null));

        var coco = (await cliente.CriarAsync<ReceitaDetalheResponse>("/api/receitas", new CriarReceitaRequest(
            Unico.Nome("Coco"), CategoriaReceita.Especiais, 30, Pasteuriza: true, [new(agua, 2000), new(leite, 250)]))).Id;
        var maracuya = (await cliente.CriarAsync<ReceitaDetalheResponse>("/api/receitas", new CriarReceitaRequest(
            Unico.Nome("Maracuyá"), CategoriaReceita.Recheadas, 25, Pasteuriza: false, [new(agua, 900), new(polpa, 700)]))).Id;

        return new CenarioDeProducao(agua, leite, polpa, antes, depois, lotePolpa, coco, maracuya);
    }
}

internal static class CriacaoPelaApi
{
    public static async Task<T> CriarAsync<T>(this HttpClient cliente, string url, object corpo)
    {
        var resposta = await cliente.PostarAsync(url, corpo);
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync<T>();
    }

    public static async Task<LoteResponse> CriarLoteAsync(this HttpClient cliente, long ingrediente, long fornecedor, string codigo, ValidadeDto validade)
    {
        var produto = await cliente.CriarAsync<ProdutoResponse>("/api/produtos", new CriarProdutoRequest(fornecedor, ingrediente, Unico.Nome("Produto")));
        return await cliente.CriarAsync<LoteResponse>("/api/lotes-materia-prima", new CriarLoteRequest(produto.Id, codigo, validade, new DateOnly(2026, 10, 1)));
    }
}
