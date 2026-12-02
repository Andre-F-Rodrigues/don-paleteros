namespace DonPaleteros.Domain.Comum;

/// <summary>
/// Data de validade como os fornecedores e a embalagem a escrevem: às vezes o dia exato
/// (Lácteos Norte: 01/02/2027), às vezes só mês e ano (Frutas Levante: 12/2026; embalagem: CAD 10 2027).
/// Só mês e ano vale até o último dia do mês.
/// </summary>
public sealed record Validade
{
    public int Ano { get; private init; }

    public int Mes { get; private init; }

    public int? Dia { get; private init; }

    private Validade()
    {
    }

    public static Validade EmData(DateOnly data) => new() { Ano = data.Year, Mes = data.Month, Dia = data.Day };

    public static Validade NoMes(int ano, int mes)
    {
        Exigir.Entre(ano, 2000, 2100, new Mensagem(Chaves.AnoValidadeInvalido, ano));
        Exigir.Entre(mes, 1, 12, new Mensagem(Chaves.MesValidadeInvalido, mes));

        return new() { Ano = ano, Mes = mes };
    }

    /// <summary>Uma data que pode não existir (31/02), vinda de quem digitou: responde em espanhol, e não com a exceção do .NET.</summary>
    public static Validade EmData(int ano, int mes, int dia)
    {
        NoMes(ano, mes);
        Exigir.Entre(dia, 1, DateTime.DaysInMonth(ano, mes), new Mensagem(Chaves.DataValidadeInexistente, dia, mes, ano));

        return EmData(new DateOnly(ano, mes, dia));
    }

    public DateOnly UltimoDiaValido =>
        Dia is int dia ? new DateOnly(Ano, Mes, dia) : new DateOnly(Ano, Mes, DateTime.DaysInMonth(Ano, Mes));

    public bool VencidaEm(DateOnly data) => data > UltimoDiaValido;

    public override string ToString() => Dia is int dia ? $"{dia:00}/{Mes:00}/{Ano}" : $"{Mes:00}/{Ano}";
}
