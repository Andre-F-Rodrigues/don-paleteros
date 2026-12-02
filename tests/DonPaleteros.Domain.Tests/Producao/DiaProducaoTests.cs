using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.Producao;

namespace DonPaleteros.Domain.Tests.Producao;

public class DiaProducaoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 13, 8, 0, 0, TimeSpan.Zero);

    private static readonly string[] LimpezaExigida = ["Báscula", "Mesas", "Pasteurizador"];

    private static LeituraTemperatura[] Temperaturas() =>
    [
        LeituraTemperatura.Criar("Cámara", -19),
        LeituraTemperatura.Criar("Arcón", -26),
        LeituraTemperatura.Criar("Nevera", 4),
    ];

    private static DiaProducao Abrir(DateOnly? data = null) =>
        DiaProducao.Abrir(data ?? new DateOnly(2026, 10, 13), Temperaturas(), [], Agora);

    [Theory]
    [InlineData(2026, 10, 13, "L286")] // a embalagem da foto de 09/11
    [InlineData(2026, 9, 4, "L247")]   // a folha do lote 247
    [InlineData(2027, 1, 1, "L1")]
    [InlineData(2028, 12, 31, "L366")] // ano bissexto
    public void Lote_e_o_dia_do_ano_com_L_na_frente(int ano, int mes, int dia, string esperado)
    {
        Assert.Equal(esperado, Abrir(new DateOnly(ano, mes, dia)).CodigoLote);
    }

    [Fact]
    public void Validade_e_um_ano_depois_so_com_mes_e_ano()
    {
        // L286 de 13/10/2026 → CAD 10 2027, como na embalagem.
        var dia = Abrir();

        Assert.Equal(Validade.NoMes(2027, 10), dia.ValidadeProduto);
    }

    [Fact]
    public void Abrir_guarda_as_temperaturas_e_fica_aberto()
    {
        var dia = Abrir();

        Assert.Equal(StatusDiaProducao.Aberto, dia.Status);
        Assert.Equal(3, dia.Temperaturas.Count);
        Assert.Equal(-26m, dia.Temperaturas.Single(t => t.Equipamento == "Arcón").Celsius);
    }

    [Fact]
    public void Abrir_sem_temperaturas_lanca_excecao()
    {
        Assert.Throws<RegraDeNegocioException>(() => DiaProducao.Abrir(new DateOnly(2026, 10, 13), [], [], Agora));
    }

    [Fact]
    public void Medir_o_mesmo_equipamento_duas_vezes_lanca_excecao()
    {
        LeituraTemperatura[] repetidas = [LeituraTemperatura.Criar("Cámara", -19), LeituraTemperatura.Criar("cámara", -18)];

        Assert.Throws<DadoInvalidoException>(() => DiaProducao.Abrir(new DateOnly(2026, 10, 13), repetidas, [], Agora));
    }

    [Fact]
    public void Fechar_com_toda_a_limpeza_marcada_fecha_o_dia()
    {
        var dia = Abrir();

        dia.Fechar(["Báscula", "mesas", "Pasteurizador", "Ventanas"], LimpezaExigida, Agora.AddHours(8));

        Assert.Equal(StatusDiaProducao.Fechado, dia.Status);
        Assert.Equal(Agora.AddHours(8), dia.FechadoEm);
        Assert.Contains("Ventanas", dia.ItensLimpos);
    }

    [Fact]
    public void Fechar_sem_toda_a_limpeza_diz_o_que_falta_e_continua_aberto()
    {
        var dia = Abrir();

        var erro = Assert.Throws<RegraDeNegocioException>(() =>
            dia.Fechar(["Báscula"], LimpezaExigida, Agora.AddHours(8)));

        Assert.Contains("Mesas", erro.Message);
        Assert.Contains("Pasteurizador", erro.Message);
        Assert.Equal(StatusDiaProducao.Aberto, dia.Status);
        Assert.Empty(dia.ItensLimpos);
    }

    [Fact]
    public void Fechar_um_dia_ja_fechado_lanca_excecao()
    {
        var dia = Abrir();
        dia.Fechar(LimpezaExigida, LimpezaExigida, Agora.AddHours(8));

        Assert.Throws<RegraDeNegocioException>(() => dia.Fechar(LimpezaExigida, LimpezaExigida, Agora.AddHours(9)));
    }
}
