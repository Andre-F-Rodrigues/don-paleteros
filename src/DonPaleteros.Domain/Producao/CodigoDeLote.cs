using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.Producao;

/// <summary>
/// O padrão que a máquina de embalar já imprime: "L" e o dia do ano (13/10/2026 → L286),
/// com validade de um ano, só mês e ano (CAD 10 2027).
/// </summary>
/// <remarks>
/// O código se repete todo ano. A data do dia de produção é o que o identifica; o formato
/// com o ano (como L27-286) ainda está em aberto com a fábrica.
/// </remarks>
public static class CodigoDeLote
{
    public static string ParaData(DateOnly data) => $"L{data.DayOfYear}";

    public static Validade ValidadeDoProduto(DateOnly dataDeFabricacao) =>
        Validade.NoMes(dataDeFabricacao.Year + 1, dataDeFabricacao.Month);
}
