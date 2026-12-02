using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Domain.Tests.Receitas;

public class ReceitaTests
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 10, 9, 0, 0, TimeSpan.Zero);

    // Ids de ingrediente só para os testes.
    private const long Agua = 1;
    private const long LeiteEmPo = 2;
    private const long Acucar = 3;
    private const long BaseDeLeite = 4;
    private const long CocoRalado = 5;
    private const long DoceDeLeite = 6;

    // Uma receita de Coco inventada (rende 30): as quantidades reais ficam fora do Git.
    private static ItemReceita[] ItensCoco() =>
    [
        ItemReceita.Criar(Agua, 2000),
        ItemReceita.Criar(LeiteEmPo, 250),
        ItemReceita.Criar(Acucar, 200),
        ItemReceita.Criar(BaseDeLeite, 150),
        ItemReceita.Criar(CocoRalado, 500),
    ];

    private static Receita Coco() => Receita.Criar("Coco", CategoriaReceita.Especiais, 30, pasteuriza: true, ItensCoco(), Agora);

    [Fact]
    public void Receita_nova_nasce_ativa_com_a_versao_1_ativa()
    {
        var receita = Coco();

        Assert.True(receita.Ativa);
        Assert.Equal(1, receita.VersaoAtiva.Numero);
        Assert.True(receita.VersaoAtiva.Pasteuriza);
        Assert.Equal(5, receita.VersaoAtiva.Itens.Count);
    }

    [Fact]
    public void Escalar_5_receitas_de_coco_multiplica_tudo_por_5()
    {
        var plano = Coco().VersaoAtiva.Escalar(5);

        Assert.Equal(150, plano.RendimentoPrevisto);
        Assert.Equal(10000m, plano.Itens.Single(i => i.IngredienteId == Agua).Quantidade);
        Assert.Equal(1000m, plano.Itens.Single(i => i.IngredienteId == Acucar).Quantidade);
        Assert.Equal(2500m, plano.Itens.Single(i => i.IngredienteId == CocoRalado).Quantidade);
    }

    [Fact]
    public void Escalar_mantem_a_etapa_do_recheio()
    {
        var itens = ItensCoco().Append(ItemReceita.Criar(DoceDeLeite, 800, EtapaReceita.Recheio));
        var receita = Receita.Criar("Coco con dulce de leche", CategoriaReceita.Recheadas, 36, true, itens, Agora);

        var plano = receita.VersaoAtiva.Escalar(2);

        var recheio = plano.Itens.Single(i => i.IngredienteId == DoceDeLeite);
        Assert.Equal(EtapaReceita.Recheio, recheio.Etapa);
        Assert.Equal(1600m, recheio.Quantidade);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Escalar_zero_ou_menos_receitas_lanca_excecao(int quantidade)
    {
        Assert.Throws<DadoInvalidoException>(() => Coco().VersaoAtiva.Escalar(quantidade));
    }

    [Fact]
    public void Nova_versao_vira_a_ativa_e_a_antiga_fica_guardada()
    {
        var receita = Coco();
        var maisAcucar = ItensCoco().Where(i => i.IngredienteId != Acucar).Append(ItemReceita.Criar(Acucar, 350));

        var nova = receita.NovaVersao(42, true, maisAcucar, Agora.AddDays(1), "Mais doce para 2027");

        Assert.Equal(2, nova.Numero);
        Assert.Same(nova, receita.VersaoAtiva);
        Assert.Equal(2, receita.Versoes.Count);
        Assert.False(receita.Versoes.Single(v => v.Numero == 1).Ativa);
        Assert.Equal(200m, receita.Versoes.Single(v => v.Numero == 1).Itens.Single(i => i.IngredienteId == Acucar).Quantidade);
        Assert.Equal("Mais doce para 2027", nova.Motivo);
    }

    [Fact]
    public void Reativar_versao_antiga_volta_a_ela_sem_criar_outra()
    {
        var receita = Coco();
        receita.NovaVersao(42, true, ItensCoco(), Agora.AddDays(1));

        receita.ReativarVersao(1);

        Assert.Equal(1, receita.VersaoAtiva.Numero);
        Assert.Equal(2, receita.Versoes.Count);
        Assert.Single(receita.Versoes, v => v.Ativa);
    }

    [Fact]
    public void Reativar_versao_que_nao_existe_lanca_excecao()
    {
        Assert.Throws<DadoInvalidoException>(() => Coco().ReativarVersao(7));
    }

    [Fact]
    public void Itens_sao_copiados_e_nao_compartilhados_entre_versoes()
    {
        var itens = ItensCoco();
        var receita = Receita.Criar("Coco", CategoriaReceita.Especiais, 30, true, itens, Agora);
        receita.NovaVersao(30, true, itens, Agora.AddDays(1));

        var itemV1 = receita.Versoes[0].Itens[0];
        var itemV2 = receita.Versoes[1].Itens[0];

        Assert.NotSame(itemV1, itemV2);
        Assert.NotSame(itens[0], itemV1);
    }

    [Fact]
    public void Receita_sem_ingredientes_lanca_excecao()
    {
        Assert.Throws<DadoInvalidoException>(() =>
            Receita.Criar("Vazia", CategoriaReceita.Outros, 10, false, [], Agora));
    }

    [Fact]
    public void Mesmo_ingrediente_duas_vezes_na_mesma_etapa_lanca_excecao()
    {
        ItemReceita[] itens = [ItemReceita.Criar(Acucar, 200), ItemReceita.Criar(Acucar, 100)];

        Assert.Throws<DadoInvalidoException>(() =>
            Receita.Criar("Duplicada", CategoriaReceita.Frutas, 35, false, itens, Agora));
    }

    [Fact]
    public void Mesmo_ingrediente_na_massa_e_no_recheio_e_permitido()
    {
        // Como o Chocolate Blanco, que leva chocolate branco na massa (base) e no recheio.
        ItemReceita[] itens =
        [
            ItemReceita.Criar(LeiteEmPo, 250),
            ItemReceita.Criar(LeiteEmPo, 100, EtapaReceita.Recheio),
        ];

        var receita = Receita.Criar("Teste", CategoriaReceita.Recheadas, 40, true, itens, Agora);

        Assert.Equal(2, receita.VersaoAtiva.Itens.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Rendimento_zero_ou_negativo_lanca_excecao(int rendimento)
    {
        Assert.Throws<DadoInvalidoException>(() =>
            Receita.Criar("Coco", CategoriaReceita.Especiais, rendimento, true, ItensCoco(), Agora));
    }

    [Fact]
    public void Quantidade_zero_lanca_excecao()
    {
        Assert.Throws<DadoInvalidoException>(() => ItemReceita.Criar(Acucar, 0));
    }

    [Fact]
    public void Desativar_e_reativar_o_sabor()
    {
        var receita = Coco();

        receita.Desativar();
        Assert.False(receita.Ativa);
        Assert.Throws<RegraDeNegocioException>(receita.Desativar);

        receita.Reativar();
        Assert.True(receita.Ativa);
        Assert.Throws<RegraDeNegocioException>(receita.Reativar);
    }
}
