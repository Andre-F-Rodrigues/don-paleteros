using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.Producao;

/// <summary>
/// Um lote de matéria-prima como estava no momento de escolher: o que a produção precisa saber
/// para decidir, sem depender do agregado do lote. Quem monta é a aplicação, a partir do banco.
/// </summary>
/// <param name="EraOSugerido">Se era o primeiro da <see cref="MateriaPrima.OrdemDeUsoDeLotes"/>.</param>
public sealed record LoteParaUso(
    long LoteId,
    long IngredienteId,
    string Codigo,
    Validade Validade,
    bool Esgotado,
    bool EraOSugerido);

/// <summary>Para um ingrediente da receita, qual lote foi usado, ou nenhum se ele não exige.</summary>
public sealed record EscolhaDeLote(long IngredienteId, bool ExigeLote, LoteParaUso? Lote);

/// <summary>
/// O lote que entrou num sabor ou no dia, com código e validade copiados: o relatório de um dia
/// antigo continua mostrando o que foi usado, mesmo que o cadastro do lote mude.
/// </summary>
public sealed class LoteUsado
{
    public long IngredienteId { get; private set; }

    /// <summary>Nulo quando o ingrediente não exige lote e veio sem (melancia do mercado).</summary>
    public long? LoteMateriaPrimaId { get; private set; }

    public string? Codigo { get; private set; }

    public string? Validade { get; private set; }

    /// <summary>Usaram outro lote que não o que vencia primeiro. Não bloqueia: só fica anotado.</summary>
    public bool ForaDaOrdemSugerida { get; private set; }

    public bool SemLote => LoteMateriaPrimaId is null;

    private LoteUsado()
    {
    }

    internal static LoteUsado De(long ingredienteId, LoteParaUso? lote, DateOnly dataDeUso)
    {
        if (lote is null)
        {
            return new LoteUsado { IngredienteId = ingredienteId };
        }

        if (lote.IngredienteId != ingredienteId)
        {
            throw new DadoInvalidoException(Chaves.LoteDeOutroIngrediente, lote.Codigo);
        }

        if (lote.Esgotado)
        {
            throw new RegraDeNegocioException(Chaves.LoteJaEsgotado, lote.Codigo);
        }

        if (lote.Validade.VencidaEm(dataDeUso))
        {
            throw new RegraDeNegocioException(Chaves.LoteVencido, lote.Codigo, lote.Validade.ToString());
        }

        return new LoteUsado
        {
            IngredienteId = ingredienteId,
            LoteMateriaPrimaId = lote.LoteId,
            Codigo = lote.Codigo,
            Validade = lote.Validade.ToString(),
            ForaDaOrdemSugerida = !lote.EraOSugerido,
        };
    }
}
