using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Domain.Receitas;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DonPaleteros.Integration.Tests;

[Collection(BancoCollection.Nome)]
public class SaborProduzidoPersistenciaTests(PostgresFixture banco)
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 13, 8, 0, 0, TimeSpan.Zero);

    private const string SemPasteurizar = "A pasteurizadora quebrou hoje de manhã";

    private sealed record Cenario(
        Receita Coco,
        Receita Maracuya,
        Ingrediente Agua,
        Ingrediente Leite,
        Ingrediente Polpa,
        Ingrediente Palito,
        LoteMateriaPrima LoteLeite,
        LoteMateriaPrima LotePolpa,
        LoteMateriaPrima LotePalito);

    // Validades em 2040: os dias de teste (Unico.Data) começam em 2030, e um lote vencido é recusado.
    private async Task<Cenario> CriarCenarioAsync()
    {
        await using var contexto = banco.CriarContexto();

        var fornecedor = Fornecedor.Criar(Unico.Nome("Lácteos Norte"));
        var agua = Ingrediente.Criar(Unico.Nome("Agua"), UnidadeMedida.Mililitro, exigeLote: false);
        var leite = Ingrediente.Criar(Unico.Nome("Leche en polvo"), UnidadeMedida.Grama);
        var polpa = Ingrediente.Criar(Unico.Nome("Pulpa de maracuyá"), UnidadeMedida.Grama);
        var palito = Ingrediente.Criar(Unico.Nome("Palito"), UnidadeMedida.Unidade, tipo: TipoIngrediente.MaterialDoDia);
        contexto.AddRange(fornecedor, agua, leite, polpa, palito);
        await contexto.SaveChangesAsync();

        var produtos = new[] { leite, polpa, palito }.Select(i => Produto.Criar(fornecedor.Id, i.Id, i.Nome)).ToArray();
        contexto.Produtos.AddRange(produtos);
        await contexto.SaveChangesAsync();

        var loteLeite = LoteMateriaPrima.Criar(produtos[0].Id, "380797", Validade.EmData(new DateOnly(2040, 6, 2)), new DateOnly(2026, 10, 1));
        var lotePolpa = LoteMateriaPrima.Criar(produtos[1].Id, "MR-0902", Validade.NoMes(2040, 5), new DateOnly(2026, 10, 1));
        var lotePalito = LoteMateriaPrima.Criar(produtos[2].Id, "BSE 25-5337/035", Validade.NoMes(2040, 1), new DateOnly(2026, 6, 1));
        contexto.LotesMateriaPrima.AddRange(loteLeite, lotePolpa, lotePalito);

        var coco = Receita.Criar(Unico.Nome("Coco"), CategoriaReceita.Especiais, 30, pasteuriza: true,
            [ItemReceita.Criar(agua.Id, 2000), ItemReceita.Criar(leite.Id, 250)], Agora);
        var maracuya = Receita.Criar(Unico.Nome("Maracuyá"), CategoriaReceita.Recheadas, 25, pasteuriza: false,
            [ItemReceita.Criar(agua.Id, 900), ItemReceita.Criar(polpa.Id, 700)], Agora);
        contexto.Receitas.AddRange(coco, maracuya);
        await contexto.SaveChangesAsync();

        return new Cenario(coco, maracuya, agua, leite, polpa, palito, loteLeite, lotePolpa, lotePalito);
    }

    private static LoteParaUso ParaUso(LoteMateriaPrima lote, Ingrediente ingrediente, bool sugerido = true) =>
        new(lote.Id, ingrediente.Id, lote.Codigo, lote.Validade, lote.Esgotado, sugerido);

    private static async Task<long> GravarDiaComDoisSaboresAsync(Cenario c, DonPaleterosDbContext contexto, DateOnly data)
    {
        var dia = DiaProducao.Abrir(data, [LeituraTemperatura.Criar("Cámara", -19)], [ParaUso(c.LotePalito, c.Palito)], Agora);

        dia.IniciarSabor(c.Coco, 5,
            [new EscolhaDeLote(c.Agua.Id, false, null), new EscolhaDeLote(c.Leite.Id, true, ParaUso(c.LoteLeite, c.Leite, sugerido: false))], Agora);
        dia.RegistrarPasteurizacao(1, feita: false, SemPasteurizar);
        dia.FinalizarSabor(1, 147, Agora.AddHours(3));

        dia.IniciarSabor(c.Maracuya, 2,
            [new EscolhaDeLote(c.Agua.Id, false, null), new EscolhaDeLote(c.Polpa.Id, true, ParaUso(c.LotePolpa, c.Polpa))], Agora.AddHours(1));
        dia.RegistrarPh(2, 4.1m);

        contexto.DiasProducao.Add(dia);
        await contexto.SaveChangesAsync();
        return dia.Id;
    }

    [Fact]
    public async Task Dia_com_dois_sabores_e_o_palito_volta_do_banco_como_foi_gravado()
    {
        var c = await CriarCenarioAsync();
        long id;
        await using (var contexto = banco.CriarContexto())
        {
            id = await GravarDiaComDoisSaboresAsync(c, contexto, Unico.Data());
        }

        await using var leitura = banco.CriarContexto();
        var dia = await leitura.DiasProducao.SingleAsync(d => d.Id == id);

        var palito = Assert.Single(dia.Materiais);
        Assert.Equal("BSE 25-5337/035", palito.Codigo);
        Assert.Equal("01/2040", palito.Validade);

        Assert.Equal(2, dia.Sabores.Count);
        var coco = dia.Sabores.Single(s => s.Numero == 1);
        Assert.Equal(c.Coco.Nome, coco.NomeReceita);
        Assert.Equal(1, coco.VersaoReceita);
        Assert.Equal(150, coco.RendimentoPrevisto);
        Assert.Equal(147, coco.QuantidadeProduzida);
        Assert.Equal(StatusSabor.Finalizado, coco.Status);
        Assert.Equal(StatusPasteurizacao.NaoFeita, coco.Pasteurizacao);
        Assert.Equal(SemPasteurizar, coco.MotivoSemPasteurizacao);
        Assert.True(coco.Lotes.Single(l => l.IngredienteId == c.Agua.Id).SemLote);
        var leite = coco.Lotes.Single(l => l.IngredienteId == c.Leite.Id);
        Assert.Equal("380797", leite.Codigo);
        Assert.Equal("02/06/2040", leite.Validade);
        Assert.True(leite.ForaDaOrdemSugerida);

        var maracuya = dia.Sabores.Single(s => s.Numero == 2);
        Assert.Equal(StatusSabor.EmAndamento, maracuya.Status);
        Assert.Equal(StatusPh.Medido, maracuya.StatusPh);
        Assert.Equal(4.1m, maracuya.Ph);
        Assert.Equal(StatusPasteurizacao.NaoSeAplica, maracuya.Pasteurizacao);
    }

    [Fact]
    public async Task Finalizar_um_sabor_num_dia_ja_gravado_e_fechar_o_dia()
    {
        var c = await CriarCenarioAsync();
        long id;
        await using (var contexto = banco.CriarContexto())
        {
            id = await GravarDiaComDoisSaboresAsync(c, contexto, Unico.Data());
        }

        await using (var contexto = banco.CriarContexto())
        {
            var dia = await contexto.DiasProducao.SingleAsync(d => d.Id == id);
            dia.FinalizarSabor(2, 60, Agora.AddHours(5));
            dia.Fechar(["Mesas"], ["Mesas"], Agora.AddHours(6));
            await contexto.SaveChangesAsync();
        }

        await using var leitura = banco.CriarContexto();
        var lido = await leitura.DiasProducao.SingleAsync(d => d.Id == id);

        Assert.Equal(StatusDiaProducao.Fechado, lido.Status);
        Assert.All(lido.Sabores, s => Assert.Equal(StatusSabor.Finalizado, s.Status));
        Assert.Equal(60, lido.Sabores.Single(s => s.Numero == 2).QuantidadeProduzida);
    }

    [Fact]
    public async Task Consulta_inversa_acha_os_dias_em_que_um_lote_entrou()
    {
        // O recall: "este lote de leite em pó entrou em quais dias de produção?".
        var c = await CriarCenarioAsync();
        var comLeite = Unico.Data();
        await using (var contexto = banco.CriarContexto())
        {
            await GravarDiaComDoisSaboresAsync(c, contexto, comLeite);
        }

        await using var leitura = banco.CriarContexto();
        var dias = await leitura.DiasProducao
            .Where(d => d.Sabores.Any(s => s.Lotes.Any(l => l.LoteMateriaPrimaId == c.LoteLeite.Id)))
            .Select(d => d.Data)
            .ToListAsync();

        Assert.Equal([comLeite], dias);
    }

    [Fact]
    public async Task Ingrediente_cadastrado_antes_da_migration_passa_a_exigir_lote_e_ser_de_receita()
    {
        // A migration SaboresProduzidos foi editada à mão: o EF gerava false e "" para as linhas antigas.
        var conexao = new NpgsqlConnectionStringBuilder(banco.ConnectionString) { Database = $"migracao_{Guid.NewGuid():N}" }.ConnectionString;
        await using var contexto = banco.CriarContexto(conexao);
        var migrator = contexto.GetService<IMigrator>();

        await migrator.MigrateAsync("20261110175237_Inicial");
        await contexto.Database.ExecuteSqlRawAsync("INSERT INTO ingredientes (nome, unidade) VALUES ('Leche en polvo', 'Grama')");
        await migrator.MigrateAsync();

        var antigo = await contexto.Ingredientes.AsNoTracking().SingleAsync();
        Assert.True(antigo.ExigeLote);
        Assert.Equal(TipoIngrediente.Receita, antigo.Tipo);

        await contexto.Database.EnsureDeletedAsync();
    }
}
