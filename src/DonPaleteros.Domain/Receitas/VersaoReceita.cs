using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.Receitas;

/// <summary>
/// Uma versão da receita. Nunca se edita nem se apaga: uma mudança cria a versão seguinte,
/// e a produção guarda qual versão usou, para o relatório de janeiro continuar mostrando
/// a receita de janeiro.
/// </summary>
public sealed class VersaoReceita
{
    private readonly List<ItemReceita> _itens = [];

    public int Numero { get; private set; }

    /// <summary>Quantas paletas uma receita rende, em média. A quantidade real é anotada na produção.</summary>
    public int RendimentoPorReceita { get; private set; }

    public bool Pasteuriza { get; private set; }

    public bool Ativa { get; private set; }

    public DateTimeOffset CriadaEm { get; private set; }

    public string? Motivo { get; private set; }

    public IReadOnlyList<ItemReceita> Itens => _itens;

    private VersaoReceita()
    {
    }

    internal static VersaoReceita Criar(
        int numero,
        int rendimentoPorReceita,
        bool pasteuriza,
        IEnumerable<ItemReceita> itens,
        DateTimeOffset criadaEm,
        string? motivo)
    {
        Exigir.Positivo(rendimentoPorReceita, Chaves.RendimentoInvalido);
        ArgumentNullException.ThrowIfNull(itens);

        // Cópia: um item é parte desta versão, e não pode ser compartilhado com outra.
        var copias = itens.Select(i => i.Copiar()).ToList();
        if (copias.Count == 0)
        {
            throw new DadoInvalidoException(Chaves.ReceitaSemIngredientes);
        }

        if (copias.GroupBy(i => (i.IngredienteId, i.Etapa)).Any(g => g.Count() > 1))
        {
            throw new DadoInvalidoException(Chaves.IngredienteRepetidoNaEtapa);
        }

        var versao = new VersaoReceita
        {
            Numero = numero,
            RendimentoPorReceita = rendimentoPorReceita,
            Pasteuriza = pasteuriza,
            Ativa = true,
            CriadaEm = criadaEm,
            Motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim(),
        };
        versao._itens.AddRange(copias);
        return versao;
    }

    /// <summary>A calculadora: "hoje vou fazer 5 receitas de coco".</summary>
    public ProducaoPlanejada Escalar(int quantidadeDeReceitas)
    {
        Exigir.Positivo(quantidadeDeReceitas, Chaves.NumeroDeReceitasInvalido);

        var itens = _itens
            .Select(i => new ItemEscalado(i.IngredienteId, i.Etapa, i.Quantidade * quantidadeDeReceitas))
            .ToList();

        return new ProducaoPlanejada(quantidadeDeReceitas, RendimentoPorReceita * quantidadeDeReceitas, itens);
    }

    internal void Ativar() => Ativa = true;

    internal void Desativar() => Ativa = false;
}

public sealed record ProducaoPlanejada(int QuantidadeDeReceitas, int RendimentoPrevisto, IReadOnlyList<ItemEscalado> Itens);

public sealed record ItemEscalado(long IngredienteId, EtapaReceita Etapa, decimal Quantidade);
