namespace DonPaleteros.Api.Comum;

/// <summary>
/// "Hoje" é o dia em Madrid, onde fica a fábrica, e não o do servidor, que pode estar em UTC:
/// às 00:30 em Madrid o servidor ainda está no dia anterior.
/// </summary>
public sealed class Relogio(TimeProvider tempo)
{
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");

    public DateTimeOffset Agora() => tempo.GetUtcNow();

    public DateOnly Hoje() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(tempo.GetUtcNow(), Madrid).DateTime);
}
