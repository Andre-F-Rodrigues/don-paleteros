using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;

namespace DonPaleteros.Domain.Tests.MateriaPrima;

public class OrdemDeUsoDeLotesTests
{
    private static readonly DateOnly Hoje = new(2026, 11, 10);

    private static LoteMateriaPrima Lote(string codigo, Validade validade, DateOnly? entrada = null) =>
        LoteMateriaPrima.Criar(1, codigo, validade, entrada ?? new DateOnly(2026, 9, 1));

    [Fact]
    public void Sugere_primeiro_o_lote_que_vence_antes()
    {
        var tardio = Lote("tardio", Validade.EmData(new DateOnly(2028, 6, 27)));
        var cedo = Lote("cedo", Validade.NoMes(2026, 12));

        var ordem = OrdemDeUsoDeLotes.Ordenar([tardio, cedo], Hoje);

        Assert.Equal(["cedo", "tardio"], ordem.Select(l => l.Codigo));
    }

    [Fact]
    public void So_mes_e_ano_conta_como_o_fim_do_mes_ao_comparar()
    {
        // 12/2026 vale até 31/12, então vence depois de 20/12/2026.
        var mesInteiro = Lote("mes", Validade.NoMes(2026, 12));
        var diaExato = Lote("dia", Validade.EmData(new DateOnly(2026, 12, 20)));

        var ordem = OrdemDeUsoDeLotes.Ordenar([mesInteiro, diaExato], Hoje);

        Assert.Equal(["dia", "mes"], ordem.Select(l => l.Codigo));
    }

    [Fact]
    public void Mesma_validade_desempata_pela_entrada_mais_antiga()
    {
        var validade = Validade.NoMes(2027, 6);
        var recente = Lote("recente", validade, new DateOnly(2026, 10, 1));
        var antigo = Lote("antigo", validade, new DateOnly(2026, 8, 1));

        var ordem = OrdemDeUsoDeLotes.Ordenar([recente, antigo], Hoje);

        Assert.Equal(["antigo", "recente"], ordem.Select(l => l.Codigo));
    }

    [Fact]
    public void Deixa_de_fora_os_esgotados_e_os_vencidos()
    {
        var esgotado = Lote("esgotado", Validade.NoMes(2027, 1));
        esgotado.MarcarEsgotado(Hoje);
        var vencido = Lote("vencido", Validade.EmData(new DateOnly(2026, 11, 9)));
        var bom = Lote("bom", Validade.NoMes(2027, 3));

        var ordem = OrdemDeUsoDeLotes.Ordenar([esgotado, vencido, bom], Hoje);

        Assert.Equal(["bom"], ordem.Select(l => l.Codigo));
    }

    [Fact]
    public void Lote_que_vence_hoje_ainda_pode_ser_usado()
    {
        var venceHoje = Lote("hoje", Validade.EmData(Hoje));

        Assert.Single(OrdemDeUsoDeLotes.Ordenar([venceHoje], Hoje));
    }
}
