namespace DonPaleteros.Integration.Tests;

/// <summary>Nomes e datas que não colidem entre cenários no banco compartilhado.</summary>
internal static class Unico
{
    private static int _dias;

    public static string Nome(string prefixo) => $"{prefixo} {Guid.NewGuid():N}";

    /// <summary>Cada chamada devolve um dia diferente, porque o banco só aceita um dia de produção por data.</summary>
    public static DateOnly Data() => new DateOnly(2030, 1, 1).AddDays(Interlocked.Increment(ref _dias));
}
