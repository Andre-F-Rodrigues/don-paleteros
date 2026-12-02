using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.MateriaPrima;

/// <summary>O item como vem na nota do fornecedor, ligado ao ingrediente que ele é na receita.</summary>
public sealed class Produto
{
    public long Id { get; private set; }

    public long FornecedorId { get; private set; }

    public long IngredienteId { get; private set; }

    public string Descricao { get; private set; } = null!;

    private Produto()
    {
    }

    public static Produto Criar(long fornecedorId, long ingredienteId, string descricao)
    {
        return new Produto
        {
            FornecedorId = fornecedorId,
            IngredienteId = ingredienteId,
            Descricao = Exigir.Texto(descricao, Chaves.FaltaDescricaoProduto),
        };
    }
}
