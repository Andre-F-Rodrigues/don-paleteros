namespace DonPaleteros.Domain.MateriaPrima;

/// <summary>
/// Hoje pegam "o primeiro que vemos". O app sugere o lote que vence primeiro, entre os que
/// ainda existem e não venceram; o primeiro da lista é a sugestão.
/// </summary>
public static class OrdemDeUsoDeLotes
{
    public static IReadOnlyList<LoteMateriaPrima> Ordenar(IEnumerable<LoteMateriaPrima> lotes, DateOnly hoje)
    {
        ArgumentNullException.ThrowIfNull(lotes);

        return lotes
            .Where(l => !l.Esgotado && !l.Validade.VencidaEm(hoje))
            .OrderBy(l => l.Validade.UltimoDiaValido)
            .ThenBy(l => l.DataEntrada)
            .ThenBy(l => l.Id)
            .ToList();
    }
}
