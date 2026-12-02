namespace DonPaleteros.Domain.Comum;

/// <summary>
/// Uma regra do negócio foi violada pelo estado atual, e não por um argumento malformado:
/// fechar um dia já fechado, esgotar um lote duas vezes, fechar sem a limpeza.
/// </summary>
public sealed class RegraDeNegocioException : Exception
{
    /// <param name="chave">Uma das <see cref="Chaves"/>; o texto sai do catálogo, no idioma de quem pediu.</param>
    public RegraDeNegocioException(Chave chave, params object?[] valores)
        : this(new Mensagem(chave, valores))
    {
    }

    public RegraDeNegocioException(Mensagem mensagem) : base(mensagem.EmEspanhol())
    {
        Mensagem = mensagem;
    }

    public Mensagem Mensagem { get; }
}
