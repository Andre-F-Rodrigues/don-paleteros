using DonPaleteros.Api.Comum;

namespace DonPaleteros.Integration.Tests.Api;

public class RelogioTests
{
    [Fact]
    public void Meia_noite_e_meia_em_Madrid_ja_e_o_dia_seguinte_mesmo_com_o_servidor_em_UTC()
    {
        // 23:30 UTC de 10/11 = 00:30 de 11/11 em Madrid (inverno, UTC+1).
        var relogio = new Relogio(new TempoFixo(new DateTimeOffset(2026, 11, 10, 23, 30, 0, TimeSpan.Zero)));

        Assert.Equal(new DateOnly(2026, 11, 11), relogio.Hoje());
    }

    [Fact]
    public void No_verao_Madrid_esta_duas_horas_a_frente()
    {
        // 22:30 UTC de 15/07 = 00:30 de 16/07 em Madrid (verão, UTC+2).
        var relogio = new Relogio(new TempoFixo(new DateTimeOffset(2026, 7, 15, 22, 30, 0, TimeSpan.Zero)));

        Assert.Equal(new DateOnly(2026, 7, 16), relogio.Hoje());
    }
}
