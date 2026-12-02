namespace DonPaleteros.Domain.Comum;

/// <summary>
/// Um dado digitado por quem usa o app está errado: nome vazio, quantidade zero, pH fora da escala.
/// A mensagem vai para a tela no idioma de quem pediu, e por isso não é um <see cref="ArgumentException"/>,
/// que acrescenta "(Parameter 'nome')" em inglês. ArgumentException continua para erro de programação.
/// O <see cref="Exception.Message"/> é sempre o espanhol (logs e testes); a API monta a da tela pela <see cref="Mensagem"/>.
/// </summary>
public sealed class DadoInvalidoException : Exception
{
    /// <param name="chave">Uma das <see cref="Chaves"/>; o texto sai do catálogo, no idioma de quem pediu.</param>
    public DadoInvalidoException(Chave chave, params object?[] valores)
        : this(new Mensagem(chave, valores))
    {
    }

    public DadoInvalidoException(Mensagem mensagem) : base(mensagem.EmEspanhol())
    {
        Mensagem = mensagem;
    }

    public Mensagem Mensagem { get; }
}

/// <summary>As checagens de dado digitado, com a mensagem que a tela mostra (uma das <see cref="Chaves"/>).</summary>
public static class Exigir
{
    public static string Texto(string? valor, Chave chave) =>
        string.IsNullOrWhiteSpace(valor) ? throw new DadoInvalidoException(chave) : valor.Trim();

    public static int Positivo(int valor, Chave chave) =>
        valor > 0 ? valor : throw new DadoInvalidoException(chave);

    public static decimal Positivo(decimal valor, Chave chave) =>
        valor > 0 ? valor : throw new DadoInvalidoException(chave);

    public static int Entre(int valor, int minimo, int maximo, Mensagem mensagem) =>
        valor >= minimo && valor <= maximo ? valor : throw new DadoInvalidoException(mensagem);

    public static decimal Entre(decimal valor, decimal minimo, decimal maximo, Mensagem mensagem) =>
        valor >= minimo && valor <= maximo ? valor : throw new DadoInvalidoException(mensagem);
}
