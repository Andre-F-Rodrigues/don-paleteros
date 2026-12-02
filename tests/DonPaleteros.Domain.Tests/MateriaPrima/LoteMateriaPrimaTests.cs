using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;

namespace DonPaleteros.Domain.Tests.MateriaPrima;

public class LoteMateriaPrimaTests
{
    private static readonly DateOnly Entrada = new(2026, 10, 13);

    [Fact]
    public void Lote_novo_nao_esta_esgotado_e_guarda_o_codigo_sem_espacos()
    {
        var lote = LoteMateriaPrima.Criar(1, "  2607656 ", Validade.EmData(new DateOnly(2027, 2, 1)), Entrada);

        Assert.False(lote.Esgotado);
        Assert.Equal("2607656", lote.Codigo);
    }

    [Fact]
    public void Marcar_esgotado_registra_a_data()
    {
        var lote = LoteMateriaPrima.Criar(1, "2607656", Validade.NoMes(2027, 2), Entrada);

        lote.MarcarEsgotado(new DateOnly(2026, 11, 2));

        Assert.True(lote.Esgotado);
        Assert.Equal(new DateOnly(2026, 11, 2), lote.EsgotadoEm);
    }

    [Fact]
    public void Esgotar_duas_vezes_lanca_excecao()
    {
        var lote = LoteMateriaPrima.Criar(1, "2607656", Validade.NoMes(2027, 2), Entrada);
        lote.MarcarEsgotado(Entrada);

        Assert.Throws<RegraDeNegocioException>(() => lote.MarcarEsgotado(Entrada.AddDays(1)));
    }

    [Fact]
    public void Esgotar_antes_da_entrada_lanca_excecao()
    {
        var lote = LoteMateriaPrima.Criar(1, "2607656", Validade.NoMes(2027, 2), Entrada);

        Assert.Throws<DadoInvalidoException>(() => lote.MarcarEsgotado(Entrada.AddDays(-1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Codigo_vazio_lanca_excecao(string codigo)
    {
        Assert.Throws<DadoInvalidoException>(() => LoteMateriaPrima.Criar(1, codigo, Validade.NoMes(2027, 2), Entrada));
    }
}
