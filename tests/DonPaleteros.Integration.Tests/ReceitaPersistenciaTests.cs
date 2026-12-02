using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Integration.Tests;

[Collection(BancoCollection.Nome)]
public class ReceitaPersistenciaTests(PostgresFixture banco)
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 10, 9, 0, 0, TimeSpan.Zero);

    private async Task<(long Leite, long Acucar, long DoceDeLeite)> CriarIngredientesAsync()
    {
        await using var contexto = banco.CriarContexto();
        var leite = Ingrediente.Criar(Unico.Nome("Leite em pó"), UnidadeMedida.Grama);
        var acucar = Ingrediente.Criar(Unico.Nome("Açúcar"), UnidadeMedida.Grama);
        var doceDeLeite = Ingrediente.Criar(Unico.Nome("Doce de leite"), UnidadeMedida.Grama);
        contexto.Ingredientes.AddRange(leite, acucar, doceDeLeite);
        await contexto.SaveChangesAsync();
        return (leite.Id, acucar.Id, doceDeLeite.Id);
    }

    private async Task<Receita> RecarregarAsync(long id)
    {
        // Contexto novo: o que volta vem do banco, e não do cache do EF.
        await using var contexto = banco.CriarContexto();
        return await contexto.Receitas.SingleAsync(r => r.Id == id);
    }

    [Fact]
    public async Task Receita_com_duas_versoes_volta_do_banco_com_itens_etapas_e_versao_ativa()
    {
        var (leite, acucar, doceDeLeite) = await CriarIngredientesAsync();
        var nome = Unico.Nome("Coco con dulce de leche");

        long id;
        await using (var contexto = banco.CriarContexto())
        {
            var receita = Receita.Criar(nome, CategoriaReceita.Recheadas, 36, pasteuriza: true,
                [ItemReceita.Criar(leite, 250), ItemReceita.Criar(acucar, 200), ItemReceita.Criar(doceDeLeite, 800, EtapaReceita.Recheio)],
                Agora);
            receita.NovaVersao(50, true,
                [ItemReceita.Criar(leite, 250), ItemReceita.Criar(acucar, 250), ItemReceita.Criar(doceDeLeite, 800, EtapaReceita.Recheio)],
                Agora.AddDays(1), "Mais açúcar");
            contexto.Receitas.Add(receita);
            await contexto.SaveChangesAsync();
            id = receita.Id;
        }

        var lida = await RecarregarAsync(id);

        Assert.Equal(nome, lida.Nome);
        Assert.Equal(CategoriaReceita.Recheadas, lida.Categoria);
        Assert.Equal(2, lida.Versoes.Count);
        Assert.Equal(2, lida.VersaoAtiva.Numero);
        Assert.Equal("Mais açúcar", lida.VersaoAtiva.Motivo);
        Assert.Equal(Agora.AddDays(1), lida.VersaoAtiva.CriadaEm);

        var v1 = lida.Versoes.Single(v => v.Numero == 1);
        Assert.False(v1.Ativa);
        Assert.Equal(36, v1.RendimentoPorReceita);
        Assert.Equal(200m, v1.Itens.Single(i => i.IngredienteId == acucar).Quantidade);
        Assert.Equal(EtapaReceita.Recheio, v1.Itens.Single(i => i.IngredienteId == doceDeLeite).Etapa);
        Assert.Equal(250m, lida.VersaoAtiva.Itens.Single(i => i.IngredienteId == acucar).Quantidade);
    }

    [Fact]
    public async Task Reativar_versao_antiga_fica_gravado()
    {
        var (leite, acucar, _) = await CriarIngredientesAsync();

        long id;
        await using (var contexto = banco.CriarContexto())
        {
            var receita = Receita.Criar(Unico.Nome("Mango"), CategoriaReceita.Frutas, 37, false,
                [ItemReceita.Criar(leite, 250), ItemReceita.Criar(acucar, 300)], Agora);
            receita.NovaVersao(37, false, [ItemReceita.Criar(acucar, 400)], Agora.AddDays(1));
            contexto.Receitas.Add(receita);
            await contexto.SaveChangesAsync();
            id = receita.Id;
        }

        await using (var contexto = banco.CriarContexto())
        {
            var receita = await contexto.Receitas.SingleAsync(r => r.Id == id);
            receita.ReativarVersao(1);
            await contexto.SaveChangesAsync();
        }

        var lida = await RecarregarAsync(id);

        Assert.Equal(1, lida.VersaoAtiva.Numero);
        Assert.Single(lida.Versoes, v => v.Ativa);
        Assert.Equal(2, lida.VersaoAtiva.Itens.Count);
    }

    [Fact]
    public async Task Nova_versao_numa_receita_ja_gravada_acrescenta_sem_perder_a_antiga()
    {
        var (leite, acucar, _) = await CriarIngredientesAsync();

        long id;
        await using (var contexto = banco.CriarContexto())
        {
            var receita = Receita.Criar(Unico.Nome("Kiwi"), CategoriaReceita.Frutas, 38, false,
                [ItemReceita.Criar(acucar, 400)], Agora);
            contexto.Receitas.Add(receita);
            await contexto.SaveChangesAsync();
            id = receita.Id;
        }

        await using (var contexto = banco.CriarContexto())
        {
            var receita = await contexto.Receitas.SingleAsync(r => r.Id == id);
            receita.NovaVersao(40, false, [ItemReceita.Criar(acucar, 350), ItemReceita.Criar(leite, 100)], Agora.AddDays(30));
            await contexto.SaveChangesAsync();
        }

        var lida = await RecarregarAsync(id);

        Assert.Equal(2, lida.Versoes.Count);
        Assert.Equal(2, lida.VersaoAtiva.Numero);
        Assert.Single(lida.Versoes.Single(v => v.Numero == 1).Itens);
        Assert.Equal(2, lida.VersaoAtiva.Itens.Count);
    }

    [Fact]
    public async Task Nome_de_receita_repetido_e_recusado_pelo_banco()
    {
        var (_, acucar, _) = await CriarIngredientesAsync();
        var nome = Unico.Nome("Limón");

        await using var contexto = banco.CriarContexto();
        contexto.Receitas.Add(Receita.Criar(nome, CategoriaReceita.Frutas, 35, false, [ItemReceita.Criar(acucar, 850)], Agora));
        contexto.Receitas.Add(Receita.Criar(nome, CategoriaReceita.Frutas, 35, false, [ItemReceita.Criar(acucar, 850)], Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Item_com_ingrediente_que_nao_existe_e_recusado_pelo_banco()
    {
        await using var contexto = banco.CriarContexto();
        contexto.Receitas.Add(Receita.Criar(Unico.Nome("Fantasma"), CategoriaReceita.Outros, 10, false,
            [ItemReceita.Criar(ingredienteId: 999_999, 100)], Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }
}
