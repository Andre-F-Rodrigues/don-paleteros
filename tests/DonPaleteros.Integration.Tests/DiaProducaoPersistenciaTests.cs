using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.Producao;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Integration.Tests;

[Collection(BancoCollection.Nome)]
public class DiaProducaoPersistenciaTests(PostgresFixture banco)
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 13, 8, 0, 0, TimeSpan.Zero);

    private static readonly string[] Limpeza = ["Báscula", "Mesas", "Pasteurizador"];

    private static LeituraTemperatura[] Temperaturas() =>
    [
        LeituraTemperatura.Criar("Cámara", -19.5m),
        LeituraTemperatura.Criar("Arcón", -26),
        LeituraTemperatura.Criar("Nevera", 4.25m),
    ];

    [Fact]
    public async Task Dia_fechado_volta_com_lote_validade_temperaturas_e_limpeza()
    {
        var data = Unico.Data();
        long id;

        await using (var contexto = banco.CriarContexto())
        {
            var dia = DiaProducao.Abrir(data, Temperaturas(), [], Agora);
            contexto.DiasProducao.Add(dia);
            await contexto.SaveChangesAsync();
            id = dia.Id;
        }

        await using (var contexto = banco.CriarContexto())
        {
            var dia = await contexto.DiasProducao.SingleAsync(d => d.Id == id);
            dia.Fechar([.. Limpeza, "Ventanas"], Limpeza, Agora.AddHours(8));
            await contexto.SaveChangesAsync();
        }

        await using var leitura = banco.CriarContexto();
        var lido = await leitura.DiasProducao.SingleAsync(d => d.Id == id);

        Assert.Equal(data, lido.Data);
        Assert.Equal(CodigoDeLote.ParaData(data), lido.CodigoLote);
        Assert.Equal(Validade.NoMes(data.Year + 1, data.Month), lido.ValidadeProduto);
        Assert.Equal(StatusDiaProducao.Fechado, lido.Status);
        Assert.Equal(Agora.AddHours(8), lido.FechadoEm);
        Assert.Equal(3, lido.Temperaturas.Count);
        Assert.Equal(-19.5m, lido.Temperaturas.Single(t => t.Equipamento == "Cámara").Celsius);
        Assert.Equal(4.25m, lido.Temperaturas.Single(t => t.Equipamento == "Nevera").Celsius);
        Assert.Equal(["Báscula", "Mesas", "Pasteurizador", "Ventanas"], lido.ItensLimpos);
    }

    [Fact]
    public async Task Busca_pela_data_acha_o_dia_que_a_vigilancia_pede()
    {
        var data = Unico.Data();

        await using (var contexto = banco.CriarContexto())
        {
            contexto.DiasProducao.Add(DiaProducao.Abrir(data, Temperaturas(), [], Agora));
            await contexto.SaveChangesAsync();
        }

        await using var leitura = banco.CriarContexto();
        var achado = await leitura.DiasProducao.SingleAsync(d => d.Data == data);

        Assert.Equal(CodigoDeLote.ParaData(data), achado.CodigoLote);
    }

    [Fact]
    public async Task Segundo_dia_com_a_mesma_data_e_recusado_pelo_banco()
    {
        var data = Unico.Data();

        await using (var contexto = banco.CriarContexto())
        {
            contexto.DiasProducao.Add(DiaProducao.Abrir(data, Temperaturas(), [], Agora));
            await contexto.SaveChangesAsync();
        }

        await using var outro = banco.CriarContexto();
        outro.DiasProducao.Add(DiaProducao.Abrir(data, Temperaturas(), [], Agora.AddHours(1)));

        await Assert.ThrowsAsync<DbUpdateException>(() => outro.SaveChangesAsync());
    }

    [Fact]
    public async Task Mesmo_codigo_de_lote_em_anos_diferentes_e_aceito()
    {
        // L286 de 2031 e de 2032: o código se repete, e quem identifica o dia é a data.
        var esteAno = new DateOnly(2031, 10, 13);
        var anoQueVem = new DateOnly(2032, 10, 12); // 2032 é bissexto: o dia 286 é 12/10.

        await using var contexto = banco.CriarContexto();
        contexto.DiasProducao.Add(DiaProducao.Abrir(esteAno, Temperaturas(), [], Agora));
        contexto.DiasProducao.Add(DiaProducao.Abrir(anoQueVem, Temperaturas(), [], Agora));
        await contexto.SaveChangesAsync();

        var codigos = await contexto.DiasProducao
            .Where(d => d.Data == esteAno || d.Data == anoQueVem)
            .Select(d => d.CodigoLote)
            .ToListAsync();

        Assert.Equal(["L286", "L286"], codigos);
    }
}
