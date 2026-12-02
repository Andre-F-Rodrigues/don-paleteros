using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.Receitas;

/// <summary>Quanto de um ingrediente entra em uma receita, na unidade do ingrediente.</summary>
public sealed class ItemReceita
{
    public long IngredienteId { get; private set; }

    public decimal Quantidade { get; private set; }

    public EtapaReceita Etapa { get; private set; }

    private ItemReceita()
    {
    }

    public static ItemReceita Criar(long ingredienteId, decimal quantidade, EtapaReceita etapa = EtapaReceita.Massa)
    {
        Exigir.Positivo(quantidade, Chaves.QuantidadeIngredienteInvalida);

        return new ItemReceita { IngredienteId = ingredienteId, Quantidade = quantidade, Etapa = etapa };
    }

    internal ItemReceita Copiar() => Criar(IngredienteId, Quantidade, Etapa);
}
