using DonPaleteros.Api.Comum;
using DonPaleteros.Api.Producao;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DonPaleteros.Api.Relatorios;

public static class RelatoriosEndpoints
{
    private const string TipoExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>O período mais longo de uma vez: os 2 anos que precisam guardar, com folga.</summary>
    private const int MaximoDeDiasNoPeriodo = 3 * 366;

    public static IEndpointRouteBuilder MapRelatorios(this IEndpointRouteBuilder app)
    {
        app.MapGet("/dias-producao/{data}/relatorio.pdf", PdfDoDiaAsync).WithTags("Relatórios");
        app.MapGet("/dias-producao/{data}/relatorio.xlsx", ExcelDoDiaAsync).WithTags("Relatórios");
        app.MapGet("/relatorios/produccion.xlsx", ExcelDoPeriodoAsync).WithTags("Relatórios");
        return app;
    }

    private static async Task<IResult> PdfDoDiaAsync(DateOnly data, DonPaleterosDbContext db, IOptions<ConfiguracaoProducao> configuracao, CancellationToken ct) =>
        await RelatorioAsync(data, db, configuracao.Value, ct) is { } relatorio
            ? Results.File(PdfDoDia.Gerar(relatorio), "application/pdf", NomeDoArquivo(data, relatorio, "pdf"))
            : NaoEncontrado(data);

    private static async Task<IResult> ExcelDoDiaAsync(DateOnly data, DonPaleterosDbContext db, IOptions<ConfiguracaoProducao> configuracao, CancellationToken ct) =>
        await RelatorioAsync(data, db, configuracao.Value, ct) is { } relatorio
            ? Results.File(ExcelDeProducao.DoDia(relatorio), TipoExcel, NomeDoArquivo(data, relatorio, "xlsx"))
            : NaoEncontrado(data);

    private static async Task<IResult> ExcelDoPeriodoAsync(
        DateOnly desde,
        DateOnly hasta,
        DonPaleterosDbContext db,
        IOptions<ConfiguracaoProducao> configuracao,
        CancellationToken ct)
    {
        if (hasta < desde)
        {
            return Respostas.ReferenciaInvalida(Chaves.PeriodoInvertido);
        }

        if (hasta.DayNumber - desde.DayNumber > MaximoDeDiasNoPeriodo)
        {
            return Respostas.ReferenciaInvalida(Chaves.PeriodoLongo, MaximoDeDiasNoPeriodo);
        }

        var dias = await db.DiasProducao.AsNoTracking()
            .Where(d => d.Data >= desde && d.Data <= hasta)
            .OrderBy(d => d.Data)
            .ToListAsync(ct);
        var nomes = await NomesAsync(dias, db, ct);
        var relatorios = dias.Select(d => MontagemDoRelatorio.Montar(d, nomes, configuracao.Value.PasteurizacaoPadrao)).ToList();

        return Results.File(ExcelDeProducao.DoPeriodo(relatorios, desde, hasta), TipoExcel,
            $"produccion-{desde:yyyy-MM-dd}-a-{hasta:yyyy-MM-dd}.xlsx");
    }

    private static async Task<RelatorioDoDia?> RelatorioAsync(DateOnly data, DonPaleterosDbContext db, ConfiguracaoProducao configuracao, CancellationToken ct)
    {
        if (await db.DiasProducao.AsNoTracking().SingleOrDefaultAsync(d => d.Data == data, ct) is not { } dia)
        {
            return null;
        }

        return MontagemDoRelatorio.Montar(dia, await NomesAsync([dia], db, ct), configuracao.PasteurizacaoPadrao);
    }

    private static async Task<Dictionary<long, string>> NomesAsync(IEnumerable<DiaProducao> dias, DonPaleterosDbContext db, CancellationToken ct)
    {
        var ids = dias
            .SelectMany(d => d.Materiais.Concat(d.Sabores.SelectMany(s => s.Lotes)))
            .Select(l => l.IngredienteId)
            .Distinct()
            .ToList();
        return await db.Ingredientes.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.Nome, ct);
    }

    /// <summary>"produccion-2026-09-04-L247.pdf": a data primeiro, para a pasta do Drive ficar em ordem.</summary>
    private static string NomeDoArquivo(DateOnly data, RelatorioDoDia relatorio, string extensao) =>
        $"produccion-{data:yyyy-MM-dd}-{relatorio.Lote}.{extensao}";

    private static IResult NaoEncontrado(DateOnly data) =>
        Respostas.NaoEncontrado(Chaves.SemDiaNaData, data);
}
