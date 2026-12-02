using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.MateriaPrima;

/// <summary>
/// O ingrediente como a receita o chama ("Base de fruta"). O que chega na nota é um
/// <see cref="Produto"/> ("Base Frutta Natura", da Bases Italia), ligado a um ingrediente.
/// </summary>
public sealed class Ingrediente
{
    public long Id { get; private set; }

    public string Nome { get; private set; } = null!;

    public UnidadeMedida Unidade { get; private set; }

    /// <summary>
    /// Desligado para o que às vezes vem sem lote: água, melancia do mercado, sal, menta do sacolão.
    /// A produção então aceita "sem lote", mas ainda usa um lote se houver.
    /// </summary>
    public bool ExigeLote { get; private set; }

    public TipoIngrediente Tipo { get; private set; }

    private Ingrediente()
    {
    }

    public static Ingrediente Criar(
        string nome,
        UnidadeMedida unidade,
        bool exigeLote = true,
        TipoIngrediente tipo = TipoIngrediente.Receita)
    {
        return new Ingrediente { Nome = Exigir.Texto(nome, Chaves.FaltaNomeIngrediente), Unidade = unidade, ExigeLote = exigeLote, Tipo = tipo };
    }

    public void DefinirExigeLote(bool exigeLote) => ExigeLote = exigeLote;
}

public enum TipoIngrediente
{
    /// <summary>Entra nas receitas.</summary>
    Receita,

    /// <summary>Palito e embalagem: o mesmo lote vale para o dia inteiro, e o app o anota sozinho.</summary>
    MaterialDoDia,
}
