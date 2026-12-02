using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.Receitas;

/// <summary>
/// Um sabor e todas as versões da sua receita. Só uma versão fica ativa, e é a que a
/// produção oferece; as antigas ficam guardadas e podem voltar a ser a ativa.
/// </summary>
public sealed class Receita
{
    private readonly List<VersaoReceita> _versoes = [];

    public long Id { get; private set; }

    public string Nome { get; private set; } = null!;

    public CategoriaReceita Categoria { get; private set; }

    /// <summary>Um sabor que deixou de ser produzido sai da lista da produção, mas o histórico fica.</summary>
    public bool Ativa { get; private set; }

    public IReadOnlyList<VersaoReceita> Versoes => _versoes;

    public VersaoReceita VersaoAtiva => _versoes.Single(v => v.Ativa);

    private Receita()
    {
    }

    public static Receita Criar(
        string nome,
        CategoriaReceita categoria,
        int rendimentoPorReceita,
        bool pasteuriza,
        IEnumerable<ItemReceita> itens,
        DateTimeOffset criadaEm)
    {
        var receita = new Receita { Nome = Exigir.Texto(nome, Chaves.FaltaNomeReceita), Categoria = categoria, Ativa = true };
        receita._versoes.Add(VersaoReceita.Criar(1, rendimentoPorReceita, pasteuriza, itens, criadaEm, motivo: null));
        return receita;
    }

    public VersaoReceita NovaVersao(
        int rendimentoPorReceita,
        bool pasteuriza,
        IEnumerable<ItemReceita> itens,
        DateTimeOffset criadaEm,
        string? motivo = null)
    {
        var nova = VersaoReceita.Criar(_versoes.Max(v => v.Numero) + 1, rendimentoPorReceita, pasteuriza, itens, criadaEm, motivo);

        foreach (var versao in _versoes)
        {
            versao.Desativar();
        }

        _versoes.Add(nova);
        return nova;
    }

    /// <summary>"Dá para voltar a ela": uma versão antiga volta a ser a ativa, sem criar outra.</summary>
    public void ReativarVersao(int numero)
    {
        var escolhida = _versoes.SingleOrDefault(v => v.Numero == numero)
            ?? throw new DadoInvalidoException(Chaves.ReceitaSemVersao, Nome, numero);

        foreach (var versao in _versoes)
        {
            versao.Desativar();
        }

        escolhida.Ativar();
    }

    public void Desativar()
    {
        if (!Ativa)
        {
            throw new RegraDeNegocioException(Chaves.ReceitaJaDesativada, Nome);
        }

        Ativa = false;
    }

    public void Reativar()
    {
        if (Ativa)
        {
            throw new RegraDeNegocioException(Chaves.ReceitaJaAtiva, Nome);
        }

        Ativa = true;
    }
}
