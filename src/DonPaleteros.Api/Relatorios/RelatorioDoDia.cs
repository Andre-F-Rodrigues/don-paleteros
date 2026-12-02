using System.Globalization;
using DonPaleteros.Domain.Producao;

namespace DonPaleteros.Api.Relatorios;

/// <summary>
/// O dia de produção já em texto, em espanhol, como a inspeção vai ler. O PDF e o Excel só
/// diagramam isto: as decisões do que mostrar (e como) ficam num lugar só.
/// </summary>
public sealed record RelatorioDoDia(
    string Fecha,
    string Lote,
    string Caducidad,
    bool Cerrado,
    IReadOnlyList<(string Equipo, string Temperatura)> Temperaturas,
    IReadOnlyList<LinhaDeLote> Materiales,
    IReadOnlyList<LinhaDePaleta> Paletas,
    IReadOnlyList<LinhaDeLote> MateriasPrimas,
    IReadOnlyList<string> Limpieza,
    IReadOnlyList<string> Observaciones)
{
    public string Estado => Cerrado ? "Cerrado" : "EN CURSO";
}

public sealed record LinhaDePaleta(
    string Paleta,
    int Version,
    int Recetas,
    int Previsto,
    string Cantidad,
    string Caducidad,
    string Pasteurizacion,
    string Ph);

/// <param name="Paleta">Vazio para os materiais do dia (palito, embalagem).</param>
public sealed record LinhaDeLote(string Paleta, string Ingrediente, string Lote, string Caducidad);

public static class MontagemDoRelatorio
{
    public static readonly CultureInfo Espanhol = CultureInfo.GetCultureInfo("es-ES");

    /// <param name="ingredientes">Nome de cada ingrediente que aparece nos lotes do dia.</param>
    public static RelatorioDoDia Montar(DiaProducao dia, IReadOnlyDictionary<long, string> ingredientes, string pasteurizacaoPadrao)
    {
        ArgumentNullException.ThrowIfNull(dia);
        ArgumentNullException.ThrowIfNull(ingredientes);

        var caducidad = dia.ValidadeProduto.ToString();
        var sabores = dia.Sabores.OrderBy(s => s.Numero).ToList();

        return new RelatorioDoDia(
            dia.Data.ToString("dd/MM/yyyy", Espanhol),
            dia.CodigoLote,
            caducidad,
            dia.Status == StatusDiaProducao.Fechado,
            dia.Temperaturas.Select(t => (t.Equipamento, $"{t.Celsius.ToString("0.#", Espanhol)} °C")).ToList(),
            dia.Materiais.Select(m => Lote(string.Empty, m, ingredientes)).ToList(),
            sabores.Select(s => new LinhaDePaleta(
                s.NomeReceita,
                s.VersaoReceita,
                s.QuantidadeDeReceitas,
                s.RendimentoPrevisto,
                s.QuantidadeProduzida?.ToString(Espanhol) ?? "En curso",
                caducidad,
                Pasteurizacion(s, pasteurizacaoPadrao),
                Ph(s))).ToList(),
            sabores.SelectMany(s => s.Lotes.Select(l => Lote(s.NomeReceita, l, ingredientes))).ToList(),
            dia.Status == StatusDiaProducao.Fechado ? dia.ItensLimpos : [],
            Observaciones(sabores, ingredientes));
    }

    private static LinhaDeLote Lote(string paleta, LoteUsado lote, IReadOnlyDictionary<long, string> ingredientes) =>
        new(paleta, ingredientes[lote.IngredienteId], lote.Codigo ?? "Sin lote", lote.Validade ?? "—");

    private static string Pasteurizacion(SaborProduzido s, string padrao) => s.Pasteurizacao switch
    {
        StatusPasteurizacao.Feita => $"Sí ({padrao})",
        StatusPasteurizacao.NaoFeita => "No (ver observaciones)",
        StatusPasteurizacao.Pendente => "Pendiente",
        _ => "—",
    };

    private static string Ph(SaborProduzido s) => s.StatusPh switch
    {
        StatusPh.Medido when s.Ph is { } ph => ph.ToString("0.0#", Espanhol) + (s.JustificativaPh is null ? string.Empty : " (ver observaciones)"),
        StatusPh.NaoMedido => "No medido (ver observaciones)",
        StatusPh.Pendente => "Pendiente",
        _ => "—",
    };

    /// <summary>O que a inspeção precisa ler por extenso: o que fugiu do normal, e por quê.</summary>
    private static List<string> Observaciones(IEnumerable<SaborProduzido> sabores, IReadOnlyDictionary<long, string> ingredientes)
    {
        var linhas = new List<string>();
        foreach (var s in sabores)
        {
            if (s.MotivoSemPasteurizacao is { } motivo)
            {
                linhas.Add($"{s.NomeReceita}: sin pasteurizar. Motivo: {motivo}");
            }

            if (s.JustificativaPh is { } justificativa)
            {
                var ph = s.Ph is { } valor ? $"pH {valor.ToString("0.0#", Espanhol)}" : "pH no medido";
                linhas.Add($"{s.NomeReceita}: {ph}. Justificación: {justificativa}");
            }

            linhas.AddRange(s.Lotes
                .Where(l => l.ForaDaOrdemSugerida)
                .Select(l => $"{s.NomeReceita}: {ingredientes[l.IngredienteId]} del lote {l.Codigo}, que no era el de caducidad más próxima."));
        }

        return linhas;
    }
}
