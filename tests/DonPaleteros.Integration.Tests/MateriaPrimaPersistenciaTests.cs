using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Integration.Tests;

[Collection(BancoCollection.Nome)]
public class MateriaPrimaPersistenciaTests(PostgresFixture banco)
{
    private static readonly DateOnly Entrada = new(2026, 9, 10);

    private async Task<long> CriarProdutoAsync()
    {
        await using var contexto = banco.CriarContexto();
        var fornecedor = Fornecedor.Criar(Unico.Nome("Frutas Levante"));
        var ingrediente = Ingrediente.Criar(Unico.Nome("Pasta de pistacho"), UnidadeMedida.Grama);
        contexto.AddRange(fornecedor, ingrediente);
        await contexto.SaveChangesAsync();

        var produto = Produto.Criar(fornecedor.Id, ingrediente.Id, "Bote 1kg Pasta 100% Pistacho");
        contexto.Produtos.Add(produto);
        await contexto.SaveChangesAsync();
        return produto.Id;
    }

    [Fact]
    public async Task Validade_so_com_mes_e_ano_e_com_data_exata_voltam_iguais()
    {
        var produtoId = await CriarProdutoAsync();
        var soMes = LoteMateriaPrima.Criar(produtoId, "L25C003P1", Validade.NoMes(2026, 12), Entrada);
        var comDia = LoteMateriaPrima.Criar(produtoId, "25LC153", Validade.EmData(new DateOnly(2027, 2, 1)), Entrada);

        await using (var contexto = banco.CriarContexto())
        {
            contexto.LotesMateriaPrima.AddRange(soMes, comDia);
            await contexto.SaveChangesAsync();
        }

        await using var leitura = banco.CriarContexto();
        var lidos = await leitura.LotesMateriaPrima.Where(l => l.ProdutoId == produtoId).ToListAsync();

        Assert.Equal(Validade.NoMes(2026, 12), lidos.Single(l => l.Codigo == "L25C003P1").Validade);
        Assert.Null(lidos.Single(l => l.Codigo == "L25C003P1").Validade.Dia);
        Assert.Equal(Validade.EmData(new DateOnly(2027, 2, 1)), lidos.Single(l => l.Codigo == "25LC153").Validade);
        Assert.All(lidos, l => Assert.Equal(Entrada, l.DataEntrada));
    }

    [Fact]
    public async Task Lote_esgotado_volta_esgotado_e_sai_da_ordem_de_uso()
    {
        var produtoId = await CriarProdutoAsync();
        long esgotadoId;

        await using (var contexto = banco.CriarContexto())
        {
            var vaiAcabar = LoteMateriaPrima.Criar(produtoId, "A", Validade.NoMes(2027, 1), Entrada);
            var continua = LoteMateriaPrima.Criar(produtoId, "B", Validade.NoMes(2027, 6), Entrada);
            contexto.LotesMateriaPrima.AddRange(vaiAcabar, continua);
            await contexto.SaveChangesAsync();
            esgotadoId = vaiAcabar.Id;
        }

        await using (var contexto = banco.CriarContexto())
        {
            var lote = await contexto.LotesMateriaPrima.SingleAsync(l => l.Id == esgotadoId);
            lote.MarcarEsgotado(new DateOnly(2026, 11, 2));
            await contexto.SaveChangesAsync();
        }

        await using var leitura = banco.CriarContexto();
        var lotes = await leitura.LotesMateriaPrima.Where(l => l.ProdutoId == produtoId).ToListAsync();

        Assert.True(lotes.Single(l => l.Id == esgotadoId).Esgotado);
        Assert.Equal(new DateOnly(2026, 11, 2), lotes.Single(l => l.Id == esgotadoId).EsgotadoEm);
        Assert.Equal(["B"], OrdemDeUsoDeLotes.Ordenar(lotes, new DateOnly(2026, 11, 10)).Select(l => l.Codigo));
    }

    [Fact]
    public async Task Mesmo_codigo_de_lote_em_duas_entregas_e_aceito()
    {
        var produtoId = await CriarProdutoAsync();

        await using var contexto = banco.CriarContexto();
        contexto.LotesMateriaPrima.Add(LoteMateriaPrima.Criar(produtoId, "25LC153", Validade.NoMes(2026, 12), Entrada));
        contexto.LotesMateriaPrima.Add(LoteMateriaPrima.Criar(produtoId, "25LC153", Validade.NoMes(2026, 12), Entrada.AddDays(20)));

        Assert.Equal(2, await contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Produto_com_fornecedor_que_nao_existe_e_recusado_pelo_banco()
    {
        await using var contexto = banco.CriarContexto();
        var ingrediente = Ingrediente.Criar(Unico.Nome("Oreo"), UnidadeMedida.Grama);
        contexto.Ingredientes.Add(ingrediente);
        await contexto.SaveChangesAsync();

        contexto.Produtos.Add(Produto.Criar(fornecedorId: 999_999, ingrediente.Id, "Oreo trozo con crema CJ 15 KG"));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }
}
