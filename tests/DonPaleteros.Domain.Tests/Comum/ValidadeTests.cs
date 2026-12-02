using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.Tests.Comum;

public class ValidadeTests
{
    [Fact]
    public void So_mes_e_ano_vale_ate_o_ultimo_dia_do_mes()
    {
        // Frutas Levante escreveu só "12/2026" na nota do pistacho.
        var validade = Validade.NoMes(2026, 12);

        Assert.Equal(new DateOnly(2026, 12, 31), validade.UltimoDiaValido);
        Assert.Equal("12/2026", validade.ToString());
    }

    [Fact]
    public void Fevereiro_de_ano_bissexto_vai_ate_o_dia_29()
    {
        Assert.Equal(new DateOnly(2028, 2, 29), Validade.NoMes(2028, 2).UltimoDiaValido);
    }

    [Fact]
    public void Data_exata_vale_ate_aquele_dia()
    {
        // Lácteos Norte: queso krema, caducidad 01/02/2027.
        var validade = Validade.EmData(new DateOnly(2027, 2, 1));

        Assert.False(validade.VencidaEm(new DateOnly(2027, 2, 1)));
        Assert.True(validade.VencidaEm(new DateOnly(2027, 2, 2)));
        Assert.Equal("01/02/2027", validade.ToString());
    }

    [Fact]
    public void So_mes_e_ano_nao_vence_no_meio_do_mes()
    {
        var validade = Validade.NoMes(2026, 12);

        Assert.False(validade.VencidaEm(new DateOnly(2026, 12, 15)));
        Assert.True(validade.VencidaEm(new DateOnly(2027, 1, 1)));
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1999, 5)]
    public void Mes_ou_ano_fora_do_intervalo_lanca_excecao(int ano, int mes)
    {
        Assert.Throws<DadoInvalidoException>(() => Validade.NoMes(ano, mes));
    }
}
