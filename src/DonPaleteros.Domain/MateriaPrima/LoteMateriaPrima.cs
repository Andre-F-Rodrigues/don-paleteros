using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.MateriaPrima;

/// <summary>
/// Um lote de um produto que entrou na fábrica. Não controla quantidade grama a grama:
/// o lote só existe até alguém marcar que acabou.
/// </summary>
public sealed class LoteMateriaPrima
{
    public long Id { get; private set; }

    public long ProdutoId { get; private set; }

    /// <summary>Como está na nota ou na caixa. Não é único: o mesmo lote pode chegar em duas entregas.</summary>
    public string Codigo { get; private set; } = null!;

    public Validade Validade { get; private set; } = null!;

    public DateOnly DataEntrada { get; private set; }

    public DateOnly? EsgotadoEm { get; private set; }

    public bool Esgotado => EsgotadoEm is not null;

    private LoteMateriaPrima()
    {
    }

    public static LoteMateriaPrima Criar(long produtoId, string codigo, Validade validade, DateOnly dataEntrada)
    {
        var codigoLimpo = Exigir.Texto(codigo, Chaves.FaltaCodigoLote);
        _ = validade ?? throw new DadoInvalidoException(Chaves.FaltaValidadeLote);

        return new LoteMateriaPrima
        {
            ProdutoId = produtoId,
            Codigo = codigoLimpo,
            Validade = validade,
            DataEntrada = dataEntrada,
        };
    }

    public void MarcarEsgotado(DateOnly data)
    {
        if (Esgotado)
        {
            throw new RegraDeNegocioException(Chaves.LoteJaEsgotadoEm, Codigo, EsgotadoEm);
        }

        if (data < DataEntrada)
        {
            throw new DadoInvalidoException(Chaves.LoteEsgotadoAntesDaEntrada, Codigo, DataEntrada);
        }

        EsgotadoEm = data;
    }
}
